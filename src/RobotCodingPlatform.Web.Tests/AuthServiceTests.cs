using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using RobotCodingPlatform.Web.Features.Auth.LogIn;
using RobotCodingPlatform.Web.Features.Auth.SignIn;
using RobotCodingPlatform.Web.Features.Users;

namespace RobotCodingPlatform.Web.Tests;

public class SignInServiceTests
{
    private readonly PasswordHasher<User> _hasher = new();

    [Test]
    public async Task SignInAsync_InvalidRequest_ReturnsValidationErrors()
    {
        var users = new FakeUserRepository();
        var tokens = new FakeTokenService();
        var service = Service(users, tokens);

        var result = await service.SignInAsync(new SignInRequest
        {
            Name = "И",
            Email = "not-an-email",
            Password = "short"
        });

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Errors.Length > 0).IsTrue();
        await Assert.That(users.Users.Count).IsEqualTo(0);
        await Assert.That(tokens.GenerateCalls).IsEqualTo(0);
    }

    [Test]
    public async Task SignInAsync_WhenEmailAlreadyExists_ReturnsError()
    {
        var users = new FakeUserRepository();
        users.Users.Add(User(email: "ivan@example.com"));
        var tokens = new FakeTokenService();
        var service = Service(users, tokens);

        var result = await service.SignInAsync(ValidRequest(email: "ivan@example.com"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Errors.Any(error => error.Contains("already in use"))).IsTrue();
        await Assert.That(users.Users.Count).IsEqualTo(1);
        await Assert.That(tokens.GenerateCalls).IsEqualTo(0);
    }

    [Test]
    public async Task SignInAsync_ValidRequest_CreatesUserHashesPasswordAndReturnsTokens()
    {
        var users = new FakeUserRepository();
        var tokens = new FakeTokenService();
        var service = Service(users, tokens);

        var result = await service.SignInAsync(ValidRequest());

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(result.NewAccessToken.Token).IsEqualTo("access");
        await Assert.That(result.NewRefreshToken.Token).IsEqualTo("refresh");
        await Assert.That(result.User).IsNotNull();
        await Assert.That(result.User.Name).IsEqualTo("Иван");
        await Assert.That(result.User.Email).IsEqualTo("ivan@example.com");
        await Assert.That(result.User.Role).IsEqualTo(Roles.User);

        await Assert.That(users.Users.Count).IsEqualTo(1);
        var user = users.Users[0];
        await Assert.That(user.Role).IsEqualTo(Roles.User);
        await Assert.That(user.PasswordHash == "Password1").IsFalse();
        var verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, "Password1");
        await Assert.That(verification).IsEqualTo(PasswordVerificationResult.Success);
        await Assert.That(tokens.GenerateCalls).IsEqualTo(1);
        await Assert.That(tokens.GeneratedFor).IsSameReferenceAs(user);
    }

    private SignInService Service(FakeUserRepository users, FakeTokenService tokens) => new(
        tokens,
        NullLogger<SignInService>.Instance,
        _hasher,
        new SignInRequestValidator(),
        users);

    private static SignInRequest ValidRequest(string email = "ivan@example.com") => new()
    {
        Name = "Иван",
        Email = email,
        Password = "Password1"
    };

    private static User User(string email) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Иван",
        Email = email,
        PasswordHash = "hash",
        Role = Roles.User
    };
}

public class LogInServiceTests
{
    private readonly PasswordHasher<User> _hasher = new();

    [Test]
    public async Task LoginAsync_WhenUserDoesNotExist_ReturnsFailure()
    {
        var service = Service(new FakeUserRepository(), new FakeTokenService());

        var result = await service.LoginAsync(new LogInRequest
        {
            Email = "unknown@example.com",
            Password = "Password1"
        });

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error).IsEqualTo("Invalid email or password");
    }

    [Test]
    public async Task LoginAsync_WhenUserIsDeleted_ReturnsFailure()
    {
        var user = User();
        user.DeletedAt = DateTime.UtcNow;
        var users = new FakeUserRepository();
        users.Users.Add(user);
        var service = Service(users, new FakeTokenService());

        var result = await service.LoginAsync(new LogInRequest
        {
            Email = user.Email,
            Password = "Password1"
        });

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error).IsEqualTo("User with this email was deleted recently.");
    }

    [Test]
    public async Task LoginAsync_WhenPasswordIsWrong_ReturnsFailure()
    {
        var user = User();
        var users = new FakeUserRepository();
        users.Users.Add(user);
        var service = Service(users, new FakeTokenService());

        var result = await service.LoginAsync(new LogInRequest
        {
            Email = user.Email,
            Password = "WrongPassword1"
        });

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error).IsEqualTo("Invalid login or password");
    }

    [Test]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokensAndUser()
    {
        var user = User();
        var users = new FakeUserRepository();
        users.Users.Add(user);
        var tokens = new FakeTokenService();
        var service = Service(users, tokens);

        var result = await service.LoginAsync(new LogInRequest
        {
            Email = user.Email,
            Password = "Password1"
        });

        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.NewAccessToken.Token).IsEqualTo("access");
        await Assert.That(result.NewRefreshToken.Token).IsEqualTo("refresh");
        await Assert.That(result.User).IsNotNull();
        await Assert.That(result.User.Id).IsEqualTo(user.Id);
        await Assert.That(result.User.Name).IsEqualTo(user.Name);
        await Assert.That(tokens.GenerateCalls).IsEqualTo(1);
    }

    private LogInService Service(FakeUserRepository users, FakeTokenService tokens) => new(
        tokens,
        users,
        _hasher,
        NullLogger<LogInService>.Instance);

    private User User()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "Иван",
            Email = "ivan@example.com",
            Role = Roles.User
        };
        user.PasswordHash = _hasher.HashPassword(user, "Password1");
        return user;
    }
}
