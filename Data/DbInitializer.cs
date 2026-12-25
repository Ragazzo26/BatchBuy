using BatchBuy.Enums;
using BatchBuy.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var config = serviceProvider.GetRequiredService<IConfiguration>();
        var env = serviceProvider.GetRequiredService<IWebHostEnvironment>();

        // 1. Always ensure canonical Identity roles exist (idempotent)
        string[] roles = { "Admin", "Buyer", "Seller" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Always ensure default master data exists (categories, subcategories, measurement units).
        // No fake user accounts or fake business transactions are created here.
        await SeedMasterDataAsync(db);

        // 3. Only provision the single local Development Admin account when configured via User Secrets / env vars.
        if (!env.IsDevelopment())
            return;

        var adminEmail = config["DevAdmin:Email"];
        var adminPassword = config["DevAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            return;

        var existing = await userManager.FindByEmailAsync(adminEmail.Trim());
        if (existing is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail.Trim(),
                Email = adminEmail.Trim(),
                FullName = "BatchBuy Admin",
                FirstName = "BatchBuy",
                LastName = "Admin",
                EmailConfirmed = true,
                IsActive = true,
                OnboardingStatus = OnboardingStatus.Completed,
                OnboardingCompletedAtUtc = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Development Admin oluşturulamadı: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            await userManager.AddToRoleAsync(admin, "Admin");
        }
        else
        {
            if (!await userManager.IsInRoleAsync(existing, "Admin"))
            {
                await userManager.AddToRoleAsync(existing, "Admin");
            }
            if (existing.OnboardingStatus != OnboardingStatus.Completed)
            {
                existing.OnboardingStatus = OnboardingStatus.Completed;
                existing.OnboardingCompletedAtUtc ??= DateTime.UtcNow;
                await userManager.UpdateAsync(existing);
            }
        }
    }

    private static async Task SeedMasterDataAsync(ApplicationDbContext db)
    {
        var categoryDefinitions = new List<(string Name, string Slug, string Icon, (string Name, string Slug)[] Children)>
        {
            ("Gıda", "gida", "bi-basket2", new[]
            {
                ("Bakliyat ve Kuru Gıda", "bakliyat-ve-kuru-gida"),
                ("Un ve Fırıncılık", "un-ve-firincilik"),
                ("Süt ve Kahvaltılık", "sut-ve-kahvaltilik")
            }),
            ("İçecek", "icecek", "bi-cup-hot", new[]
            {
                ("Kahve ve Çay", "kahve-ve-cay"),
                ("Su ve Meşrubat", "su-ve-mesrubat")
            }),
            ("Ambalaj", "ambalaj", "bi-box-seam", new[]
            {
                ("Bardak ve Servis Kapları", "bardak-ve-servis-kaplari"),
                ("Koli ve Paketleme", "koli-ve-paketleme")
            }),
            ("Temizlik", "temizlik", "bi-droplet", new[]
            {
                ("Temizlik Kimyasalları", "temizlik-kimyasallari"),
                ("Kağıt ve Hijyen", "kagit-ve-hijyen")
            }),
            ("Ofis ve Kırtasiye", "ofis-ve-kirtasiye", "bi-paperclip", new[]
            {
                ("Ofis Sarf Malzemeleri", "ofis-sarf-malzemeleri"),
                ("Kırtasiye", "kirtasiye")
            }),
            ("Elektronik", "elektronik", "bi-cpu", new[]
            {
                ("İş Yeri Cihazları", "is-yeri-cihazlari"),
                ("Sarf ve Aksesuar", "sarf-ve-aksesuar")
            }),
            ("Diğer", "diger", "bi-grid", new[]
            {
                ("Genel Ticari Ürünler", "genel-ticari-urunler")
            })
        };

        var existingCategories = await db.ProductCategories.ToListAsync();
        var bySlug = existingCategories.ToDictionary(c => c.Slug, StringComparer.OrdinalIgnoreCase);

        int parentOrder = 1;
        bool addedAny = false;
        foreach (var def in categoryDefinitions)
        {
            if (!bySlug.TryGetValue(def.Slug, out var parent))
            {
                parent = new ProductCategory
                {
                    Name = def.Name,
                    Slug = def.Slug,
                    IconClass = def.Icon,
                    IsActive = true,
                    DisplayOrder = parentOrder
                };
                db.ProductCategories.Add(parent);
                await db.SaveChangesAsync();
                bySlug[def.Slug] = parent;
                addedAny = true;
            }
            parentOrder++;

            int childOrder = 1;
            foreach (var child in def.Children)
            {
                if (!bySlug.ContainsKey(child.Slug))
                {
                    var sub = new ProductCategory
                    {
                        ParentCategoryId = parent.Id,
                        Name = child.Name,
                        Slug = child.Slug,
                        IconClass = def.Icon,
                        IsActive = true,
                        DisplayOrder = childOrder
                    };
                    db.ProductCategories.Add(sub);
                    bySlug[child.Slug] = sub;
                    addedAny = true;
                }
                childOrder++;
            }
        }
        if (addedAny)
            await db.SaveChangesAsync();

        var unitDefinitions = new (string Name, string Symbol)[]
        {
            ("Adet", "adet"),
            ("Kilogram", "kg"),
            ("Gram", "g"),
            ("Ton", "t"),
            ("Litre", "l"),
            ("Mililitre", "ml"),
            ("Koli", "koli"),
            ("Paket", "paket"),
            ("Kutu", "kutu"),
            ("Metre", "m")
        };

        var existingUnitSymbols = (await db.MeasurementUnits.Select(u => u.Symbol).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        bool addedUnits = false;
        foreach (var (name, symbol) in unitDefinitions)
        {
            if (!existingUnitSymbols.Contains(symbol))
            {
                db.MeasurementUnits.Add(new MeasurementUnit
                {
                    Name = name,
                    Symbol = symbol,
                    IsActive = true
                });
                addedUnits = true;
            }
        }
        if (addedUnits)
            await db.SaveChangesAsync();
    }
}
