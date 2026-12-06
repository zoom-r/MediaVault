using MediaVault.Common;
using MediaVault.Data.Models;
using MediaVault.Data.Seeding.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace MediaVault.Data.Seeding;

internal class UsersSeeder : ISeeder
{
    public async Task SeedAsync(ApplicationDbContext dbContext, IServiceProvider serviceProvider)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await SeedUserAsync(
            userManager,
            email: SeedConstants.AdminEmail,
            password: SeedConstants.AdminPassword,
            firstName: SeedConstants.AdminFirstName,
            lastName: SeedConstants.AdminLastName,
            roleName: GeneralApplicationConstants.AdministratorRoleName);

        await SeedUserAsync(
            userManager,
            email: SeedConstants.MemberEmail,
            password: SeedConstants.MemberPassword,
            firstName: SeedConstants.MemberFirstName,
            lastName: SeedConstants.MemberLastName,
            roleName: GeneralApplicationConstants.UserRoleName);
    }

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string firstName,
        string lastName,
        string roleName)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(Environment.NewLine, createResult.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(user, roleName);
    }
}