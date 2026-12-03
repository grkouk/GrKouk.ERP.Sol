using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GrKouk.Web.ERP.Controllers;

/// <summary>
/// Price check for the phone app (<c>wwwroot/m/</c>): at a cash &amp; carry market, scan an item's
/// barcode and see what each shop pays for it. Read-only; it answers from the shared tables the
/// shop sync fills (<c>SharedItemCodes</c>, <c>SharedItems</c>, <c>SharedItemCosts</c>), so there
/// is nothing to update by hand.
/// <para>
/// Prices are the shops' own figures: <c>LastPurchasePrice</c> is net of VAT, after line
/// discounts, per main unit; <c>AverageCost</c> is the shop's weighted average. A shop publishes a
/// cost only for items it bought, so a shop without a row is shown as "no purchase price".
/// The response carries no VAT-inclusive or per-pack amounts: the phone computes them from the
/// rate and the scanned code's quantity.
/// </para>
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class PriceCheckController : ControllerBase
{
    private const int MaxSearchRows = 30;

    private readonly ApiDbContext _context;
    private readonly ILogger<PriceCheckController> _logger;

    public PriceCheckController(ApiDbContext context, ILogger<PriceCheckController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// The items a scanned or typed code belongs to. Usually one; a code shared by several items
    /// returns them all and the phone lets the user pick. Empty list = not found (never 404).
    /// </summary>
    [HttpGet("by-code")]
    [Authorize(Policy = "ApiPolicy2")]
    public async Task<ActionResult<PriceCheckResponse>> ByCode([FromQuery] string code, CancellationToken ct)
    {
        var typed = (code ?? string.Empty).Trim().Replace(" ", string.Empty);
        if (typed.Length == 0)
        {
            return BadRequest(new { error = "Δεν δόθηκε κωδικός." });
        }

        var candidates = CodeVariants(typed);

        // Barcodes of the item, each with the unit and quantity it stands for (a carton code = 12).
        var codeRows = await _context.SharedItemCodes
            .AsNoTracking()
            .Where(c => candidates.Contains(c.Code))
            .Select(c => new { c.ItemId, c.Code, c.MeasureUnitId, c.Quantity })
            .ToListAsync(ct);

        // Also the item's own code and its EAN/UPC fields, for a code typed by hand or never
        // registered as a barcode. These stand for one main unit.
        var itemRows = await _context.SharedItems
            .AsNoTracking()
            .Where(i => !i.DeleteRequested
                        && (candidates.Contains(i.Code) || candidates.Contains(i.EanCode) || candidates.Contains(i.UpcCode)))
            .Select(i => new { i.Id, i.Code, i.EanCode, i.UpcCode, i.MainUnitId })
            .ToListAsync(ct);

        var matches = new List<Match>();
        foreach (var c in codeRows)
        {
            if (matches.All(m => m.ItemId != c.ItemId))
            {
                matches.Add(new Match(c.ItemId, c.Code, c.MeasureUnitId, c.Quantity));
            }
        }
        foreach (var i in itemRows)
        {
            if (matches.All(m => m.ItemId != i.Id))
            {
                var matched = candidates.FirstOrDefault(v => v == i.Code || v == i.EanCode || v == i.UpcCode) ?? typed;
                matches.Add(new Match(i.Id, matched, i.MainUnitId, 1m));
            }
        }

        var cards = await BuildCardsAsync(matches, ct);
        return Ok(new PriceCheckResponse { Code = typed, Items = cards, More = false });
    }

    /// <summary>
    /// Items by name or item code, for a carton whose outer barcode we don't have, or a photo that
    /// does not read. Every word must match; a word also matches as typed on the other keyboard
    /// layout, and accents are ignored (<see cref="TextSearch"/>).
    /// </summary>
    [HttpGet("search")]
    [Authorize(Policy = "ApiPolicy2")]
    public async Task<ActionResult<PriceCheckResponse>> Search([FromQuery] string q, CancellationToken ct)
    {
        var text = (q ?? string.Empty).Trim();
        if (TextSearch.GetSearchWords(text).Count == 0)
        {
            return Ok(new PriceCheckResponse { Code = null, Items = new List<PriceCheckItem>(), More = false });
        }

        var query = TextSearch.Apply(
            _context.SharedItems.AsNoTracking().Where(i => !i.DeleteRequested),
            text,
            i => i.Name,
            i => i.Code);

        var found = await query
            .OrderByDescending(i => i.Active)
            .ThenBy(i => i.Name)
            .Select(i => new { i.Id, i.Code, i.MainUnitId })
            .Take(MaxSearchRows + 1)
            .ToListAsync(ct);

        var more = found.Count > MaxSearchRows;
        var matches = found
            .Take(MaxSearchRows)
            .Select(i => new Match(i.Id, i.Code, i.MainUnitId, 1m))
            .ToList();

        var cards = await BuildCardsAsync(matches, ct);
        return Ok(new PriceCheckResponse { Code = null, Items = cards, More = more });
    }

    /// <summary>
    /// The same product can be written as UPC-A (12 digits), EAN-13 (13, leading 0) or GTIN-14
    /// (14, leading 0s); a phone decoder reports a UPC-A as EAN-13. All forms are tried.
    /// Other codes are used as typed.
    /// </summary>
    private static List<string> CodeVariants(string code)
    {
        var variants = new List<string> { code };
        if (code.All(char.IsDigit) && code.Length is >= 12 and <= 14)
        {
            var core = code.TrimStart('0');
            foreach (var width in new[] { 12, 13, 14 })
            {
                if (core.Length <= width)
                {
                    var v = core.PadLeft(width, '0');
                    if (!variants.Contains(v))
                    {
                        variants.Add(v);
                    }
                }
            }
        }
        return variants;
    }

    private sealed record Match(Guid ItemId, string MatchedCode, Guid UnitId, decimal Quantity);

    /// <summary>One card per match, in the order given, with every shop's figures.</summary>
    private async Task<List<PriceCheckItem>> BuildCardsAsync(List<Match> matches, CancellationToken ct)
    {
        if (matches.Count == 0)
        {
            return new List<PriceCheckItem>();
        }

        var itemIds = matches.Select(m => m.ItemId).Distinct().ToList();

        var items = await _context.SharedItems
            .AsNoTracking()
            .Where(i => itemIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Code, i.Name, i.Active, i.VatClassId, i.MainUnitId })
            .ToDictionaryAsync(i => i.Id, ct);

        var vatIds = items.Values.Select(i => i.VatClassId).Distinct().ToList();
        var vatRates = await _context.SharedVatClasses
            .AsNoTracking()
            .Where(v => vatIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => v.Rate, ct);

        var unitIds = items.Values.Select(i => i.MainUnitId)
            .Concat(matches.Select(m => m.UnitId))
            .Distinct()
            .ToList();
        var units = await _context.SharedMeasureUnits
            .AsNoTracking()
            .Where(u => unitIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => string.IsNullOrWhiteSpace(u.Name) ? u.Code : u.Name, ct);

        var costs = await _context.SharedItemCosts
            .AsNoTracking()
            .Where(c => itemIds.Contains(c.ItemId))
            .Select(c => new { c.ShopId, c.ItemId, c.LastPurchasePrice, c.AverageCost })
            .ToListAsync(ct);

        var shops = await LoadShopsAsync(costs.Select(c => c.ShopId), ct);

        var cards = new List<PriceCheckItem>();
        foreach (var m in matches)
        {
            if (!items.TryGetValue(m.ItemId, out var item))
            {
                continue; // a barcode left behind by a deleted item
            }

            cards.Add(new PriceCheckItem
            {
                ItemId = item.Id,
                ItemCode = item.Code,
                Name = item.Name,
                Active = item.Active,
                VatRate = vatRates.TryGetValue(item.VatClassId, out var rate) ? rate : null,
                MainUnit = units.GetValueOrDefault(item.MainUnitId),
                MatchedCode = m.MatchedCode,
                MatchedUnit = units.GetValueOrDefault(m.UnitId),
                MatchedQuantity = m.Quantity <= 0 ? 1m : m.Quantity,
                Shops = shops
                    .Select(s =>
                    {
                        var cost = costs.FirstOrDefault(c => c.ShopId == s.ShopId && c.ItemId == item.Id);
                        return new PriceCheckShop
                        {
                            ShopId = s.ShopId,
                            ShopName = s.Name,
                            HasCost = cost != null && (cost.LastPurchasePrice > 0 || cost.AverageCost > 0),
                            LastPurchasePrice = cost?.LastPurchasePrice ?? 0m,
                            AverageCost = cost?.AverageCost ?? 0m
                        };
                    })
                    .ToList()
            });
        }
        return cards;
    }

    private sealed record ShopLabel(string ShopId, string Name);

    /// <summary>
    /// Every active shop plus any shop with a cost row, labelled with its company name. A shop's
    /// registry entry carries its ERP company code; the label falls back to that code, then to the
    /// raw shop id. Labels are cosmetic, so a lookup failure degrades instead of failing the request
    /// (as in <c>SharedSyncController.GetStockAcrossShops</c>).
    /// </summary>
    private async Task<List<ShopLabel>> LoadShopsAsync(IEnumerable<string> costShopIds, CancellationToken ct)
    {
        var ids = costShopIds.Distinct().ToList();
        var labels = ids.ToDictionary(id => id, id => id);

        try
        {
            var known = await _context.KnownShops
                .AsNoTracking()
                .Where(s => s.IsActive || ids.Contains(s.ShopId))
                .Select(s => new { s.ShopId, s.DisplayName })
                .ToListAsync(ct);

            var companyCodes = known
                .Where(s => !string.IsNullOrWhiteSpace(s.DisplayName))
                .Select(s => s.DisplayName)
                .Distinct()
                .ToList();
            var companyNames = await _context.Companies
                .AsNoTracking()
                .Where(c => companyCodes.Contains(c.Code))
                .Select(c => new { c.Code, c.Name })
                .ToListAsync(ct);

            foreach (var s in known)
            {
                var label = s.ShopId;
                if (!string.IsNullOrWhiteSpace(s.DisplayName))
                {
                    var company = companyNames.FirstOrDefault(c => c.Code == s.DisplayName);
                    label = company != null && !string.IsNullOrWhiteSpace(company.Name) ? company.Name : s.DisplayName;
                }
                labels[s.ShopId] = label;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "PriceCheck: shop name lookup failed; showing raw shop ids.");
        }

        return labels
            .Select(kv => new ShopLabel(kv.Key, kv.Value))
            .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}

public class PriceCheckResponse
{
    /// <summary>The code as looked up (spaces removed); null for a name search.</summary>
    public string Code { get; set; }
    public List<PriceCheckItem> Items { get; set; } = new();
    /// <summary>A name search found more than it returned.</summary>
    public bool More { get; set; }
}

public class PriceCheckItem
{
    public Guid ItemId { get; set; }
    public string ItemCode { get; set; }
    public string Name { get; set; }
    public bool Active { get; set; }
    /// <summary>Fraction (0.24 = 24%); null when the VAT class is unknown.</summary>
    public decimal? VatRate { get; set; }
    public string MainUnit { get; set; }
    /// <summary>The stored code that matched (may differ from the scanned one by leading zeros).</summary>
    public string MatchedCode { get; set; }
    public string MatchedUnit { get; set; }
    /// <summary>Main units the matched code stands for (1 for a single item, 12 for a carton of 12).</summary>
    public decimal MatchedQuantity { get; set; }
    public List<PriceCheckShop> Shops { get; set; } = new();
}

public class PriceCheckShop
{
    public string ShopId { get; set; }
    public string ShopName { get; set; }
    /// <summary>False: the shop has no purchase figures for this item (never bought it there).</summary>
    public bool HasCost { get; set; }
    /// <summary>Net of VAT, after line discounts, per main unit.</summary>
    public decimal LastPurchasePrice { get; set; }
    /// <summary>Net of VAT, per main unit.</summary>
    public decimal AverageCost { get; set; }
}
