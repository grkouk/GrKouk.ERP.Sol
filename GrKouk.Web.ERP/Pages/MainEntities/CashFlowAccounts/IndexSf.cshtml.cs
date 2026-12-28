using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GrKouk.Erp.Domain.CashFlow;
using GrKouk.Erp.Dtos.CashFlowAccounts;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using GrKouk.Web.ERP.Helpers.SfGrid;
using GrKouk.Web.ERP.Mappings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Pages.MainEntities.CashFlowAccounts
{
    /// <summary>
    /// Cash flow accounts index built on Syncfusion controls: company filter, the Greek/English
    /// search, a grid with server-side paging and sorting (one row per account, with the codes of
    /// every company it belongs to) and bulk delete.
    /// Paging, sorting and lookups come from the shared <see cref="SfGrid"/> helpers.
    /// </summary>
    [Authorize(Roles = "Admin,Operator")]
    public class IndexSfModel : PageModel
    {
        private readonly ApiDbContext _context;

        public IndexSfModel(ApiDbContext context)
        {
            _context = context;
        }

        public List<SfFilterItem> CompanyFilterItems { get; set; }

        /// <summary>Sortable grid columns. Companies are not sortable: they are loaded per page.</summary>
        private static readonly SfSortMap<CashFlowAccountListDto> Sorts = new SfSortMap<CashFlowAccountListDto>(p => p.Id)
            .Add("code", p => p.Code, isDefault: true)
            .Add("name", p => p.Name);

        public async Task OnGetAsync()
        {
            CompanyFilterItems = await SfIndexLookups.GetCompanyItemsAsync(_context);
        }

        /// <summary>
        /// Grid data source (Syncfusion UrlAdaptor). Filters arrive in <c>dm.Params</c>
        /// (companyFilter, searchFilter); sorting and paging are the grid's own.
        /// </summary>
        public async Task<IActionResult> OnPostDataSourceAsync([FromBody] SfGridRequest dm)
        {
            int.TryParse(dm.GetString("companyFilter"), out var companyId);
            var allCompaniesId = companyId > 0 ? await FiltersHelper.GetAllCompaniesIdAsync(_context) : 0;

            var accounts = ApplyFilters(_context.CashFlowAccounts.AsNoTracking(), companyId, allCompaniesId);
            accounts = await SearchSpec(_context).ApplyAsync(accounts, dm.GetString("searchFilter"));

            var (rows, count) = await SfGrid.LoadPageAsync(accounts.Select(CashFlowAccountMappings.ToListDto), dm, Sorts);

            var companyCodes = await CompanyCodesQuery(_context, rows.Select(r => r.Id).ToList()).ToListAsync();
            var codesByAccount = companyCodes.ToLookup(c => c.CashFlowAccountId, c => c.Code);
            foreach (var row in rows)
            {
                row.CompanyCodes = string.Join(", ", codesByAccount[row.Id]);
            }

            return SfGrid.Result(rows, count, dm);
        }

        /// <summary>Company: accounts mapped to that company or to the "all companies" company (as the old page).</summary>
        public static IQueryable<CashFlowAccount> ApplyFilters(IQueryable<CashFlowAccount> accounts,
            int companyId, int allCompaniesId)
        {
            if (companyId > 0)
            {
                accounts = accounts.Where(a =>
                    a.CompanyMappings.Any(m => m.CompanyId == companyId || m.CompanyId == allCompaniesId));
            }
            return accounts;
        }

        /// <summary>The search box looks in code and name, and in the company codes (searched first).</summary>
        public static TextSearchSpec<CashFlowAccount> SearchSpec(ApiDbContext context) =>
            TextSearch.For<CashFlowAccount>()
                .Column(a => a.Code)
                .Column(a => a.Name)
                .Lookup(context.CashFlowAccountCompanyMappings, m => m.CashFlowAccountId, a => a.Id, m => m.Company.Code);

        /// <summary>The company codes of the given accounts, in code order.</summary>
        public static IQueryable<AccountCompanyCode> CompanyCodesQuery(ApiDbContext context, List<int> accountIds) =>
            context.CashFlowAccountCompanyMappings.AsNoTracking()
                .Where(m => accountIds.Contains(m.CashFlowAccountId))
                .OrderBy(m => m.Company.Code)
                .Select(m => new AccountCompanyCode(m.CashFlowAccountId, m.Company.Code));

        public record AccountCompanyCode(int CashFlowAccountId, string Code);

        /// <summary>
        /// Deletes the selected accounts with their company mappings, in one transaction (all or
        /// nothing). Accounts with transactions or used by payment methods are refused.
        /// </summary>
        public async Task<IActionResult> OnPostDeleteSelectedAsync([FromBody] SfDeleteSelectedRequest request)
        {
            if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }
            if (request?.Ids == null || request.Ids.Count == 0)
            {
                return BadRequest(new { error = "Nothing selected" });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            foreach (var id in request.Ids)
            {
                var account = await _context.CashFlowAccounts.FindAsync(id);
                if (account == null)
                {
                    continue;
                }
                var error = await CashFlowAccountDeletion.DeleteAsync(_context, account);
                if (error != null)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { error = $"{error}. Nothing was deleted." });
                }
            }
            await transaction.CommitAsync();

            return new JsonResult(new { deleted = request.Ids.Count });
        }
    }
}
