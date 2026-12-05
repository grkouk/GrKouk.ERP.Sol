using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GrKouk.Erp.Domain.Shared;

/// <summary>
/// One purchase-invoice line of a shop's snapshot (see <see cref="SharedSupplierPriceShop"/>).
/// Replaced as a whole on every push of that shop, never edited.
///
/// The supplier is its ΑΦΜ (suppliers are per shop); the item is the shared catalog id, not a
/// foreign key, as in the other shared tables.
/// </summary>
public class SharedSupplierPriceLine
{
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ShopId { get; set; } = string.Empty;

    /// <summary>The document's id in the shop. Groups the lines of one invoice.</summary>
    public Guid DocumentId { get; set; }

    [MaxLength(50)]
    public string RefNumber { get; set; } = string.Empty;

    public DateTime TransactionDate { get; set; }

    [Required]
    [MaxLength(20)]
    public string SupplierVat { get; set; } = string.Empty;

    [MaxLength(200)]
    public string SupplierName { get; set; } = string.Empty;

    public Guid ItemId { get; set; }

    [MaxLength(20)]
    public string ItemCode { get; set; } = string.Empty;

    /// <summary>Main-unit quantity.</summary>
    [Column(TypeName = "decimal(18, 4)")]
    public decimal Quantity { get; set; }

    /// <summary>What the invoice says was paid.</summary>
    [Column(TypeName = "decimal(18, 4)")]
    public decimal PaidNet { get; set; }

    /// <summary>Stock cost after the shop's gift allocator.</summary>
    [Column(TypeName = "decimal(18, 4)")]
    public decimal CostNet { get; set; }

    public bool IsGift { get; set; }
    public bool IsOfferLinked { get; set; }
    public bool DocumentHasDepositLine { get; set; }
}
