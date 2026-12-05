using System;
using System.ComponentModel.DataAnnotations;

namespace GrKouk.Erp.Domain.Shared;

/// <summary>
/// The header of one shop's purchase-price snapshot (cash register INFO_REPORTS_PLAN.md §8.3, R7
/// phase B). A shop sends its purchase-invoice lines of the last months as a whole; the hub replaces
/// the shop's previous lines in <see cref="SharedSupplierPriceLine"/> and stamps this row. The other
/// shops pull the snapshots that changed since their last pull.
///
/// Only purchase prices cross here. Supplier codes keep their own channel, and their price history
/// still does not cross shops.
/// </summary>
public class SharedSupplierPriceShop
{
    [Key]
    [MaxLength(50)]
    public string ShopId { get; set; } = string.Empty;

    /// <summary>First day of the window the lines cover.</summary>
    public DateTime WindowFrom { get; set; }

    /// <summary>The shop's first purchase line on a deposit item; null = it has not started.</summary>
    public DateTime? DepositStart { get; set; }

    [MaxLength(64)]
    public string ContentHash { get; set; } = string.Empty;

    public int LineCount { get; set; }

    /// <summary>Server time (UTC) the snapshot was stored. The pull filters on it.</summary>
    public DateTime ReceivedAt { get; set; }
}
