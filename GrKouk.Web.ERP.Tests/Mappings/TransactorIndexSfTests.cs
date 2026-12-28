using GrKouk.Erp.Domain.Shared;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using GrKouk.Web.ERP.Mappings;
using GrKouk.Web.Erp.Pages.MainEntities.Transactors;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Tests.Mappings;

/// <summary>The transactors IndexSf page: list projection, filters, search and company codes.</summary>
public class TransactorIndexSfTests
{
    private static ApiDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApiDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Trusted_Connection=True;")
            .Options);

    [Fact]
    public void ToIndexDto_copies_transactor_fields_and_the_type_code()
    {
        var src = MappingAssert.CreateFilled<Transactor>();
        src.TransactorType = new TransactorType { Code = "CUST" };

        var dto = MappingAssert.AllMatchingPropertiesCopied(src, TransactorMappings.ToIndexDto.Compile());

        Assert.Equal("CUST", dto.TransactorTypeCode);
        Assert.Null(dto.CompanyCodes);
    }

    [Fact]
    public void List_query_with_every_filter_translates_to_sql()
    {
        using var db = CreateContext();
        var transactors = IndexSfModel.ApplyFilters(db.Transactors.AsNoTracking(), 3, 1, 2);

        var sql = transactors.Select(TransactorMappings.ToIndexDto).ToQueryString();

        Assert.Contains("EXISTS", sql);
        Assert.Contains("[TransactorTypeId]", sql);
    }

    [Fact]
    public void Empty_filters_leave_the_query_unchanged()
    {
        using var db = CreateContext();
        var query = db.Transactors.AsNoTracking();

        Assert.Same(query, IndexSfModel.ApplyFilters(query, 0, 0, 0));
    }

    [Fact]
    public void Company_codes_query_translates_to_sql()
    {
        using var db = CreateContext();
        var sql = IndexSfModel.CompanyCodesQuery(db, new List<int> { 1, 2 }).ToQueryString();

        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public void Transactor_columns_and_company_code_lookup_translate_to_accent_insensitive_like()
    {
        using var db = CreateContext();

        var ownSql = TextSearch.Apply(db.Transactors.AsNoTracking(), "παπαδ 6944",
            t => t.Name, t => t.Code, t => t.TaxNumber, t => t.EMail, t => t.PhoneMobile).ToQueryString();
        var companySql = TextSearch.Apply(db.TransactorCompanyMappings.AsNoTracking(), "co",
            m => m.Company.Code).ToQueryString();

        Assert.Contains("COLLATE Greek_CI_AI LIKE", ownSql);
        Assert.Contains("COLLATE Greek_CI_AI LIKE", companySql);
    }

    [Fact]
    public async Task Empty_search_leaves_the_query_unchanged()
    {
        using var db = CreateContext();
        var query = db.Transactors.AsNoTracking();

        // Returns before running any lookup query (no database here).
        Assert.Same(query, await IndexSfModel.SearchSpec(db).ApplyAsync(query, " a "));
    }
}
