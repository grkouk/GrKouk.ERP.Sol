using System;
using System.Collections.Generic;

namespace GrKouk.Erp.Dtos.Sync;

// Purchase prices between shops (cash register INFO_REPORTS_PLAN.md §8.3, R7 phase B). Mirror to
// the cash register's GrKoukOrg.Erp.Dtos copy (SharedSupplierPriceDtos.cs).

/// <summary>
/// One purchase-invoice line of a shop, as the cash register's supplier price comparison reads it.
/// The supplier travels by ΑΦΜ, because suppliers are per shop; the item by its shared catalog id.
/// </summary>
public class SharedSupplierPriceLineDto
{
    public Guid DocumentId { get; set; }
    public string RefNumber { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }

    /// <summary>Digits only, no EL prefix, no leading zeros.</summary>
    public string SupplierVat { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;

    public Guid ItemId { get; set; }
    public string ItemCode { get; set; } = string.Empty;

    /// <summary>Main-unit quantity.</summary>
    public decimal Quantity { get; set; }

    /// <summary>What the invoice says was paid (PaperNetAmount ?? NetAmount).</summary>
    public decimal PaidNet { get; set; }

    /// <summary>Stock cost after the gift allocator (CostNetAmount ?? NetAmount).</summary>
    public decimal CostNet { get; set; }

    public bool IsGift { get; set; }
    public bool IsOfferLinked { get; set; }

    /// <summary>The line's document also has a line on a deposit item.</summary>
    public bool DocumentHasDepositLine { get; set; }
}

/// <summary>
/// A shop's whole snapshot: its purchase lines of the window. The hub replaces the shop's previous
/// snapshot with it, so a deleted or edited document never lingers.
/// </summary>
public class SupplierPricePushRequestDto
{
    public string ShopId { get; set; } = string.Empty;

    /// <summary>First day of the window the lines cover.</summary>
    public DateTime WindowFrom { get; set; }

    /// <summary>The shop's first purchase line on a deposit item; null = not started.</summary>
    public DateTime? DepositStart { get; set; }

    /// <summary>Of the content, so the shop can tell it has nothing new to send.</summary>
    public string ContentHash { get; set; } = string.Empty;

    public List<SharedSupplierPriceLineDto> Lines { get; set; } = new();
}

public class SupplierPricePushResponseDto
{
    public int Stored { get; set; }
    public DateTime ServerTimestamp { get; set; }
}

/// <summary>Another shop's snapshot, as the hub holds it.</summary>
public class SharedSupplierPriceShopDto
{
    public string ShopId { get; set; } = string.Empty;

    /// <summary>The shop's company name on the hub, else its company code, else its id.</summary>
    public string ShopName { get; set; } = string.Empty;

    public DateTime WindowFrom { get; set; }
    public DateTime? DepositStart { get; set; }

    /// <summary>Server time (UTC) the hub took this snapshot.</summary>
    public DateTime ReceivedAt { get; set; }

    public List<SharedSupplierPriceLineDto> Lines { get; set; } = new();
}

public class SupplierPricePullResponseDto
{
    /// <summary>The other shops whose snapshot changed since the time asked; all of them without one.</summary>
    public List<SharedSupplierPriceShopDto> Shops { get; set; } = new();

    /// <summary>Taken before reading. The shop's next pull asks from here.</summary>
    public DateTime ServerTimestamp { get; set; }
}
