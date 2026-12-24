using BatchBuy.Enums;
using BatchBuy.Models;
using Microsoft.AspNetCore.Identity;

namespace BatchBuy.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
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

        // 2. Demo data seeding is disabled by Product Owner decision.
        // Only provision the single local Development Admin account when configured via User Secrets / env vars.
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
}
