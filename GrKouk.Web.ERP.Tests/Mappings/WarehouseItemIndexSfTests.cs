using GrKouk.Erp.Definitions;
using GrKouk.Erp.Domain.DocDefinitions;
using GrKouk.Erp.Domain.Shared;
using GrKouk.Web.ERP.Data;
using GrKouk.Web.ERP.Helpers;
using GrKouk.Web.ERP.Helpers.SfGrid;
using GrKouk.Web.ERP.Mappings;
using GrKouk.Web.ERP.Pages.MainEntities.Materials;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Tests.Mappings;

/// <summary>The warehouse items IndexSf page: list projection, filters, search and company codes.</summary>
public class WarehouseItemIndexSfTests
{
    private static ApiDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApiDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Trusted_Connection=True;")
            .Options);

    [Fact]
    public void ToIndexDto_copies_item_fields_and_flattens_navigations()
    {
        var src = MappingAssert.CreateFilled<WarehouseItem>();
        src.FpaDef = new FpaDef { Name = "FPA24" };
        src.MaterialCaterory = new MaterialCategory { Name = "CAT" };

        var dto = MappingAssert.AllMatchingPropertiesCopied(src, WarehouseItemMappings.ToIndexDto.Compile());

        Assert.Equal("FPA24", dto.FpaDefName);
        Assert.Equal("CAT", dto.MaterialCategoryName);
        Assert.Null(dto.CompanyCodes);
    }

    [Fact]
    public void List_query_with_every_filter_translates_to_sql()
    {
        using var db = CreateContext();
        var items = IndexSfModel.ApplyFilters(db.WarehouseItems.AsNoTracking(), 3, 1, "1", "1");

        var sql = items.Select(WarehouseItemMappings.ToIndexDto).ToQueryString();

        Assert.Contains("EXISTS", sql);
        Assert.Contains("[WarehouseItemNature]", sql);
        Assert.Contains("[Active]", sql);
    }

    [Fact]
    public void Empty_filters_leave_the_query_unchanged()
    {
        using var db = CreateContext();
        var query = db.WarehouseItems.AsNoTracking();

        Assert.Same(query, IndexSfModel.ApplyFilters(query, 0, 0, "", ""));
    }

    [Fact]
    public void Company_codes_query_translates_to_sql()
    {
        using var db = CreateContext();
        var sql = IndexSfModel.CompanyCodesQuery(db, new List<int> { 1, 2 }).ToQueryString();

        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public void Item_columns_and_company_code_lookup_translate_to_accent_insensitive_like()
    {
        using var db = CreateContext();

        var itemSql = TextSearch.Apply(db.WarehouseItems.AsNoTracking(), "κοκα cola",
            i => i.Code, i => i.Name, i => i.ShortDescription, i => i.BarCode, i => i.ManufacturerCode).ToQueryString();
        var companySql = TextSearch.Apply(db.CompanyWarehouseItemMappings.AsNoTracking(), "co",
            m => m.Company.Code).ToQueryString();

        Assert.Contains("COLLATE Greek_CI_AI LIKE", itemSql);
        Assert.Contains("COLLATE Greek_CI_AI LIKE", companySql);
    }

    [Fact]
    public async Task Empty_search_leaves_the_query_unchanged()
    {
        using var db = CreateContext();
        var query = db.WarehouseItems.AsNoTracking();

        // Returns before running any lookup query (no database here).
        Assert.Same(query, await IndexSfModel.SearchSpec(db).ApplyAsync(query, " a "));
    }

    [Fact]
    public void Nature_filter_items_start_with_all_and_list_every_nature()
    {
        var items = SfIndexLookups.GetWarehouseItemNatureItems();

        Assert.Equal("", items[0].Value);
        Assert.Equal(Enum.GetValues<WarehouseItemNatureEnum>().Length + 1, items.Count);
        Assert.Contains(items, i => i.Value == "1" && i.Text == "Εμπόρευμα");
    }
}
