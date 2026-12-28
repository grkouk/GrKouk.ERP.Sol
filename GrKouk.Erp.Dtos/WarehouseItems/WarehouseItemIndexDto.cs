using GrKouk.Erp.Definitions;

namespace GrKouk.Erp.Dtos.WarehouseItems
{
    /// <summary>
    /// A row of the warehouse items IndexSf grid: one row per item. The company codes come
    /// from the item's company mappings and are filled in after the page is loaded.
    /// </summary>
    public class WarehouseItemIndexDto
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public bool Active { get; set; }
        public WarehouseItemNatureEnum WarehouseItemNature { get; set; }
        public MaterialTypeEnum MaterialType { get; set; }
        public string FpaDefName { get; set; }
        public string MaterialCategoryName { get; set; }
        public string CompanyCodes { get; set; }
    }
}
