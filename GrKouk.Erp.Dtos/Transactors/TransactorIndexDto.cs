namespace GrKouk.Erp.Dtos.Transactors
{
    /// <summary>
    /// A row of the transactors IndexSf grid: one row per transactor. The company codes come
    /// from the transactor's company mappings and are filled in after the page is loaded.
    /// </summary>
    public class TransactorIndexDto
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string TaxNumber { get; set; }
        public string EMail { get; set; }
        public string City { get; set; }
        public string PhoneMobile { get; set; }
        public int TransactorTypeId { get; set; }
        public string TransactorTypeCode { get; set; }
        public string CompanyCodes { get; set; }
    }
}
