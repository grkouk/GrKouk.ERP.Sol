using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GrKouk.Erp.Definitions;
using GrKouk.Erp.Domain.Shared;
using GrKouk.Erp.Dtos.Transactors;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using GrKouk.Web.ERP.Helpers.SfGrid;
using GrKouk.Web.ERP.Mappings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.Erp.Pages.MainEntities.Transactors
{
    /// <summary>
    /// Transactors index built on Syncfusion controls: company and type filters, the
    /// Greek/English search, a grid with server-side paging and sorting (one row per transactor,
    /// with the codes of every company it belongs to), the transactor diaries and bulk delete.
    /// Paging, sorting and lookups come from the shared <see cref="SfGrid"/> helpers.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class IndexSfModel : PageModel
    {
        private readonly ApiDbContext _context;

        public IndexSfModel(ApiDbContext context)
        {
            _context = context;
        }

        public List<SfFilterItem> CompanyFilterItems { get; set; }
        public List<SfFilterItem> TypeFilterItems { get; set; }
        public List<SfFilterItem> Diaries { get; set; }

        /// <summary>Sortable grid columns. Companies are not sortable: they are loaded per page.</summary>
        private static readonly SfSortMap<TransactorIndexDto> Sorts = new SfSortMap<TransactorIndexDto>(p => p.Id)
            .Add("name", p => p.Name, isDefault: true)
            .Add("code", p => p.Code)
            .Add("taxNumber", p => p.TaxNumber)
            .Add("eMail", p => p.EMail)
            .Add("city", p => p.City)
            .Add("phoneMobile", p => p.PhoneMobile)
            .Add("transactorTypeCode", p => p.TransactorTypeCode);

        public async Task OnGetAsync()
        {
            CompanyFilterItems = await SfIndexLookups.GetCompanyItemsAsync(_context);
            TypeFilterItems = await SfIndexLookups.GetTransactorTypeItemsAsync(_context);
            Diaries = await SfIndexLookups.GetDiaryItemsAsync(_context, DiaryTypeEnum.DiaryTypeEnumTransactors);
        }

        /// <summary>
        /// Grid data source (Syncfusion UrlAdaptor). Filters arrive in <c>dm.Params</c>
        /// (companyFilter, transactorTypeFilter, searchFilter); sorting and paging are the grid's own.
        /// </summary>
        public async Task<IActionResult> OnPostDataSourceAsync([FromBody] SfGridRequest dm)
        {
            int.TryParse(dm.GetString("companyFilter"), out var companyId);
            var allCompaniesId = companyId > 0 ? await FiltersHelper.GetAllCompaniesIdAsync(_context) : 0;
            int.TryParse(dm.GetString("transactorTypeFilter"), out var typeId);

            var transactors = ApplyFilters(_context.Transactors.AsNoTracking(), companyId, allCompaniesId, typeId);
            transactors = await SearchSpec(_context).ApplyAsync(transactors, dm.GetString("searchFilter"));

            var (rows, count) = await SfGrid.LoadPageAsync(transactors.Select(TransactorMappings.ToIndexDto), dm, Sorts);

            var companyCodes = await CompanyCodesQuery(_context, rows.Select(r => r.Id).ToList()).ToListAsync();
            var codesByTransactor = companyCodes.ToLookup(c => c.TransactorId, c => c.Code);
            foreach (var row in rows)
            {
                row.CompanyCodes = string.Join(", ", codesByTransactor[row.Id]);
            }

            return SfGrid.Result(rows, count, dm);
        }

        /// <summary>
        /// Company: transactors mapped to that company or to the "all companies" company (as the old page).
        /// Type: 0 means all.
        /// </summary>
        public static IQueryable<Transactor> ApplyFilters(IQueryable<Transactor> transactors,
            int companyId, int allCompaniesId, int typeId)
        {
            if (companyId > 0)
            {
                transactors = transactors.Where(t =>
                    t.TransactorCompanyMappings.Any(m => m.CompanyId == companyId || m.CompanyId == allCompaniesId));
            }

            if (typeId > 0)
            {
                transactors = transactors.Where(t => t.TransactorTypeId == typeId);
            }

            return transactors;
        }

        /// <summary>
        /// The search box looks in the transactor's own text columns (name, code, ΑΦΜ, email,
        /// address, city, phones) and in the type and company tables, searched first.
        /// </summary>
        public static TextSearchSpec<Transactor> SearchSpec(ApiDbContext context) =>
            TextSearch.For<Transactor>()
                .Column(t => t.Name)
                .Column(t => t.Code)
                .Column(t => t.TaxNumber)
                .Column(t => t.EMail)
                .Column(t => t.Address)
                .Column(t => t.City)
                .Column(t => t.PhoneWork)
                .Column(t => t.PhoneMobile)
                .Column(t => t.PhoneFax)
                .Lookup(context.TransactorTypes, y => y.Id, t => t.TransactorTypeId, y => y.Code, y => y.Name)
                .Lookup(context.TransactorCompanyMappings, m => m.TransactorId, t => t.Id, m => m.Company.Code);

        /// <summary>The company codes of the given transactors, in code order.</summary>
        public static IQueryable<TransactorCompanyCode> CompanyCodesQuery(ApiDbContext context, List<int> transactorIds) =>
            context.TransactorCompanyMappings.AsNoTracking()
                .Where(m => transactorIds.Contains(m.TransactorId))
                .OrderBy(m => m.Company.Code)
                .Select(m => new TransactorCompanyCode(m.TransactorId, m.Company.Code));

        public record TransactorCompanyCode(int TransactorId, string Code);

        /// <summary>
        /// Deletes the selected transactors with their company mappings, in one transaction
        /// (all or nothing). A transactor with documents or transactions is refused by the database;
        /// the error names it.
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
                var transactor = await _context.Transactors.FindAsync(id);
                if (transactor == null)
                {
                    continue;
                }
                var error = await TransactorDeletion.DeleteAsync(_context, transactor);
                if (error != null)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { error = $"{transactor.Code} {error}. Nothing was deleted." });
                }
            }
            await transaction.CommitAsync();

            return new JsonResult(new { deleted = request.Ids.Count });
        }
    }
}
