using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GrKouk.Erp.Domain.Shared;
using GrKouk.Erp.Dtos.Sync;
using GrKouk.Web.ERP.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GrKouk.Web.ERP.Controllers;

/// <summary>
/// Purchase prices shared between the shops (cash register INFO_REPORTS_PLAN.md §8.3, R7 phase B):
/// each shop sends its purchase-invoice lines of the last months as one snapshot, and reads the
/// other shops' snapshots for «Σύγκριση Προμηθευτών ανά Είδος». Separate endpoints, called after
/// the shop's catalog sync and supplier codes, so a problem here never fails or slows them down.
/// Older cash registers never call them.
/// </summary>
[Route("api/sharedsync/supplierprices")]
[ApiController]
public class SharedSupplierPricesController : ControllerBase
{
    private readonly ApiDbContext _context;
    private readonly ILogger<SharedSupplierPricesController> _logger;

    public SharedSupplierPricesController(ApiDbContext context, ILogger<SharedSupplierPricesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// The other shops' snapshots stored since the given server time; with no time, all of them.
    /// Never the requesting shop's own.
    /// </summary>
    [HttpGet("pull")]
    [Authorize(Policy = "ApiPolicy2")]
    public async Task<ActionResult<SupplierPricePullResponseDto>> Pull(
        [FromQuery] DateTime? since, [FromQuery] string shopId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(shopId))
            return BadRequest(new { error = "shopId is required" });

        // Before the read, so a snapshot stored during it comes again rather than never.
        var serverTimestamp = DateTime.UtcNow;

        var query = _context.SharedSupplierPriceShops.AsNoTracking().Where(s => s.ShopId != shopId);
        if (since is { } from)
            query = query.Where(s => s.ReceivedAt > from);
        var shops = await query.OrderBy(s => s.ShopId).ToListAsync(ct);

        var labels = await LoadShopNamesAsync(shops.Select(s => s.ShopId).ToList(), ct);
        var result = new List<SharedSupplierPriceShopDto>(shops.Count);
        foreach (var shop in shops)
        {
            var lines = await _context.SharedSupplierPriceLines.AsNoTracking()
                .Where(l => l.ShopId == shop.ShopId)
                .OrderBy(l => l.Id)
                .Select(l => new SharedSupplierPriceLineDto
                {
                    DocumentId = l.DocumentId,
                    RefNumber = l.RefNumber,
                    TransactionDate = l.TransactionDate,
                    SupplierVat = l.SupplierVat,
                    SupplierName = l.SupplierName,
                    ItemId = l.ItemId,
                    ItemCode = l.ItemCode,
                    Quantity = l.Quantity,
                    PaidNet = l.PaidNet,
                    CostNet = l.CostNet,
                    IsGift = l.IsGift,
                    IsOfferLinked = l.IsOfferLinked,
                    DocumentHasDepositLine = l.DocumentHasDepositLine
                })
                .ToListAsync(ct);

            result.Add(new SharedSupplierPriceShopDto
            {
                ShopId = shop.ShopId,
                ShopName = labels.GetValueOrDefault(shop.ShopId, shop.ShopId),
                WindowFrom = shop.WindowFrom,
                DepositStart = shop.DepositStart,
                ReceivedAt = shop.ReceivedAt,
                Lines = lines
            });
        }

        return new SupplierPricePullResponseDto { Shops = result, ServerTimestamp = serverTimestamp };
    }

    /// <summary>
    /// Replaces the shop's snapshot with the one sent, in one transaction. Lines the hub cannot store
    /// (no ΑΦΜ, no item, quantity not above zero) are left out and counted in the log.
    /// </summary>
    [HttpPost("push")]
    [Authorize(Policy = "ApiPolicy2")]
    [RequestSizeLimit(64 * 1024 * 1024)]
    public async Task<ActionResult<SupplierPricePushResponseDto>> Push(
        [FromBody] SupplierPricePushRequestDto request, CancellationToken ct = default)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.ShopId) || request.ShopId.Length > 50)
            return BadRequest(new { error = "shopId is required" });

        var now = DateTime.UtcNow;
        var rows = request.Lines
            .Where(IsValid)
            .Select(l => new SharedSupplierPriceLine
            {
                ShopId = request.ShopId,
                DocumentId = l.DocumentId,
                RefNumber = Cut(l.RefNumber, 50),
                TransactionDate = l.TransactionDate,
                SupplierVat = l.SupplierVat.Trim(),
                SupplierName = Cut(l.SupplierName, 200),
                ItemId = l.ItemId,
                ItemCode = Cut(l.ItemCode, 20),
                Quantity = l.Quantity,
                PaidNet = l.PaidNet,
                CostNet = l.CostNet,
                IsGift = l.IsGift,
                IsOfferLinked = l.IsOfferLinked,
                DocumentHasDepositLine = l.DocumentHasDepositLine
            })
            .ToList();
        var skipped = request.Lines.Count - rows.Count;
        if (skipped > 0)
            _logger.LogWarning("Supplier prices push from {ShopId}: {Skipped} invalid lines left out.", request.ShopId, skipped);

        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            await _context.SharedSupplierPriceLines
                .Where(l => l.ShopId == request.ShopId)
                .ExecuteDeleteAsync(ct);
            _context.SharedSupplierPriceLines.AddRange(rows);

            var header = await _context.SharedSupplierPriceShops.FindAsync(new object[] { request.ShopId }, ct);
            if (header == null)
            {
                header = new SharedSupplierPriceShop { ShopId = request.ShopId };
                _context.SharedSupplierPriceShops.Add(header);
            }
            header.WindowFrom = request.WindowFrom.Date;
            header.DepositStart = request.DepositStart;
            header.ContentHash = Cut(request.ContentHash, 64);
            header.LineCount = rows.Count;
            header.ReceivedAt = now;

            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // The same shop pushed twice at the same moment. Its next sync sends again.
            _logger.LogWarning(ex, "Supplier prices push from {ShopId} clashed; the shop retries on its next sync.", request.ShopId);
            return StatusCode(StatusCodes.Status409Conflict, new { error = "Supplier prices changed during the push." });
        }

        return new SupplierPricePushResponseDto { Stored = rows.Count, ServerTimestamp = now };
    }

    private static bool IsValid(SharedSupplierPriceLineDto line) =>
        line != null
        && !string.IsNullOrWhiteSpace(line.SupplierVat)
        && line.SupplierVat.Trim().Length <= 20
        && line.ItemId != Guid.Empty
        && line.Quantity > 0;

    private static string Cut(string value, int max) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Length > max ? value[..max] : value;

    /// <summary>
    /// Shop labels as the price check page makes them: the company name of the shop's registry code,
    /// else the code, else the raw id. Cosmetic, so a lookup failure falls back to the ids.
    /// </summary>
    private async Task<Dictionary<string, string>> LoadShopNamesAsync(List<string> shopIds, CancellationToken ct)
    {
        var labels = shopIds.ToDictionary(id => id, id => id);
        if (shopIds.Count == 0) return labels;
        try
        {
            var known = await _context.KnownShops.AsNoTracking()
                .Where(s => shopIds.Contains(s.ShopId))
                .Select(s => new { s.ShopId, s.DisplayName })
                .ToListAsync(ct);
            var codes = known
                .Where(s => !string.IsNullOrWhiteSpace(s.DisplayName))
                .Select(s => s.DisplayName)
                .Distinct()
                .ToList();
            var companies = await _context.Companies.AsNoTracking()
                .Where(c => codes.Contains(c.Code))
                .Select(c => new { c.Code, c.Name })
                .ToListAsync(ct);

            foreach (var shop in known.Where(s => !string.IsNullOrWhiteSpace(s.DisplayName)))
            {
                var company = companies.FirstOrDefault(c => c.Code == shop.DisplayName);
                labels[shop.ShopId] = company != null && !string.IsNullOrWhiteSpace(company.Name)
                    ? company.Name
                    : shop.DisplayName!;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Supplier prices: shop name lookup failed; using raw shop ids.");
        }
        return labels;
    }
}
