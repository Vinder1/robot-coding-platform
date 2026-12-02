using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using RobotCodingPlatform.Web.Features.Auth;
using RobotCodingPlatform.Web.Features.Users;

namespace RobotCodingPlatform.Web.Tests;

public class TokenGeneratorTests
{
    [Test]
    public async Task ConfigureUserClaims_ContainsIdentityAndRoleClaims()
    {
        var user = User(role: Roles.Admin);

        var claims = TokenGenerator.ConfigureUserClaims(user);

        await Assert.That(claims.Count).IsEqualTo(4);
        await Assert.That(claims.Any(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == user.Id.ToString())).IsTrue();
        await Assert.That(claims.Any(c => c.Type == ClaimTypes.NameIdentifier && c.Value == user.Id.ToString())).IsTrue();
        await Assert.That(claims.Any(c => c.Type == ClaimTypes.Role && c.Value == Roles.Admin)).IsTrue();
        await Assert.That(claims.Any(c => c.Type == JwtRegisteredClaimNames.Jti && Guid.TryParse(c.Value, out _))).IsTrue();
    }

    [Test]
    public async Task GenerateAccessToken_ProducesTokenWithIssuerAudienceAndClaims()
    {
        var user = User(role: Roles.Admin);
        var settings = Settings();

        var token = TokenGenerator.GenerateAccessToken(user, settings);
        var parsed = new JsonWebTokenHandler().ReadJsonWebToken(token);

        await Assert.That(token.Length > 0).IsTrue();
        await Assert.That(parsed.Issuer).IsEqualTo(settings.Issuer);
        await Assert.That(parsed.Audiences.Contains(settings.Audience)).IsTrue();
        await Assert.That(parsed.Claims.Any(c => c.Value == user.Id.ToString())).IsTrue();
        await Assert.That(parsed.Claims.Any(c => c.Value == Roles.Admin)).IsTrue();
    }

    [Test]
    public async Task HashRefreshToken_IsDeterministicAndHidesOriginalValue()
    {
        var token = "refresh-token-value";

        var first = TokenGenerator.HashRefreshToken(token);
        var second = TokenGenerator.HashRefreshToken(token);

        await Assert.That(first).IsEqualTo(second);
        await Assert.That(first == token).IsFalse();
        await Assert.That(Convert.FromBase64String(first).Length).IsEqualTo(32);
    }

    [Test]
    public async Task GenerateRefreshToken_ReturnsUniqueNonEmptyValues()
    {
        var first = TokenGenerator.GenerateRefreshToken();
        var second = TokenGenerator.GenerateRefreshToken();

        await Assert.That(first.Length > 0).IsTrue();
        await Assert.That(first == second).IsFalse();
        await Assert.That(Convert.FromBase64String(first).Length).IsEqualTo(64);
    }

    private static JwtSettings Settings() => new()
    {
        SecretKey = "super-secret-key-that-is-long-enough-for-hmac-sha256-123456",
        Issuer = "robot-coding-platform",
        Audience = "robot-coding-platform-users",
        AccessTokenExpirationMinutes = 15,
        RefreshTokenExpirationDays = 7
    };

    private static User User(string role = Roles.User) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Пользователь",
        Email = "user@example.com",
        PasswordHash = "hash",
        Role = role
    };
}

public class TokenServiceTests
{
    [Test]
    public async Task GenerateTokensAsync_StoresHashedRefreshTokenAndReturnsTokens()
    {
        var user = User();
        var refreshTokens = new FakeRefreshTokenRepository();
        var service = Service(refreshTokens, user);

        var result = await service.GenerateTokensAsync(user, CancellationToken.None);

        await Assert.That(result.NewAccessToken.Token.Length > 0).IsTrue();
        await Assert.That(result.NewRefreshToken.Token.Length > 0).IsTrue();
        await Assert.That(result.NewAccessToken.ExpiresAt > DateTime.UtcNow).IsTrue();
        await Assert.That(result.NewRefreshToken.ExpiresAt > DateTime.UtcNow).IsTrue();
        await Assert.That(refreshTokens.Stored.Count).IsEqualTo(1);

        var stored = refreshTokens.Stored[0];
        await Assert.That(stored.UserId).IsEqualTo(user.Id);
        await Assert.That(stored.TokenHash).IsEqualTo(TokenGenerator.HashRefreshToken(result.NewRefreshToken.Token));
        await Assert.That(stored.TokenHash == result.NewRefreshToken.Token).IsFalse();
    }

    [Test]
    public async Task UpdateTokenAsync_WithEmptyToken_ThrowsArgumentException()
    {
        var service = Service(new FakeRefreshTokenRepository(), User());

        var action = async () => await service.UpdateTokenAsync("", CancellationToken.None);

        await Assert.That(action).Throws<ArgumentException>();
    }

    [Test]
    public async Task UpdateTokenAsync_WithUnknownToken_ThrowsUnauthorizedAccessException()
    {
        var service = Service(new FakeRefreshTokenRepository(), User());

        var action = async () => await service.UpdateTokenAsync("unknown", CancellationToken.None);

        await Assert.That(action).Throws<UnauthorizedAccessException>();
    }

    [Test]
    public async Task UpdateTokenAsync_WithValidToken_DeletesOldAndStoresNewToken()
    {
        var user = User();
        var rawToken = "valid-refresh-token";
        var refreshTokens = new FakeRefreshTokenRepository();
        refreshTokens.Tokens.Add(new RefreshToken
        {
            TokenHash = TokenGenerator.HashRefreshToken(rawToken),
            UserId = user.Id,
            User = user,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        });
        var service = Service(refreshTokens, user);

        var result = await service.UpdateTokenAsync(rawToken, CancellationToken.None);

        await Assert.That(result.NewAccessToken.Token.Length > 0).IsTrue();
        await Assert.That(result.NewRefreshToken.Token.Length > 0).IsTrue();
        await Assert.That(refreshTokens.Deleted.Count).IsEqualTo(1);
        await Assert.That(refreshTokens.Stored.Count).IsEqualTo(1);
    }

    [Test]
    public async Task RevokeRefreshTokenAsync_WithUnknownToken_DoesNothing()
    {
        var refreshTokens = new FakeRefreshTokenRepository();
        var service = Service(refreshTokens, User());

        await service.RevokeRefreshTokenAsync("unknown", CancellationToken.None);

        await Assert.That(refreshTokens.Deleted.Count).IsEqualTo(0);
    }

    [Test]
    public async Task RevokeAllTokensAsync_DeletesOnlyValidUserTokens()
    {
        var user = User();
        var otherUser = User();
        var refreshTokens = new FakeRefreshTokenRepository();
        refreshTokens.Tokens.AddRange(
        [
            new RefreshToken { TokenHash = "one", UserId = user.Id, User = user, ExpiresAt = DateTime.UtcNow.AddDays(1) },
            new RefreshToken { TokenHash = "two", UserId = user.Id, User = user, ExpiresAt = DateTime.UtcNow.AddDays(2) },
            new RefreshToken { TokenHash = "expired", UserId = user.Id, User = user, ExpiresAt = DateTime.UtcNow.AddDays(-1) },
            new RefreshToken { TokenHash = "other", UserId = otherUser.Id, User = otherUser, ExpiresAt = DateTime.UtcNow.AddDays(1) }
        ]);
        var service = Service(refreshTokens, user);

        await service.RevokeAllTokensAsync(user.Id, CancellationToken.None);

        await Assert.That(refreshTokens.Deleted.Count).IsEqualTo(2);
        await Assert.That(refreshTokens.Tokens.Count).IsEqualTo(2);
    }

    private static TokenService Service(FakeRefreshTokenRepository refreshTokens, params User[] users)
    {
        var userRepository = new FakeUserRepository();
        userRepository.Users.AddRange(users);
        return new TokenService(
            refreshTokens,
            userRepository,
            Options.Create(new JwtSettings
            {
                SecretKey = "super-secret-key-that-is-long-enough-for-hmac-sha256-123456",
                Issuer = "robot-coding-platform",
                Audience = "robot-coding-platform-users",
                AccessTokenExpirationMinutes = 15,
                RefreshTokenExpirationDays = 7
            }),
            NullLogger<TokenService>.Instance);
    }

    private static User User(string role = Roles.User) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Пользователь",
        Email = $"user-{Guid.NewGuid():N}@example.com",
        PasswordHash = "hash",
        Role = role
    };
}
