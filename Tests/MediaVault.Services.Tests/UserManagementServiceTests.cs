using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data;
using MediaVault.Data.Models;
using MediaVault.Services.Data;
using MediaVault.Services.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Moq;
using NUnit.Framework;

namespace MediaVault.Services.Tests;

[TestFixture]
public class UserManagementServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private Mock<UserManager<ApplicationUser>> userManagerMock = null!;
    private UserManagementService userManagementService = null!;

    [SetUp]
    public void SetUp()
    {
        this.dbContext = TestDbFactory.CreateContext();
        this.userManagerMock = TestDbFactory.CreateUserManagerMock(this.dbContext);
        this.userManagementService = new UserManagementService(
            this.userManagerMock.Object,
            TestDbFactory.CreateRepository<Loan>(this.dbContext));
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GetAllUsersAsync_ReturnsUsersWithRolesActiveLoansAndCurrentUserFlag()
    {
        var admin = TestDbFactory.CreateUser("admin-1", "admin@mediavault.local", "Vault", "Admin");
        var member = TestDbFactory.CreateUser("member-1", "member@mediavault.local", "Alex", "Reader");

        var media = TestDbFactory.CreatePrintMedia();
        var copy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Loaned);

        await this.dbContext.Users.AddRangeAsync(admin, member);
        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(copy);
        await this.dbContext.Loans.AddRangeAsync(
            new Loan { PhysicalCopyId = copy.Id, UserId = member.Id, Status = LoanStatus.Active, LoanDate = DateTime.UtcNow, DueDate = DateTime.UtcNow.AddDays(14) },
            new Loan { PhysicalCopyId = copy.Id, UserId = admin.Id, Status = LoanStatus.Returned, LoanDate = DateTime.UtcNow, DueDate = DateTime.UtcNow.AddDays(14), ReturnDate = DateTime.UtcNow });
        await this.dbContext.SaveChangesAsync();

        this.userManagerMock
            .Setup(um => um.GetRolesAsync(admin))
            .ReturnsAsync([GeneralApplicationConstants.UserRoleName, GeneralApplicationConstants.AdministratorRoleName]);
        this.userManagerMock
            .Setup(um => um.GetRolesAsync(member))
            .ReturnsAsync([GeneralApplicationConstants.UserRoleName]);

        var users = (await this.userManagementService.GetAllUsersAsync(admin.Id)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(users, Has.Count.EqualTo(2));
            Assert.That(users[0].Email, Is.EqualTo("admin@mediavault.local"));
            Assert.That(users[0].FullName, Is.EqualTo("Vault Admin"));
            Assert.That(users[0].IsAdministrator, Is.True);
            Assert.That(users[0].IsCurrentUser, Is.True);
            Assert.That(users[0].ActiveLoansCount, Is.EqualTo(0));
            Assert.That(users[0].Roles, Is.EqualTo(new[] { "Administrator", "User" }));

            Assert.That(users[1].Email, Is.EqualTo("member@mediavault.local"));
            Assert.That(users[1].IsAdministrator, Is.False);
            Assert.That(users[1].IsCurrentUser, Is.False);
            Assert.That(users[1].ActiveLoansCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task PromoteToAdminAsync_PromotesStandardUserAndHandlesGuards()
    {
        var member = TestDbFactory.CreateUser("member-1", "member@mediavault.local");
        var existingAdmin = TestDbFactory.CreateUser("admin-1", "admin@mediavault.local");
        var failingUser = TestDbFactory.CreateUser("fail-1", "fail@mediavault.local");

        this.userManagerMock.Setup(um => um.FindByIdAsync("member-1")).ReturnsAsync(member);
        this.userManagerMock.Setup(um => um.FindByIdAsync("admin-1")).ReturnsAsync(existingAdmin);
        this.userManagerMock.Setup(um => um.FindByIdAsync("fail-1")).ReturnsAsync(failingUser);
        this.userManagerMock.Setup(um => um.FindByIdAsync("missing")).ReturnsAsync((ApplicationUser?)null);

        this.userManagerMock.Setup(um => um.IsInRoleAsync(member, GeneralApplicationConstants.AdministratorRoleName)).ReturnsAsync(false);
        this.userManagerMock.Setup(um => um.IsInRoleAsync(existingAdmin, GeneralApplicationConstants.AdministratorRoleName)).ReturnsAsync(true);
        this.userManagerMock.Setup(um => um.IsInRoleAsync(failingUser, GeneralApplicationConstants.AdministratorRoleName)).ReturnsAsync(false);

        this.userManagerMock.Setup(um => um.AddToRoleAsync(member, GeneralApplicationConstants.AdministratorRoleName))
            .ReturnsAsync(IdentityResult.Success);
        this.userManagerMock.Setup(um => um.AddToRoleAsync(failingUser, GeneralApplicationConstants.AdministratorRoleName))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Role update failed." }));

        var blankResult = await this.userManagementService.PromoteToAdminAsync("");
        var missingResult = await this.userManagementService.PromoteToAdminAsync("missing");
        var alreadyAdminResult = await this.userManagementService.PromoteToAdminAsync("admin-1");
        var failedResult = await this.userManagementService.PromoteToAdminAsync("fail-1");
        var successResult = await this.userManagementService.PromoteToAdminAsync("member-1");

        Assert.Multiple(() =>
        {
            Assert.That(blankResult.Succeeded, Is.False);
            Assert.That(missingResult.Succeeded, Is.False);
            Assert.That(alreadyAdminResult.Succeeded, Is.False);
            Assert.That(failedResult.Succeeded, Is.False);
            Assert.That(failedResult.Message, Does.Contain("Role update failed."));
            Assert.That(successResult.Succeeded, Is.True);
        });
    }

    [Test]
    public async Task DemoteFromAdminAsync_DemotesSecondaryAdminAndEnsuresUserRole()
    {
        var currentAdmin = TestDbFactory.CreateUser("admin-1", "admin1@mediavault.local");
        var targetAdmin = TestDbFactory.CreateUser("admin-2", "admin2@mediavault.local");

        this.userManagerMock.Setup(um => um.FindByIdAsync("admin-2")).ReturnsAsync(targetAdmin);
        this.userManagerMock.Setup(um => um.IsInRoleAsync(targetAdmin, GeneralApplicationConstants.AdministratorRoleName)).ReturnsAsync(true);
        this.userManagerMock.Setup(um => um.IsInRoleAsync(targetAdmin, GeneralApplicationConstants.UserRoleName)).ReturnsAsync(false);
        this.userManagerMock.Setup(um => um.GetUsersInRoleAsync(GeneralApplicationConstants.AdministratorRoleName))
            .ReturnsAsync([currentAdmin, targetAdmin]);
        this.userManagerMock.Setup(um => um.RemoveFromRoleAsync(targetAdmin, GeneralApplicationConstants.AdministratorRoleName))
            .ReturnsAsync(IdentityResult.Success);
        this.userManagerMock.Setup(um => um.AddToRoleAsync(targetAdmin, GeneralApplicationConstants.UserRoleName))
            .ReturnsAsync(IdentityResult.Success);

        var result = await this.userManagementService.DemoteFromAdminAsync("admin-2", "admin-1");

        Assert.That(result.Succeeded, Is.True);
        this.userManagerMock.Verify(um => um.RemoveFromRoleAsync(targetAdmin, GeneralApplicationConstants.AdministratorRoleName), Times.Once);
        this.userManagerMock.Verify(um => um.AddToRoleAsync(targetAdmin, GeneralApplicationConstants.UserRoleName), Times.Once);
    }

    [Test]
    public async Task DemoteFromAdminAsync_BlocksSelfLastAdminMissingAndNonAdmin()
    {
        var soleAdmin = TestDbFactory.CreateUser("admin-1", "admin@mediavault.local");
        var member = TestDbFactory.CreateUser("member-1", "member@mediavault.local");

        this.userManagerMock.Setup(um => um.FindByIdAsync("admin-1")).ReturnsAsync(soleAdmin);
        this.userManagerMock.Setup(um => um.FindByIdAsync("member-1")).ReturnsAsync(member);
        this.userManagerMock.Setup(um => um.FindByIdAsync("missing")).ReturnsAsync((ApplicationUser?)null);

        this.userManagerMock.Setup(um => um.IsInRoleAsync(soleAdmin, GeneralApplicationConstants.AdministratorRoleName)).ReturnsAsync(true);
        this.userManagerMock.Setup(um => um.IsInRoleAsync(member, GeneralApplicationConstants.AdministratorRoleName)).ReturnsAsync(false);
        this.userManagerMock.Setup(um => um.GetUsersInRoleAsync(GeneralApplicationConstants.AdministratorRoleName))
            .ReturnsAsync([soleAdmin]);

        var blankResult = await this.userManagementService.DemoteFromAdminAsync("", "admin-0");
        var selfResult = await this.userManagementService.DemoteFromAdminAsync("admin-1", "admin-1");
        var missingResult = await this.userManagementService.DemoteFromAdminAsync("missing", "admin-0");
        var nonAdminResult = await this.userManagementService.DemoteFromAdminAsync("member-1", "admin-0");
        var lastAdminResult = await this.userManagementService.DemoteFromAdminAsync("admin-1", "admin-0");

        Assert.Multiple(() =>
        {
            Assert.That(blankResult.Succeeded, Is.False);
            Assert.That(selfResult.Succeeded, Is.False);
            Assert.That(selfResult.Message, Does.Contain("own Administrator role"));
            Assert.That(missingResult.Succeeded, Is.False);
            Assert.That(nonAdminResult.Succeeded, Is.False);
            Assert.That(lastAdminResult.Succeeded, Is.False);
            Assert.That(lastAdminResult.Message, Does.Contain("At least one Administrator"));
        });
    }
}
