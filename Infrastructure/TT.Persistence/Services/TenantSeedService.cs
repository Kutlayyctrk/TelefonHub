using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class TenantSeedService : ITenantSeedService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<TenantSeedService> _logger;

        // Each seed step has a unique name. Once recorded in TenantSeedHistory,
        // it is NEVER re-run for that tenant — even after docker-compose rebuild.
        // To add new seed data in the future, create a new step with a new name.
        private const string SeedStep_DeviceBrandsModels_V1 = "DeviceBrandsAndModels_v1";
        private const string SeedStep_AccessoryCategories_V1 = "AccessoryCategories_v1";
        private const string SeedStep_PartCategories_V1 = "PartCategories_v1";

        public TenantSeedService(AppDbContext context, ILogger<TenantSeedService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task SeedDataForTenantAsync(int tenantId)
        {
            _context.ChangeTracker.Clear();
            _logger.LogInformation("[SEED] Bayi ID: {TenantId} için seed kontrolü başladı.", tenantId);

            try
            {
                // Load all already-applied seed step names for this tenant (once)
                var appliedSeeds = (await _context.TenantSeedHistories
                    .Where(h => h.TenantId == tenantId)
                    .Select(h => h.SeedName)
                    .ToListAsync())
                    .ToHashSet();

                await RunSeedStepAsync(tenantId, SeedStep_DeviceBrandsModels_V1, appliedSeeds, SeedDeviceBrandsAndModelsAsync);
                await RunSeedStepAsync(tenantId, SeedStep_AccessoryCategories_V1, appliedSeeds, SeedAccessoryCategoriesAsync);
                await RunSeedStepAsync(tenantId, SeedStep_PartCategories_V1, appliedSeeds, SeedPartCategoriesAsync);

                _logger.LogInformation("[SEED] Bayi ID: {TenantId} seed kontrolü tamamlandı.", tenantId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SEED-ERROR] Bayi ID: {TenantId} işleminde hata!", tenantId);
                throw;
            }
            finally
            {
                _context.ChangeTracker.Clear();
            }
        }

        /// <summary>
        /// Runs a seed step only if it has NOT been applied before for this tenant.
        /// Records the step in TenantSeedHistory upon success so it never runs again.
        /// </summary>
        private async Task RunSeedStepAsync(
            int tenantId,
            string seedName,
            HashSet<string> appliedSeeds,
            Func<int, Task> seedAction)
        {
            if (appliedSeeds.Contains(seedName))
            {
                _logger.LogDebug("[SEED] Bayi {TenantId}: '{SeedName}' zaten uygulanmış, atlanıyor.", tenantId, seedName);
                return;
            }

            _logger.LogInformation("[SEED] Bayi {TenantId}: '{SeedName}' uygulanıyor...", tenantId, seedName);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await seedAction(tenantId);

                _context.TenantSeedHistories.Add(new TenantSeedHistory
                {
                    TenantId = tenantId,
                    SeedName = seedName,
                    AppliedOnUtc = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            appliedSeeds.Add(seedName);
            _logger.LogInformation("[SEED] Bayi {TenantId}: '{SeedName}' başarıyla uygulandı.", tenantId, seedName);
        }

        private async Task SeedDeviceBrandsAndModelsAsync(int tenantId)
        {
            DateTime now = DateTime.UtcNow;

            Dictionary<string, string[]> brandsWithModels = new Dictionary<string, string[]>
            {
                ["Apple"] = new[]
                {
                    "iPhone 17 Pro Max", "iPhone 17 Pro", "iPhone 17",
                    "iPhone 16 Pro Max", "iPhone 16 Pro", "iPhone 16",
                    "iPhone 15 Pro Max", "iPhone 15 Pro", "iPhone 15",
                    "iPhone 14 Pro Max", "iPhone 14 Pro", "iPhone 14",
                    "iPhone 13", "iPhone 12", "iPhone 11",
                    "iPad Pro M4", "iPad Air M2", "iPad 10. Nesil",
                    "MacBook Pro M3", "MacBook Air M3", "Watch Series 10", "Watch Ultra 2"
                },
                ["Samsung"] = new[]
                {
                    "Galaxy S24 Ultra", "Galaxy S24+", "Galaxy S24",
                    "Galaxy S23 Ultra", "Galaxy S23",
                    "Galaxy A55", "Galaxy A54", "Galaxy A35",
                    "Galaxy Z Flip 6", "Galaxy Z Fold 6",
                    "Galaxy Tab S9 Ultra", "Galaxy Tab A9+", "Galaxy Watch 7"
                },
                ["Xiaomi"] = new[]
                {
                    "Xiaomi 14 Ultra", "Xiaomi 14", "Xiaomi 13T Pro",
                    "Redmi Note 13 Pro", "Redmi Note 13",
                    "Poco X6 Pro", "Poco F6",
                    "Xiaomi Pad 6", "Redmi Pad Pro"
                },
                ["Oppo"] = new[]
                {
                    "Reno 12 Pro", "Reno 11", "Reno 10", "A78", "A60"
                },
                ["Huawei"] = new[]
                {
                    "PURA 70 Ultra", "Mate 60 Pro", "P60 Pro", "Nova 12",
                    "MatePad Pro", "Watch GT 4"
                },
                ["Asus"] = new[]
                {
                    "ROG Phone 8", "Zenfone 11 Ultra", "ROG Zephyrus G14", "Zenbook 14"
                },
                ["HP"] = new[]
                {
                    "Victus 16", "Pavilion 15", "Spectre x360", "Envy x360"
                },
                ["Lenovo"] = new[]
                {
                    "Legion 5 Pro", "IdeaPad Gaming 3", "ThinkPad X1 Carbon", "Yoga Slim 7"
                },
                ["Dell"] = new[]
                {
                    "XPS 13", "XPS 15", "G15 Gaming", "Inspiron 15"
                },
                ["General Mobile"] = new[]
                {
                    "GM 24 Pro", "GM 23", "Phoenix 5G"
                },
                ["Casper"] = new[]
                {
                    "VIA F30 Plus", "VIA X30", "Excalibur G870", "Nirvana C500"
                },
                ["Realme"] = new[]
                {
                    "GT 6", "12 Pro+", "C67", "GT Master Edition"
                }
            };

            foreach (var brandEntry in brandsWithModels)
            {
                var brand = new DeviceBrand
                {
                    TenantId = tenantId,
                    Name = brandEntry.Key,
                    CreatedDate = now,
                    Status = DataStatus.Inserted
                };
                _context.DeviceBrands.Add(brand);
                await _context.SaveChangesAsync(); // Generate ID for FK

                foreach (var modelName in brandEntry.Value)
                {
                    _context.DeviceModels.Add(new DeviceModel
                    {
                        TenantId = tenantId,
                        BrandId = brand.Id,
                        Name = modelName,
                        CreatedDate = now,
                        Status = DataStatus.Inserted
                    });
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task SeedAccessoryCategoriesAsync(int tenantId)
        {
            DateTime now = DateTime.UtcNow;

            string[] categories = new[]
            {
                "Kılıf - Silikon", "Kılıf - Şeffaf", "Kılıf - Deri", "Kılıf - MagSafe", "Kılıf - Tank/Armor",
                "Ekran Koruyucu - Nano/Cam", "Ekran Koruyucu - Hayalet/Gizlilik",
                "Şarj Adaptörü", "Kablo - Type-C", "Kablo - Lightning", "Kablo - Micro USB",
                "Powerbank", "Kulaklık - Bluetooth", "Kulaklık - Kablolu",
                "Telefon Tutucu", "Hafıza Kartı / USB Bellek", "Akıllı Saat Kordonu"
            };

            foreach (string name in categories)
            {
                _context.AccessoryCategories.Add(new AccessoryCategory
                {
                    TenantId = tenantId,
                    Name = name,
                    CreatedDate = now,
                    Status = DataStatus.Inserted
                });
            }
            await _context.SaveChangesAsync();
        }

        private async Task SeedPartCategoriesAsync(int tenantId)
        {
            DateTime now = DateTime.UtcNow;

            string[] categories = new[]
            {
                "LCD Ekran / Panel", "Dokunmatik (Digitizer)", "Batarya / Pil",
                "Şarj Soketi / Bord", "Arka Kamera", "Ön Kamera", "Kamera Camı",
                "Arka Kapak / Cam", "Ana Flex (Main Flex)", "Ekran Flex", "Şarj Flex",
                "Güç/Ses Butonu Flex", "Hoparlör (Buzzer)", "Ahize / İç Kulaklık",
                "Titreşim Motoru", "Mikrofon", "Parmak İzi Sensörü", "Face ID Modülü",
                "Laptop Klavye", "Laptop Fan", "Laptop Menteşe Seti",
                "Laptop SSD / HDD", "Laptop RAM", "Termal Macun / Ped", "Vida Seti"
            };

            foreach (string name in categories)
            {
                _context.PartCategories.Add(new PartCategory
                {
                    TenantId = tenantId,
                    Name = name,
                    CreatedDate = now,
                    Status = DataStatus.Inserted
                });
            }
            await _context.SaveChangesAsync();
        }
    }
}
