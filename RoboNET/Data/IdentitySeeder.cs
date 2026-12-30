using Microsoft.AspNetCore.Identity;

namespace RoboNET.Data
{
    public static class IdentitySeeder
    {
        public const string AdminRole = "Admin";
        public const string AdminRolePolicy = "AdminOnly";

        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

            if (!await roleManager.RoleExistsAsync(AdminRole))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(AdminRole));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException("Could not create the Admin role: " + Describe(roleResult));
                }
            }

            var userName = configuration["Admin:UserName"] ?? "admin";
            var email = configuration["Admin:Email"] ?? "admin@robonet.local";
            var password = configuration["Admin:Password"] ?? "Admin123";

            var user = await userManager.FindByNameAsync(userName);
            if (user == null)
            {
                user = new IdentityUser
                {
                    UserName = userName,
                    Email = email,
                    EmailConfirmed = true,
                    LockoutEnabled = true
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException("Could not create the default admin user: " + Describe(createResult));
                }
            }
            else
            {
                var needsUpdate = false;

                if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
                {
                    user.Email = email;
                    user.EmailConfirmed = true;
                    needsUpdate = true;
                }

                if (!user.LockoutEnabled)
                {
                    user.LockoutEnabled = true;
                    needsUpdate = true;
                }

                if (needsUpdate)
                {
                    var updateResult = await userManager.UpdateAsync(user);
                    if (!updateResult.Succeeded)
                    {
                        throw new InvalidOperationException("Could not update the default admin user: " + Describe(updateResult));
                    }
                }

                // Keep the seeded admin password in sync with appsettings.json.
                if (!await userManager.CheckPasswordAsync(user, password))
                {
                    var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
                    var resetResult = await userManager.ResetPasswordAsync(user, resetToken, password);
                    if (!resetResult.Succeeded)
                    {
                        throw new InvalidOperationException("Could not update the default admin password: " + Describe(resetResult));
                    }
                }
            }

            if (!await userManager.IsInRoleAsync(user, AdminRole))
            {
                var roleResult = await userManager.AddToRoleAsync(user, AdminRole);
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException("Could not add the default admin to the Admin role: " + Describe(roleResult));
                }
            }
        }

        private static string Describe(IdentityResult result)
        {
            return string.Join("; ", result.Errors.Select(error => error.Description));
        }
    }
}
