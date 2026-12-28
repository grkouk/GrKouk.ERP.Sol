using GrKouk.Erp.Domain.CashFlow;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using GrKouk.Web.ERP.Mappings;
using GrKouk.Web.ERP.Pages.MainEntities.CashFlowAccounts;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Tests.Mappings;

/// <summary>The cash flow accounts IndexSf page: list projection, filters, search, company codes, delete checks.</summary>
public class CashFlowAccountIndexSfTests
{
    private static ApiDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApiDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Trusted_Connection=True;")
            .Options);

    [Fact]
    public void ToListDto_copies_account_fields()
    {
        var src = MappingAssert.CreateFilled<CashFlowAccount>();

        var dto = MappingAssert.AllMatchingPropertiesCopied(src, CashFlowAccountMappings.ToListDto.Compile());

        Assert.Null(dto.CompanyCodes);
    }

    [Fact]
    public void List_query_with_company_filter_translates_to_sql()
    {
        using var db = CreateContext();
        var accounts = IndexSfModel.ApplyFilters(db.CashFlowAccounts.AsNoTracking(), 3, 1);

        var sql = accounts.Select(CashFlowAccountMappings.ToListDto).ToQueryString();

        Assert.Contains("EXISTS", sql);
    }

    [Fact]
    public void Empty_filters_leave_the_query_unchanged()
    {
        using var db = CreateContext();
        var query = db.CashFlowAccounts.AsNoTracking();

        Assert.Same(query, IndexSfModel.ApplyFilters(query, 0, 0));
    }

    [Fact]
    public void Company_codes_query_translates_to_sql()
    {
        using var db = CreateContext();
        var sql = IndexSfModel.CompanyCodesQuery(db, new List<int> { 1, 2 }).ToQueryString();

        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public void Account_columns_and_company_code_lookup_translate_to_accent_insensitive_like()
    {
        using var db = CreateContext();

        var ownSql = TextSearch.Apply(db.CashFlowAccounts.AsNoTracking(), "ταμειο alpha",
            a => a.Code, a => a.Name).ToQueryString();
        var companySql = TextSearch.Apply(db.CashFlowAccountCompanyMappings.AsNoTracking(), "co",
            m => m.Company.Code).ToQueryString();

        Assert.Contains("COLLATE Greek_CI_AI LIKE", ownSql);
        Assert.Contains("COLLATE Greek_CI_AI LIKE", companySql);
    }

    [Fact]
    public async Task Empty_search_leaves_the_query_unchanged()
    {
        using var db = CreateContext();
        var query = db.CashFlowAccounts.AsNoTracking();

        // Returns before running any lookup query (no database here).
        Assert.Same(query, await IndexSfModel.SearchSpec(db).ApplyAsync(query, " a "));
    }

    [Fact]
    public void Usage_checks_translate_to_sql()
    {
        using var db = CreateContext();

        var methodsSql = db.PaymentMethods.Where(p => p.CfAccountId == 5).Select(p => p.Code).ToQueryString();
        var transactionsSql = db.TransactorTransactions.Where(t => t.CfAccountId == 5).ToQueryString();

        Assert.Contains("[CfAccountId]", methodsSql);
        Assert.Contains("[CfAccountId]", transactionsSql);
    }
}
