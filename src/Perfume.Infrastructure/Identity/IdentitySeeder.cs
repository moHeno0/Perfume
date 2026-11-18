using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Perfume.Infrastructure.Identity;

/// <summary>
/// Creates the Admin role and promotes (or creates) the admin user named in configuration.
/// Credentials come from User Secrets / environment variables, never from source code.
/// </summary>
public static class IdentitySeeder
{
    public const string AdminRole = "Admin";

    public static async Task SeedAdminAsync(
        IServiceProvider services, IConfiguration configuration, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        if (!await roles.RoleExistsAsync(AdminRole))
            await roles.CreateAsync(new IdentityRole<Guid>(AdminRole));

        // Two-factor sign-in was removed from this site. Clear any flag left in the database so nobody
        // is asked for a code they can no longer enter. (Harmless to keep; delete once it has run.)
        foreach (var legacy in users.Users.Where(u => u.TwoFactorEnabled).ToList())
        {
            await users.SetTwoFactorEnabledAsync(legacy, false);
            logger.LogWarning("Cleared a leftover two-factor flag for user {UserId}", legacy.Id);
        }

        var email = configuration["Admin:Email"];
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("Admin:Email is not configured. No admin user was assigned.");
            return;
        }

        var user = await users.FindByEmailAsync(email);

        if (user is null)
        {
            // A password is only needed when the account does not exist yet.
            var password = configuration["Admin:Password"];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Admin user does not exist and Admin:Password is not configured.");
                return;
            }

            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Administrator"
            };

            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                logger.LogError("Could not create the admin user: {Errors}",
                    string.Join(", ", created.Errors.Select(e => e.Code)));
                return;
            }
        }

        // The address comes from server configuration, so it is trusted without an e-mail round trip.
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await users.UpdateAsync(user);
        }

        if (!await users.IsInRoleAsync(user, AdminRole))
            await users.AddToRoleAsync(user, AdminRole);
    }
}
