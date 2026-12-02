using Microsoft.Extensions.Logging.Abstractions;
using RobotCodingPlatform.Web.Features.Admin.UpdateRole;
using RobotCodingPlatform.Web.Features.Profile.Get;
using RobotCodingPlatform.Web.Features.Profile.SoftDelete;
using RobotCodingPlatform.Web.Features.Profile.Update;
using RobotCodingPlatform.Web.Features.Users;

namespace RobotCodingPlatform.Web.Tests;

public class ProfileServicesTests
{
    [Test]
    public async Task ProfileService_ReturnsActiveUser()
    {
        var user = User();
        var repository = new FakeUserRepository();
        repository.Users.Add(user);
        var service = new ProfileService(repository);

        var result = await service.GetUserByIdAsync(user.Id);

        await Assert.That(result).IsSameReferenceAs(user);
    }

    [Test]
    public async Task ProfileService_ReturnsNullForDeletedUser()
    {
        var user = User();
        user.DeletedAt = DateTime.UtcNow;
        var repository = new FakeUserRepository();
        repository.Users.Add(user);
        var service = new ProfileService(repository);

        var result = await service.GetUserByIdAsync(user.Id);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task ProfileService_ReturnsNullForUnknownUser()
    {
        var service = new ProfileService(new FakeUserRepository());

        var result = await service.GetUserByIdAsync(Guid.NewGuid());

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task UpdateProfileService_InvalidName_ReturnsValidationErrors()
    {
        var repository = new FakeUserRepository();
        var user = User();
        repository.Users.Add(user);
        var service = new UpdateProfileService(repository, new UpdateNameRequestValidator());

        var result = await service.UpdateNameAsync(user.Id, new UpdateNameRequest { Name = " " });

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Errors.Length > 0).IsTrue();
        await Assert.That(user.Name).IsEqualTo("Иван");
    }

    [Test]
    public async Task UpdateProfileService_ValidName_UpdatesUser()
    {
        var repository = new FakeUserRepository();
        var user = User();
        repository.Users.Add(user);
        var service = new UpdateProfileService(repository, new UpdateNameRequestValidator());

        var result = await service.UpdateNameAsync(user.Id, new UpdateNameRequest { Name = "Пётр" });

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(user.Name).IsEqualTo("Пётр");
        await Assert.That(user.UpdatedAt).IsNotNull();
    }

    [Test]
    public async Task UpdateProfileService_UnknownUser_ReturnsError()
    {
        var service = new UpdateProfileService(
            new FakeUserRepository(),
            new UpdateNameRequestValidator());

        var result = await service.UpdateNameAsync(Guid.NewGuid(), new UpdateNameRequest { Name = "Пётр" });

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Errors.Any(error => error.Contains("not found"))).IsTrue();
    }

    [Test]
    public async Task SoftDeleteService_ExistingUser_ReturnsSuccess()
    {
        var repository = new FakeUserRepository();
        var user = User();
        repository.Users.Add(user);
        var service = new SoftDeleteService(repository, NullLogger<SoftDeleteService>.Instance);

        var result = await service.DeleteAsync(user.Id);

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.Message).IsEqualTo("User deleted successfully");
        await Assert.That(user.DeletedAt).IsNotNull();
    }

    [Test]
    public async Task SoftDeleteService_UnknownUser_ReturnsFailure()
    {
        var service = new SoftDeleteService(
            new FakeUserRepository(),
            NullLogger<SoftDeleteService>.Instance);

        var result = await service.DeleteAsync(Guid.NewGuid());

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Message).IsEqualTo("User already deleted");
    }

    private static User User() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Иван",
        Email = "ivan@example.com",
        PasswordHash = "hash",
        Role = Roles.User
    };
}

public class ChangeRoleServiceTests
{
    [Test]
    public async Task ChangeRoleAsync_InvalidRole_ReturnsFalseWithoutChangingUser()
    {
        var user = User();
        var repository = new FakeAdminUserRepository(user);
        var service = new ChangeRoleService(repository);

        var result = await service.ChangeRoleAsync(user.Id, "SuperAdmin");

        await Assert.That(result).IsFalse();
        await Assert.That(user.Role).IsEqualTo(Roles.User);
    }

    [Test]
    public async Task ChangeRoleAsync_UnknownUser_ReturnsFalse()
    {
        var service = new ChangeRoleService(new FakeAdminUserRepository());

        var result = await service.ChangeRoleAsync(Guid.NewGuid(), Roles.Admin);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task ChangeRoleAsync_AdminRole_ChangesUserRole()
    {
        var user = User();
        var repository = new FakeAdminUserRepository(user);
        var service = new ChangeRoleService(repository);

        var result = await service.ChangeRoleAsync(user.Id, Roles.Admin);

        await Assert.That(result).IsTrue();
        await Assert.That(user.Role).IsEqualTo(Roles.Admin);
        await Assert.That(user.UpdatedAt).IsNotNull();
    }

    [Test]
    public async Task ChangeRoleAsync_UserRole_ChangesUserRole()
    {
        var user = User();
        user.Role = Roles.Admin;
        var repository = new FakeAdminUserRepository(user);
        var service = new ChangeRoleService(repository);

        var result = await service.ChangeRoleAsync(user.Id, Roles.User);

        await Assert.That(result).IsTrue();
        await Assert.That(user.Role).IsEqualTo(Roles.User);
    }

    private static User User() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Иван",
        Email = "ivan@example.com",
        PasswordHash = "hash",
        Role = Roles.User
    };
}
