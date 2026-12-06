using System;
using System.ComponentModel.DataAnnotations;

namespace GrKouk.Erp.Domain.Shared;

/// <summary>
/// Shared item registry for syncing item definitions between shops.
/// Uses the local GUID as the shared identity (both shops start from the same DB clone).
/// Prices and stock are excluded — they are shop-specific.
/// </summary>
public class SharedItem : IHubReceivedStamp
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string Code { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; }

    public bool Active { get; set; }

    // References (GUIDs shared across shops)
    public Guid ItemCategoryId { get; set; }
    public Guid VatClassId { get; set; }
    public Guid MainUnitId { get; set; }
    public Guid? CashierDepartmentId { get; set; }

    // Family / brand assignment. Raw Guid?, no FK (registry convention, like
    // CashierDepartmentId). On update a null never overwrites a stored value
    // (non-null wins) — see SharedSyncController.Push.
    public Guid? ItemFamilyId { get; set; }
    public Guid? ItemBrandId { get; set; }

    // Classification (stored as int for flexibility)
    public int ItemNature { get; set; }
    public int ItemType { get; set; }

    // Various codes
    [MaxLength(50)]
    public string ManufacturerCode { get; set; }
    [MaxLength(50)]
    public string UpcCode { get; set; }
    [MaxLength(50)]
    public string EanCode { get; set; }

    // Costing
    public bool UseBatchTracking { get; set; }

    // Expiry rule (cashier ExpiryRequirementEnum: 0 FollowCategory, 1 Always, 2 Never) and the
    // item's own shelf life in days. Null ExpiryRequirement = no shop that knows these fields has
    // pushed this item yet; the pair is then unknown and the receiving shop keeps its own values.
    // ShelfLifeDays is only meaningful when ExpiryRequirement is set (null there = no shelf life).
    public int? ExpiryRequirement { get; set; }
    public int? ShelfLifeDays { get; set; }

    // Bottle deposit (Εγγύηση Συσκευασίας). DepositItemId points at another
    // SharedItem that represents the packaging deposit charged with this item.
    // No FK constraint here — registry table convention (raw Guid? like
    // CashierDepartmentId); enforcement lives in the cash-register DB.
    public Guid? DepositItemId { get; set; }
    public bool IsDepositItem { get; set; }

    // Two-phase delete (Workstream B). DeleteRequested is a transient, cross-shop
    // negotiation state: the item is hidden from new transactions on every shop
    // while true, but existing transactions stay intact and the request can be
    // cancelled. These flow through the normal Items push/pull LWW path.
    public bool DeleteRequested { get; set; }

    [MaxLength(50)]
    public string? DeleteRequestedByShopId { get; set; }

    public DateTime? DeleteRequestedAt { get; set; }

    // Item merge (ITEM_MERGE_PLAN.md phase 3): set on the duplicate, pointing at the item it was
    // merged into. Each shop re-points its own transactions when someone there confirms it; the
    // duplicate is then removed through the two-phase delete above. Cleared by an unmerge.
    // Raw Guid?, no FK (registry convention, as DepositItemId).
    public Guid? MergedIntoItemId { get; set; }

    // Tracking
    public DateTime ModifiedAt { get; set; }

    /// <summary>Hub clock when this change was stored; the pull filters by it.</summary>
    public DateTime ReceivedAt { get; set; }

    [Required]
    [MaxLength(50)]
    public string ModifiedByShopId { get; set; }

    public int Version { get; set; }
}
