using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GrKouk.Erp.Definitions;
using GrKouk.Erp.Domain.Shared;
using GrKouk.Erp.Dtos.WarehouseItems;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using GrKouk.Web.ERP.Helpers.SfGrid;
using GrKouk.Web.ERP.Mappings;
using GrKouk.Web.ERP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Pages.MainEntities.Materials
{
    /// <summary>
    /// Warehouse items index built on Syncfusion controls: company, nature and status filters,
    /// the Greek/English search, a grid with server-side paging and sorting (one row per item,
    /// with the codes of every company it belongs to), and bulk delete.
    /// Paging, sorting and lookups come from the shared <see cref="SfGrid"/> helpers.
    /// </summary>
    [Authorize(Roles = "Admin,Operator")]
    public class IndexSfModel : PageModel
    {
        private readonly ApiDbContext _context;
        private readonly IWarehouseItemsManagementSrv _warehouseItemsSrv;

        public IndexSfModel(ApiDbContext context, IWarehouseItemsManagementSrv warehouseItemsSrv)
        {
            _context = context;
            _warehouseItemsSrv = warehouseItemsSrv;
        }

        public List<SfFilterItem> CompanyFilterItems { get; set; }
        public List<SfFilterItem> NatureFilterItems { get; } = SfIndexLookups.GetWarehouseItemNatureItems();
        public List<SfFilterItem> ActiveFilterItems { get; } = SfIndexLookups.GetActiveItems();

        /// <summary>Sortable grid columns. Companies are not sortable: they are loaded per page.</summary>
        private static readonly SfSortMap<WarehouseItemIndexDto> Sorts = new SfSortMap<WarehouseItemIndexDto>(p => p.Id)
            .Add("code", p => p.Code, isDefault: true)
            .Add("name", p => p.Name)
            .Add("natureName", p => p.WarehouseItemNature)
            .Add("materialCategoryName", p => p.MaterialCategoryName)
            .Add("fpaDefName", p => p.FpaDefName)
            .Add("active", p => p.Active);

        public async Task OnGetAsync()
        {
            CompanyFilterItems = await SfIndexLookups.GetCompanyItemsAsync(_context);
        }

        /// <summary>
        /// Grid data source (Syncfusion UrlAdaptor). Filters arrive in <c>dm.Params</c>
        /// (companyFilter, natureFilter, activeFilter, searchFilter); sorting and paging are the grid's own.
        /// </summary>
        public async Task<IActionResult> OnPostDataSourceAsync([FromBody] SfGridRequest dm)
        {
            int.TryParse(dm.GetString("companyFilter"), out var companyId);
            var allCompaniesId = companyId > 0 ? await FiltersHelper.GetAllCompaniesIdAsync(_context) : 0;

            var items = ApplyFilters(_context.WarehouseItems.AsNoTracking(), companyId, allCompaniesId,
                dm.GetString("natureFilter"), dm.GetString("activeFilter"));
            items = await SearchSpec(_context).ApplyAsync(items, dm.GetString("searchFilter"));

            var (rows, count) = await SfGrid.LoadPageAsync(items.Select(WarehouseItemMappings.ToIndexDto), dm, Sorts);

            var companyCodes = await CompanyCodesQuery(_context, rows.Select(r => r.Id).ToList()).ToListAsync();
            var codesByItem = companyCodes.ToLookup(c => c.WarehouseItemId, c => c.Code);
            foreach (var row in rows)
            {
                row.CompanyCodes = string.Join(", ", codesByItem[row.Id]);
            }

            return SfGrid.Result(rows.Select(ToGridRow), count, dm);
        }

        /// <summary>
        /// Company: items mapped to that company or to the "all companies" company (as the old page).
        /// Nature and status: "" means all.
        /// </summary>
        public static IQueryable<WarehouseItem> ApplyFilters(IQueryable<WarehouseItem> items,
            int companyId, int allCompaniesId, string natureFilter, string activeFilter)
        {
            if (companyId > 0)
            {
                items = items.Where(i => i.CompanyMappings.Any(m => m.CompanyId == companyId || m.CompanyId == allCompaniesId));
            }

            if (int.TryParse(natureFilter, out var nature))
            {
                var natureValue = (WarehouseItemNatureEnum)nature;
                items = items.Where(i => i.WarehouseItemNature == natureValue);
            }

            switch (activeFilter)
            {
                case "1":
                    items = items.Where(i => i.Active);
                    break;
                case "0":
                    items = items.Where(i => !i.Active);
                    break;
            }

            return items;
        }

        /// <summary>
        /// The search box looks in the item's own text columns and in the small related tables:
        /// category, ΦΠΑ, the alternative item codes (supplier codes, barcodes) and the companies.
        /// The related tables are searched first and the items filtered by their ids.
        /// </summary>
        public static TextSearchSpec<WarehouseItem> SearchSpec(ApiDbContext context) =>
            TextSearch.For<WarehouseItem>()
                .Column(i => i.Code)
                .Column(i => i.Name)
                .Column(i => i.ShortDescription)
                .Column(i => i.BarCode)
                .Column(i => i.ManufacturerCode)
                .Lookup(context.MaterialCategories, c => c.Id, i => i.MaterialCategoryId, c => c.Name)
                .Lookup(context.FpaKategories, f => f.Id, i => i.FpaDefId, f => f.Name)
                .Lookup(context.WrItemCodes, c => c.WarehouseItemId, i => i.Id, c => c.Code)
                .Lookup(context.CompanyWarehouseItemMappings, m => m.WarehouseItemId, i => i.Id, m => m.Company.Code);

        /// <summary>The company codes of the given items, in code order.</summary>
        public static IQueryable<ItemCompanyCode> CompanyCodesQuery(ApiDbContext context, List<int> itemIds) =>
            context.CompanyWarehouseItemMappings.AsNoTracking()
                .Where(m => itemIds.Contains(m.WarehouseItemId))
                .OrderBy(m => m.Company.Code)
                .Select(m => new ItemCompanyCode(m.WarehouseItemId, m.Company.Code));

        public record ItemCompanyCode(int WarehouseItemId, string Code);

        /// <summary>
        /// Deletes the selected items in one transaction (all or nothing), through the same service
        /// as the Delete page. Items with movements or used by a definition are refused.
        /// </summary>
        public async Task<IActionResult> OnPostDeleteSelectedAsync([FromBody] SfDeleteSelectedRequest request)
        {
            if (request?.Ids == null || request.Ids.Count == 0)
            {
                return BadRequest(new { error = "Nothing selected" });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            foreach (var id in request.Ids)
            {
                var srvResult = await _warehouseItemsSrv.DeleteWarehouseItemAsync(id);
                if (!srvResult.Success)
                {
                    await transaction.RollbackAsync();
                    var code = await _context.WarehouseItems.AsNoTracking()
                        .Where(i => i.Id == id).Select(i => i.Code).FirstOrDefaultAsync();
                    var message = srvResult.ErrorCode == "INTERNAL_ERROR"
                        ? "Το είδος έχει κινήσεις και δεν μπορεί να διαγραφεί"
                        : srvResult.ErrorMessage;
                    return BadRequest(new { error = $"{code}: {message}. Nothing was deleted." });
                }
            }
            await transaction.CommitAsync();

            return new JsonResult(new { deleted = request.Ids.Count });
        }

        private static object ToGridRow(WarehouseItemIndexDto p) => new
        {
            p.Id,
            p.Code,
            p.Name,
            NatureName = p.WarehouseItemNature.GetDescription(),
            p.MaterialCategoryName,
            p.FpaDefName,
            p.CompanyCodes,
            p.Active
        };
    }
}
