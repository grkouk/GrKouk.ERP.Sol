using GrKouk.Erp.Domain.CashFlow;
using GrKouk.Erp.Domain.DocDefinitions;
using GrKouk.Erp.Domain.MediaEntities;
using GrKouk.Erp.Domain.RecurringTransactions;
using GrKouk.Erp.Domain.Shared;
using GrKouk.Erp.Domain.Sync;
using GrKouk.Erp.Domain.Warehouses;
using GrKouk.Web.ERP.Helpers;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Data
{
    public class ApiDbContext : IdentityDbContext
    {
        public ApiDbContext(DbContextOptions<ApiDbContext> options)
            : base(options)
        {
        }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Transactor> Transactors { get; set; }
        public DbSet<FinDiaryTransaction> FinDiaryTransactions { get; set; }
        public DbSet<FinTransCategory> FinTransCategories { get; set; }
        public DbSet<TransactorType> TransactorTypes { get; set; }
        public DbSet<Section> Sections { get; set; }
        public DbSet<FiscalPeriod> FiscalPeriods { get; set; }

        public DbSet<RevenueCentre> RevenueCentres { get; set; }
        public DbSet<CostCentre> CostCentres { get; set; }
        public DbSet<FinancialMovement> FinancialMovements { get; set; }

        public DbSet<FpaDef> FpaKategories { get; set; }
        public DbSet<ErpFinancialAggregateDef> ErpFinancialAggregateDefs { get; set; }
        public DbSet<TransWarehouseDef> TransWarehouseDefs { get; set; }
        public DbSet<TransWarehouseDocTypeDef> TransWarehouseDocTypeDefs { get; set; }
        public DbSet<TransWarehouseDocSeriesDef> TransWarehouseDocSeriesDefs { get; set; }

        public DbSet<MeasureUnit> MeasureUnits { get; set; }
        public DbSet<MaterialCategory> MaterialCategories { get; set; }
        public DbSet<WarehouseItem> WarehouseItems { get; set; }

        public DbSet<WarehouseTransaction> WarehouseTransactions { get; set; }

        public DbSet<BuyDocTypeDef> BuyDocTypeDefs { get; set; }
        public DbSet<BuyDocSeriesDef> BuyDocSeriesDefs { get; set; }
        public DbSet<BuyDocLine> BuyDocLines { get; set; }
        public DbSet<BuyDocument> BuyDocuments { get; set; }
        public DbSet<TransExpenseDef> TransExpenseDefs { get; set; }
        public DbSet<TransactorTransaction> TransactorTransactions { get; set; }
        public DbSet<TransTransactorDef> TransTransactorDefs { get; set; }
        public DbSet<TransTransactorDocTypeDef> TransTransactorDocTypeDefs { get; set; }
        public DbSet<TransTransactorDocSeriesDef> TransTransactorDocSeriesDefs { get; set; }
        public DbSet<SellDocTypeDef> SellDocTypeDefs { get; set; }
        public DbSet<SellDocSeriesDef> SellDocSeriesDefs { get; set; }
        public DbSet<SellDocLine> SellDocLines { get; set; }
        public DbSet<SellDocument> SellDocuments { get; set; }
        // public DbSet<WarehouseItemCode> WarehouseItemsCodes { get; set; }
        public DbSet<DiaryDef> DiaryDefs { get; set; }
        public DbSet<CashRegCategory> CashRegCategories { get; set; }
        public DbSet<ClientProfile> ClientProfiles { get; set; }
        public DbSet<CrCatWarehouseItem> CrCatWarehouseItems { get; set; }
        public DbSet<MediaEntry> MediaEntries { get; set; }
        public DbSet<ProductMedia> ProductMedia { get; set; }
        public DbSet<PaymentMethod> PaymentMethods { get; set; }
        public DbSet<ProductRecipeLine> ProductRecipeLines { get; set; }
        public DbSet<ProductRecipe> ProductRecipes { get; set; }
        public DbSet<GlobalSettings> GlobalSettings { get; set; }
        public DbSet<BuyDocTransPaymentMapping> BuyDocTransPaymentMappings { get; set; }
        public DbSet<SellDocTransPaymentMapping> SellDocTransPaymentMappings { get; set; }
        public DbSet<Currency> Currencies { get; set; }
        public DbSet<ExchangeRate> ExchangeRates { get; set; }
        public DbSet<TransactorCompanyMapping> TransactorCompanyMappings { get; set; }
        public DbSet<SalesChannel> SalesChannels { get; set; }
        public DbSet<WrItemCode> WrItemCodes { get; set; }
        public DbSet<AppSetting> AppSettings { get; set; }
        public DbSet<RecurringTransDocLine> RecurringTransDocLines { get; set; }
        public DbSet<RecurringTransDoc> RecurringTransDocs { get; set; }
        public DbSet<CompanyWarehouseItemMapping> CompanyWarehouseItemMappings { get; set; }
        public DbSet<CashFlowAccount> CashFlowAccounts { get; set; }
        public DbSet<CashFlowTransactionDef> CashFlowTransactionDefs { get; set; }
        public DbSet<CashFlowDocTypeDef> CashFlowDocTypeDefs { get; set; }
        public DbSet<CashFlowDocSeriesDef> CashFlowDocSeriesDefs { get; set; }
        public DbSet<CashFlowAccountTransaction> CashFlowAccountTransactions { get; set; }
        public DbSet<CashFlowAccountCompanyMapping> CashFlowAccountCompanyMappings { get; set; }
        public DbSet<ProfitCentre> ProfitCentres { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<SyncItemFamily> SyncItemFamilies { get; set; }
        public DbSet<SynchronizationLog> SynchronizationLogs { get; set; }
        public DbSet<SyncUnitOfMeasurement> SyncUnitOfMeasurements { get; set; }
        public DbSet<SyncBuyDocument> SyncBuyDocuments { get; set; }
        public DbSet<SyncSaleDocument> SyncSaleDocuments { get; set; }
        public DbSet<SyncSupplier> SyncSuppliers { get; set; }
        public DbSet<UploadedBuyDocument> UploadedBuyDocuments { get; set; }
        public DbSet<UploadedSellDocument> UploadedSellDocuments { get; set; }
        public DbSet<UploadedDayCloseSubmission> UploadedDayCloseSubmissions { get; set; }

        public DbSet<Warehouse> Warehouses { get; set; }

        public DbSet<WarehouseCompanyMapping> WarehouseCompanyMappings { get; set; }

        // Shared item registry (cross-shop sync)
        public DbSet<SharedItem> SharedItems { get; set; }
        public DbSet<SharedItemCategory> SharedItemCategories { get; set; }
        public DbSet<SharedItemFamily> SharedItemFamilies { get; set; }
        public DbSet<SharedItemBrand> SharedItemBrands { get; set; }
        public DbSet<SharedVatClass> SharedVatClasses { get; set; }
        public DbSet<SharedMeasureUnit> SharedMeasureUnits { get; set; }
        public DbSet<SharedCashierDepartment> SharedCashierDepartments { get; set; }
        public DbSet<SharedItemCode> SharedItemCodes { get; set; }
        public DbSet<SharedItemPrice> SharedItemPrices { get; set; }
        public DbSet<SharedItemErpMapping> SharedItemErpMappings { get; set; }
        public DbSet<SharedItemErpMappingDeletion> SharedItemErpMappingDeletions { get; set; }
        public DbSet<SharedItemCodeDeletion> SharedItemCodeDeletions { get; set; }
        public DbSet<SharedItemPriceLevelMappingDeletion> SharedItemPriceLevelMappingDeletions { get; set; }
        public DbSet<KnownShop> KnownShops { get; set; }
        public DbSet<SharedTombstoneAck> SharedTombstoneAcks { get; set; }
        public DbSet<SharedItemDeleteReadiness> SharedItemDeleteReadinesses { get; set; }
        public DbSet<SharedItemDeletion> SharedItemDeletions { get; set; }
        public DbSet<SharedItemCost> SharedItemCosts { get; set; }
        public DbSet<SharedInventory> SharedInventories { get; set; }
        public DbSet<SharedStockTransfer> SharedStockTransfers { get; set; }
        public DbSet<SharedStockTransferLine> SharedStockTransferLines { get; set; }
        public DbSet<SharedStockRequest> SharedStockRequests { get; set; }
        public DbSet<SharedStockRequestLine> SharedStockRequestLines { get; set; }
        public DbSet<SharedStockRequestFulfillment> SharedStockRequestFulfillments { get; set; }
        public DbSet<SharedStockRequestFulfillmentLine> SharedStockRequestFulfillmentLines { get; set; }

        // myDATA reconciliation: the shops' answers, shared through the ERP
        public DbSet<MyDataShopClaim> MyDataShopClaims { get; set; }
        public DbSet<MyDataShopPublish> MyDataShopPublishes { get; set; }
        public DbSet<MyDataIssuerRule> MyDataIssuerRules { get; set; }

        // Supplier codes shared between the shops, keyed by ΑΦΜ
        public DbSet<SharedSupplierItemCode> SharedSupplierItemCodes { get; set; }

        // Purchase prices shared between the shops: one replaceable snapshot per shop
        public DbSet<SharedSupplierPriceShop> SharedSupplierPriceShops { get; set; }
        public DbSet<SharedSupplierPriceLine> SharedSupplierPriceLines { get; set; }

       // public DbSet<SyncItem> SyncItems { get; set; }
        

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<FinDiaryTransaction>().HasIndex(c => c.TransactionDate);

            modelBuilder.Entity<FinDiaryTransaction>()
                .HasOne(c => c.FinTransCategory)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinTransCategory>().HasIndex(c => c.Code);

            modelBuilder.Entity<FinDiaryTransaction>()
                .HasOne(en => en.Transactor)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinDiaryTransaction>()
                .HasOne(en => en.Company)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinDiaryTransaction>()
                .HasOne(en => en.CostCentre)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinDiaryTransaction>()
                .HasOne(en => en.RevenueCentre)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);



            modelBuilder.Entity<FpaDef>(entity =>
            {
                entity.HasIndex(c => c.Code)
                    .IsUnique();
                entity.Property(e => e.CompanyId).HasDefaultValue(1);
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(e => e.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            modelBuilder.Entity<ErpFinancialAggregateDef>(entity =>
            {
                entity.HasIndex(e => new { e.WarehouseItemNature, e.FpaDefId })
                    .IsUnique();
                entity.HasOne(e => e.FpaDef)
                    .WithMany()
                    .HasForeignKey(e => e.FpaDefId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.WarehouseItem)
                    .WithMany()
                    .HasForeignKey(e => e.WarehouseItemId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.Property(e => e.DateCreated)
                    .HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.DateLastModified)
                    .HasDefaultValueSql("GETUTCDATE()");
            });


            modelBuilder.Entity<PaymentMethod>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();
                entity.Property(e => e.CompanyId).HasDefaultValue(1);
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
        
                entity.Property(e => e.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
                
            });
            modelBuilder.Entity<FinancialMovement>()
                .HasIndex(c => c.Code)
                .IsUnique();


            modelBuilder.Entity<TransWarehouseDocTypeDef>()
                .HasOne(bd => bd.TransWarehouseDef)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TransWarehouseDocSeriesDef>()
                .HasOne(bd => bd.TransWarehouseDocTypeDef)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TransWarehouseDef>()
                .HasIndex(c => c.Code)
                .IsUnique();

            modelBuilder.Entity<TransWarehouseDocTypeDef>()
                .HasIndex(c => c.Code)
                .IsUnique();

            modelBuilder.Entity<TransWarehouseDocSeriesDef>()
                .HasIndex(c => c.Code)
                .IsUnique();


            modelBuilder.Entity<Section>(entity =>
            {
                entity.HasIndex(c => c.Code)
                    .IsUnique();
            });
            modelBuilder.Entity<FiscalPeriod>(entity =>
            {
                entity.HasIndex(c => c.Code)
                    .IsUnique();
            });

            modelBuilder.Entity<MeasureUnit>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();
                entity.Property(e => e.CompanyId).HasDefaultValue(1);
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
        
                entity.Property(e => e.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            modelBuilder.Entity<WarehouseItem>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();
                entity.HasOne(bd => bd.BuyMeasureUnit)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(bd => bd.SecondaryMeasureUnit)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(bd => bd.MainMeasureUnit)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(bd => bd.FpaDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(bd => bd.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(bd => bd.MaterialCaterory)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasMany(p => p.WarehouseItemCodes)
                    .WithOne(p => p.WarehouseItem)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.WarehouseItemId);
                entity.HasMany(p => p.CompanyMappings)
                    .WithOne(p => p.WarehouseItem)
                    .HasForeignKey(p => p.WarehouseItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });


            modelBuilder.Entity<WarehouseTransaction>(entity =>
            {
                entity.HasIndex(p => p.CreatorId);
                entity.HasIndex(p => p.TransDate);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.FiscalPeriod)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Section)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.TransWarehouseDocSeries)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.TransWarehouseDocType)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.WarehouseItem)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

            });

            modelBuilder.Entity<TransactorTransaction>(entity =>
            {
                entity.HasIndex(p => p.CreatorId);
                entity.HasIndex(p => p.CreatorSectionId);
                entity.HasIndex(p => p.TransDate);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.TransTransactorDocType)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.TransTransactorDocSeries)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.FiscalPeriod)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Section)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Transactor)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasMany(p => p.SalesDocPaymentMappings)
                    .WithOne(p => p.TransactorTransaction)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasMany(p => p.BuyDocPaymentMappings)
                    .WithOne(p => p.TransactorTransaction)
                    .OnDelete(DeleteBehavior.Restrict);

            });
            modelBuilder.Entity<TransExpenseDef>(entity =>
            {
                entity.HasOne(bd => bd.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => c.Code)
                    .IsUnique();
            });

            modelBuilder.Entity<BuyDocTypeDef>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();


                entity.HasOne(p => p.TransTransactorDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.TransWarehouseDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<BuyDocSeriesDef>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();

                entity.HasOne(p => p.BuyDocTypeDef)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<BuyDocLine>(entity =>
            {
                entity.HasOne(p => p.WarehouseItem)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.BuyDocument)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BuyDocument>(entity =>
            {
                entity.HasIndex(p => p.TransDate);
                entity.HasOne(p => p.Transactor)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Section)
               .WithMany()
               .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.FiscalPeriod)
               .WithMany()
               .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

            });
            modelBuilder.Entity<TransTransactorDef>(entity =>
            {
                entity.HasOne(bd => bd.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => c.Code)
                    .IsUnique();
            });
            modelBuilder.Entity<TransTransactorDocTypeDef>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();

                entity.HasOne(bd => bd.TransTransactorDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<TransTransactorDocSeriesDef>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();

                entity.HasOne(bd => bd.TransTransactorDocTypeDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<SellDocTypeDef>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();

                entity.HasOne(p => p.TransTransactorDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.TransWarehouseDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<SellDocSeriesDef>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();

                entity.HasOne(p => p.SellDocTypeDef)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<SellDocLine>(entity =>
            {
                entity.HasOne(p => p.WarehouseItem)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.SellDocument)
                    .WithMany(c => c.SellDocLines)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SellDocument>(entity =>
            {
                entity.HasIndex(p => p.TransDate);
                entity.HasOne(p => p.SalesChannel)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Transactor)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Section)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.FiscalPeriod)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ClientProfile>(entity =>
            {

                entity.HasIndex(p => p.Code);

                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });


            modelBuilder.Entity<WrItemCode>(entity =>
            {
                entity.HasIndex(p => new
                {
                    p.CompanyId,
                    p.CodeType,
                    p.WarehouseItemId,
                    p.TransactorId,
                    p.Code
                }).IsUnique();
                entity.HasIndex(p => p.Code);

            });
            modelBuilder.Entity<CompanyWarehouseItemMapping>(entity =>
            {
                entity.HasKey(p => new
                {
                    p.CompanyId,
                    p.WarehouseItemId,
                });
            });
            modelBuilder.Entity<CrCatWarehouseItem>(entity =>
            {
                entity.HasIndex(p => new
                {
                    p.ClientProfileId,
                    p.CashRegCategoryId,
                    p.WarehouseItemId
                })
                    .IsUnique();
                entity.HasOne(p => p.ClientProfile)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.WarehouseItem)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.CashRegCategory)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ProductMedia>(entity =>
            {
                entity.HasIndex(p => new
                {
                    p.ProductId,
                    p.MediaEntryId
                })
                    .IsUnique();
                entity.HasOne(p => p.Product)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.MediaEntry)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

            });
            modelBuilder.Entity<BuyDocTransPaymentMapping>(entity =>
            {
                entity.HasIndex(p => new
                {
                    p.BuyDocumentId,
                    p.TransactorTransactionId
                })
                    .IsUnique();

                entity.HasOne(p => p.TransactorTransaction)
                    .WithMany(p => p.BuyDocPaymentMappings)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.BuyDocument)
                    .WithMany(p => p.PaymentMappings)
                    .OnDelete(DeleteBehavior.Restrict);

            });

            modelBuilder.Entity<ProductRecipeLine>(entity =>
            {
                entity.HasOne(p => p.Product)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.ProductRecipe)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ProductRecipe>(entity =>
            {
                entity.HasOne(p => p.Product)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SellDocTransPaymentMapping>(entity =>
            {
                entity.HasIndex(p => new
                {
                    p.SellDocumentId,
                    p.TransactorTransactionId
                })
                    .IsUnique();

                entity.HasOne(p => p.TransactorTransaction)
                    .WithMany(p => p.SalesDocPaymentMappings)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.SellDocument)
                    .WithMany(p => p.PaymentMappings)
                    .OnDelete(DeleteBehavior.Restrict);

            });

            modelBuilder.Entity<ExchangeRate>(entity =>
            {
                entity.HasIndex(p => p.ClosingDate);
                entity.HasOne(p => p.Currency)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Currency)
                    .WithMany(p => p.Rates)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.CurrencyId);
            });
            modelBuilder.Entity<Company>(entity =>
            {
                entity.HasOne(p => p.Currency)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Transactor>(entity =>
           {
               entity.HasIndex(c => c.Code).IsUnique();
               entity.HasIndex(c => c.TaxNumber).IsUnique();
               entity.HasOne(bd => bd.TransactorType)
                   .WithMany()
                   .OnDelete(DeleteBehavior.Restrict);

           });
            modelBuilder.Entity<TransactorCompanyMapping>(entity =>
            {
                entity.HasKey(p => new
                {
                    p.CompanyId,
                    p.TransactorId
                });
                entity.HasOne(p => p.Company)
                    .WithMany(p => p.TransactorCompanyMappings)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.CompanyId);
                entity.HasOne(p => p.Transactor)
                    .WithMany(p => p.TransactorCompanyMappings)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.TransactorId);
            });
            modelBuilder.Entity<AppSetting>(entity => { entity.HasKey(p => p.Code); });
            modelBuilder.Entity<RecurringTransDocLine>(entity =>
            {
                entity.HasOne(p => p.WarehouseItem)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.RecurringTransDoc)
                 .WithMany(p => p.DocLines)
                 .OnDelete(DeleteBehavior.Restrict)
                 .HasForeignKey(p => p.RecurringTransDocId);
            });

            modelBuilder.Entity<RecurringTransDoc>(entity =>
            {
                entity.HasIndex(p => p.NextTransDate);
                entity.HasOne(p => p.Transactor)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.PaymentMethod)
                 .WithMany()
                 .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

            });

            modelBuilder.Entity<CashFlowTransactionDef>(entity =>
            {
                entity.HasOne(bd => bd.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => c.Code)
                    .IsUnique();
            });
            modelBuilder.Entity<CashFlowDocTypeDef>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();

                entity.HasOne(bd => bd.CashFlowTransactionDefinition)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<CashFlowDocSeriesDef>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();

                entity.HasOne(bd => bd.CashFlowDocTypeDefinition)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<CashFlowAccount>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();
                entity.HasMany(p => p.CompanyMappings)
                    .WithOne(p => p.CashFlowAccount)
                    .HasForeignKey(p => p.CashFlowAccountId)
                    .OnDelete(DeleteBehavior.Restrict);

            });
            modelBuilder.Entity<CashFlowAccountTransaction>(entity =>
            {
                entity.HasIndex(p => p.CreatorId);
                entity.HasIndex(p => p.CreatorSectionId);
                entity.HasIndex(p => p.TransDate);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.DocumentType)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.DocumentSeries)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.FiscalPeriod)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Section)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.CashFlowAccount)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<CashFlowAccountCompanyMapping>(entity =>
            {
                entity.HasKey(p => new
                {
                    p.CompanyId,
                    p.CashFlowAccountId
                });
                entity.HasOne(p => p.Company)
                    .WithMany(p => p.CashFlowAccountCompanyMappings)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.CompanyId);
                entity.HasOne(p => p.CashFlowAccount)
                    .WithMany(p => p.CompanyMappings)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.CashFlowAccountId);
            });
            modelBuilder.Entity<MaterialCategory>(entity =>
            {
                entity.HasIndex(p => p.Code);
                
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
        
                entity.Property(e => e.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<ProfitCentre>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasOne(p => p.Company)
                    .WithMany()
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<SyncItemFamily>(entity =>
            {
                entity.HasIndex(p => new
                {
                    p.ErpId,
                    p.BusId
                }).IsUnique();
                entity.HasIndex(p => p.ErpId);
                entity.HasIndex(p => p.BusId);
                entity.HasIndex(p => p.CompanyCode);
            });
            modelBuilder.Entity<SynchronizationLog>(entity =>
            {
                entity.HasIndex(p=>p.SyncSessionId);
                entity.Property(p => p.SyncedAt)
                      .HasDefaultValueSql("GETDATE()");
                
                entity.HasIndex(p => p.SyncedAt);
                entity.HasIndex(p => p.CompanyCode);
                entity.HasIndex(p => new
                {
                    p.EntityName,
                    p.EntityId,
                });
                
            });
            modelBuilder.Entity<SyncUnitOfMeasurement>(entity =>
            {
               
                entity.HasIndex(p => p.ErpId);
                entity.HasIndex(p => p.BusId);
                entity.HasIndex(p => p.CompanyCode);
            });
            modelBuilder.Entity<SyncBuyDocument>(entity =>
            {

                entity.HasIndex(p => p.ErpId);
                entity.HasIndex(p => p.BusId);
                entity.HasIndex(p => p.CompanyCode);
                entity.HasIndex(p => p.TransDate);
                entity.HasIndex(p => p.SupplierId);
                entity.HasIndex(p => p.RefNumber);

            });
            modelBuilder.Entity<UploadedBuyDocument>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.LocalBuyDocumentId).IsUnique();
                entity.HasIndex(p => p.ErpBuyDocId);
                entity.HasIndex(p => p.CompanyCode);
                entity.Property(p => p.UploadedAt).HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<UploadedSellDocument>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.LocalSellDocumentId).IsUnique();
                entity.HasIndex(p => p.ErpSellDocId);
                entity.HasIndex(p => p.CompanyCode);
                entity.Property(p => p.UploadedAt).HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<UploadedDayCloseSubmission>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.SubmissionId).IsUnique();
                entity.HasIndex(p => p.CompanyCode);
                entity.HasIndex(p => p.ZNumber);
                entity.Property(p => p.UploadedAt).HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SyncSaleDocument>(entity =>
            {
                
                entity.HasIndex(p => p.ErpId);
                entity.HasIndex(p => p.BusId);
                entity.HasIndex(p => p.CompanyCode);
                entity.HasIndex(p => p.TransDate);
                entity.HasIndex(p => p.CustomerId);
                entity.HasIndex(p => p.RefNumber);
                
            });
            modelBuilder.Entity<SyncSupplier>(entity =>
            {
               
                entity.HasIndex(p => p.ErpId);
                entity.HasIndex(p => p.BusId);
                entity.HasIndex(p => p.CompanyCode);
                entity.HasIndex(p => p.BusCode);
            });
            modelBuilder.Entity<Warehouse>(entity =>
            {
                entity.HasIndex(c => c.Code).IsUnique();
                entity.HasMany(p => p.CompanyMappings)
                    .WithOne(p => p.Warehouse)
                    .HasForeignKey(p => p.WarehouseId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<WarehouseCompanyMapping>(entity =>
            {
                entity.HasKey(p => new
                {
                    p.CompanyId,
                    p.WarehouseId
                });
                entity.HasOne(p => p.Company)
                    .WithMany(p => p.WarehouseCompanyMappings)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.CompanyId);
                entity.HasOne(p => p.Warehouse)
                    .WithMany(p => p.CompanyMappings)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasForeignKey(p => p.WarehouseId);
            });

            // ─── Shared item registry (cross-shop sync) ────────────────
            modelBuilder.Entity<SharedItem>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedItemCategory>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            // Families / brands: Code index NOT unique — deliberate, the two shops can hold
            // the same Code under different Ids and the client parks that as a conflict.
            modelBuilder.Entity<SharedItemFamily>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedItemBrand>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedVatClass>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedMeasureUnit>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedCashierDepartment>(entity =>
            {
                entity.HasIndex(p => p.Code);
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedItemCode>(entity =>
            {
                entity.HasIndex(p => p.ItemId);
                entity.HasIndex(p => p.Code);
            });
            modelBuilder.Entity<SharedItemPrice>(entity =>
            {
                entity.HasIndex(p => p.ItemId);
                entity.HasIndex(p => p.PriceLevelId);
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
                entity.Property(p => p.NetPrice).HasColumnType("decimal(18,4)");
                entity.Property(p => p.BrutPrice).HasColumnType("decimal(18,4)");
                entity.Property(p => p.Markup).HasColumnType("decimal(18,4)");
            });
            modelBuilder.Entity<SharedItemErpMapping>(entity =>
            {
                entity.HasIndex(p => p.LocalItemId).IsUnique();
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            // The pull asks for rows the hub received since a server time (IHubReceivedStamp).
            // No default value on purpose: Push always sets it, and existing rows get
            // ReceivedAt = ModifiedAt from the backfill script, so nothing looks new.
            modelBuilder.Entity<SharedItem>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedItemCategory>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedItemFamily>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedItemBrand>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedVatClass>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedMeasureUnit>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedCashierDepartment>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedItemPrice>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedItemErpMapping>().HasIndex(p => p.ReceivedAt);
            // Item codes: same idea, own columns (no ModifiedAt). Backfill: SharedItemCodeReceivedAt_Backfill.sql.
            modelBuilder.Entity<SharedItemCode>().HasIndex(p => p.ReceivedAt);
            modelBuilder.Entity<SharedItemErpMappingDeletion>(entity =>
            {
                entity.HasIndex(p => p.LocalItemId);
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedItemCodeDeletion>(entity =>
            {
                entity.HasIndex(p => p.DeletedItemCodeId);
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
            modelBuilder.Entity<SharedItemPriceLevelMappingDeletion>(entity =>
            {
                entity.HasIndex(p => p.DeletedMappingId);
                entity.HasIndex(p => p.ModifiedAt);
                entity.HasIndex(p => p.ModifiedByShopId);
                entity.Property(p => p.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            modelBuilder.Entity<KnownShop>(entity =>
            {
                entity.HasIndex(s => s.LastSeenAt);
                entity.HasIndex(s => s.IsActive);
            });

            modelBuilder.Entity<SharedTombstoneAck>(entity =>
            {
                entity.HasIndex(a => new { a.TombstoneId, a.TombstoneType, a.ShopId }).IsUnique();
                entity.HasIndex(a => new { a.TombstoneType, a.TombstoneId });
                entity.HasIndex(a => a.ShopId);
            });

            modelBuilder.Entity<SharedItemDeleteReadiness>(entity =>
            {
                entity.HasKey(r => new { r.ItemId, r.ShopId });
                entity.HasIndex(r => r.ItemId);
            });

            modelBuilder.Entity<SharedItemDeletion>(entity =>
            {
                entity.HasIndex(d => d.DeletedItemId);
                entity.HasIndex(d => d.ModifiedAt);
                entity.HasIndex(d => d.ModifiedByShopId);
                entity.Property(d => d.ModifiedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            modelBuilder.Entity<SharedItemCost>(entity =>
            {
                entity.HasKey(c => new { c.ShopId, c.ItemId });
                entity.HasIndex(c => c.ItemId);
                entity.HasIndex(c => c.UpdatedAt);
                entity.Property(c => c.AverageCost).HasColumnType("decimal(18,4)");
                entity.Property(c => c.LastPurchasePrice).HasColumnType("decimal(18,4)");
            });

            modelBuilder.Entity<SharedInventory>(entity =>
            {
                entity.HasKey(i => new { i.ShopId, i.ItemId });
                entity.HasIndex(i => i.ItemId);
                entity.HasIndex(i => i.UpdatedAt);
                entity.Property(i => i.StockQuantity).HasColumnType("decimal(18,4)");
                entity.Property(i => i.AverageCost).HasColumnType("decimal(18,4)");
            });

            modelBuilder.Entity<SharedStockTransfer>(entity =>
            {
                entity.HasKey(t => t.TransferId);
                // Dest pull filters on (DestShopId, Status); source watchdog reads SourceShopId.
                entity.HasIndex(t => new { t.DestShopId, t.Status });
                entity.HasIndex(t => t.SourceShopId);
                entity.HasMany(t => t.Lines)
                    .WithOne(l => l.Transfer!)
                    .HasForeignKey(l => l.TransferId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SharedStockTransferLine>(entity =>
            {
                entity.HasKey(l => l.Id);
                entity.HasIndex(l => l.TransferId);
                entity.Property(l => l.Quantity).HasColumnType("decimal(18,4)");
                entity.Property(l => l.CarriedUnitCost).HasColumnType("decimal(18,4)");
            });

            modelBuilder.Entity<SharedStockRequest>(entity =>
            {
                entity.HasKey(r => r.RequestId);
                // Fulfiller pull filters on Status; admin page + close signal on the rest.
                entity.HasIndex(r => r.Status);
                entity.HasIndex(r => new { r.RequestingShopId, r.UpdatedAt });
                entity.HasIndex(r => r.UpdatedAt);
                entity.HasMany(r => r.Lines)
                    .WithOne(l => l.Request!)
                    .HasForeignKey(l => l.RequestId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasMany(r => r.Fulfillments)
                    .WithOne(f => f.Request!)
                    .HasForeignKey(f => f.RequestId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SharedStockRequestLine>(entity =>
            {
                entity.HasKey(l => l.Id);
                entity.HasIndex(l => l.RequestId);
                entity.Property(l => l.RequestedQuantity).HasColumnType("decimal(18,4)");
                entity.Property(l => l.FulfilledQuantity).HasColumnType("decimal(18,4)");
                entity.Property(l => l.CancelledQuantity).HasColumnType("decimal(18,4)");
            });

            modelBuilder.Entity<SharedStockRequestFulfillment>(entity =>
            {
                entity.HasKey(f => f.ClaimId);
                // Stuck-claim flag scans (Status, CreatedAt).
                entity.HasIndex(f => new { f.Status, f.CreatedAt });
                entity.HasMany(f => f.Lines)
                    .WithOne(l => l.Fulfillment!)
                    .HasForeignKey(l => l.ClaimId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SharedStockRequestFulfillmentLine>(entity =>
            {
                entity.HasKey(l => l.Id);
                entity.HasIndex(l => l.ClaimId);
                entity.Property(l => l.Quantity).HasColumnType("decimal(18,4)");
            });

            modelBuilder.Entity<MyDataShopClaim>(entity =>
            {
                entity.HasKey(c => new { c.CompanyCode, c.Mark });
                // A publish replaces, and a read returns, one company's rows of a period.
                entity.HasIndex(c => new { c.CompanyCode, c.IssueDate });
            });

            modelBuilder.Entity<MyDataShopPublish>(entity =>
            {
                // A period is published again in place, so the table holds its latest publish.
                entity.HasIndex(p => new { p.CompanyCode, p.PeriodFrom, p.PeriodTo }).IsUnique();
            });

            modelBuilder.Entity<SharedSupplierItemCode>(entity =>
            {
                entity.HasIndex(c => new { c.SupplierVat, c.MatchKind, c.MatchKey }).IsUnique();
                // The pull asks for what was accepted since a server time.
                entity.HasIndex(c => c.ReceivedAt);
                entity.Property(c => c.Version).IsConcurrencyToken();
            });

            modelBuilder.Entity<SharedSupplierPriceShop>(entity =>
            {
                // The pull asks for the snapshots stored since a server time.
                entity.HasIndex(s => s.ReceivedAt);
            });

            modelBuilder.Entity<SharedSupplierPriceLine>(entity =>
            {
                // A push replaces a shop's lines; a pull reads them per shop.
                entity.HasIndex(l => l.ShopId);
            });
        }
        
    }
}
