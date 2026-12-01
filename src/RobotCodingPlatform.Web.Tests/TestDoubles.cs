using MassTransit;
using RobotCodingPlatform.Web.Features.Admin;
using RobotCodingPlatform.Web.Features.Auth;
using RobotCodingPlatform.Web.Features.Challenge;
using RobotCodingPlatform.Web.Features.Solution;
using RobotCodingPlatform.Web.Features.Statistics;
using RobotCodingPlatform.Web.Features.Statistics.Search;
using RobotCodingPlatform.Web.Features.Users;

namespace RobotCodingPlatform.Web.Tests;

internal sealed class FakeChallengeRepository(params Challenge[] challenges) : IChallengeRepository
{
    private readonly List<Challenge> _challenges = [.. challenges];

    public int SaveChangesCount { get; private set; }
    public Challenge? Created { get; private set; }

    public Task<Challenge> CreateAsync(Challenge challenge, CancellationToken ct = default)
    {
        Created = challenge;
        _challenges.Add(challenge);
        return Task.FromResult(challenge);
    }

    public Task<IReadOnlyList<Challenge>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Challenge>>(_challenges);

    public Task<Challenge?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_challenges.FirstOrDefault(c => c.Id == id));

    public Task<Challenge?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_challenges.FirstOrDefault(c => c.Id == id));

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task CreateAsync(User user)
    {
        Users.Add(user);
        return Task.CompletedTask;
    }

    public Task<User?> FindActiveAsync(Guid id) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id && u.DeletedAt is null));

    public Task<User?> FindByIdAsync(Guid id) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<User?> FindByEmailAsync(string email) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Email == email));

    public Task<bool> ExistsWithEmailAsync(string email) =>
        Task.FromResult(Users.Any(u => u.Email == email));

    public Task<User?> UpdateNameAsync(Guid id, string name)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user is null)
        {
            return Task.FromResult<User?>(null);
        }

        user.Name = name;
        user.UpdatedAt = DateTime.UtcNow;
        return Task.FromResult<User?>(user);
    }

    public Task<User?> SoftDeleteAsync(Guid id)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user is null)
        {
            return Task.FromResult<User?>(null);
        }

        user.DeletedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        return Task.FromResult<User?>(user);
    }
}

internal sealed class FakeAdminUserRepository(params User[] users) : IAdminUserRepository
{
    private readonly List<User> _users = [.. users];

    public Task<User?> FindByIdAsync(Guid id) =>
        Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

    public Task<(IReadOnlyList<User> Items, int Total)> GetUsersAsync(
        int page,
        int pageSize,
        string? search,
        bool includeDeleted,
        CancellationToken ct = default)
    {
        var query = _users.AsEnumerable();

        if (!includeDeleted)
        {
            query = query.Where(u => u.DeletedAt is null);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(u =>
                u.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var items = query.ToList();
        return Task.FromResult<(IReadOnlyList<User> Items, int Total)>((items, items.Count));
    }

    public Task<User?> RestoreAsync(Guid id)
    {
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user is null || user.DeletedAt is null)
        {
            return Task.FromResult<User?>(null);
        }

        user.DeletedAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        return Task.FromResult<User?>(user);
    }

    public Task<User?> ChangeRoleAsync(Guid id, string role)
    {
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user is null)
        {
            return Task.FromResult<User?>(null);
        }

        user.Role = role;
        user.UpdatedAt = DateTime.UtcNow;
        return Task.FromResult<User?>(user);
    }
}

internal sealed class FakeSolutionAttemptRepository : ISolutionAttemptRepository
{
    public SolutionAttempt? Added { get; private set; }
    public int SaveChangesCount { get; private set; }

    public void Add(SolutionAttempt attempt) => Added = attempt;

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }

    public Task<SolutionAttempt?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Added?.Id == id ? Added : null);

    public Task<SolutionAttempt?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Added?.Id == id ? Added : null);

    public Task<IReadOnlyList<SolutionAttempt>> GetForUserAsync(
        Guid? challengeId,
        Guid userId,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SolutionAttempt>>(
            Added is null ? [] : [Added]);

    public Task<IReadOnlyList<SolutionAttempt>> GetForChallengeAsync(
        Guid challengeId,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SolutionAttempt>>(
            Added is null ? [] : [Added]);
}

internal sealed class CapturingPublishEndpoint : IPublishEndpoint
{
    public object? PublishedMessage { get; private set; }

    public ConnectHandle ConnectPublishObserver(IPublishObserver observer) => default!;

    public Task Publish<T>(T message, CancellationToken cancellationToken = default)
        where T : class
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish<T>(
        T message,
        IPipe<PublishContext<T>> publishPipe,
        CancellationToken cancellationToken = default)
        where T : class
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish<T>(
        T message,
        IPipe<PublishContext> publishPipe,
        CancellationToken cancellationToken = default)
        where T : class
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish(object message, CancellationToken cancellationToken = default)
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish(
        object message,
        IPipe<PublishContext> publishPipe,
        CancellationToken cancellationToken = default)
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish(
        object message,
        Type messageType,
        CancellationToken cancellationToken = default)
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish(
        object message,
        Type messageType,
        IPipe<PublishContext> publishPipe,
        CancellationToken cancellationToken = default)
    {
        PublishedMessage = message;
        return Task.CompletedTask;
    }

    public Task Publish<T>(object values, CancellationToken cancellationToken = default)
        where T : class
    {
        PublishedMessage = values;
        return Task.CompletedTask;
    }

    public Task Publish<T>(
        object values,
        IPipe<PublishContext<T>> publishPipe,
        CancellationToken cancellationToken = default)
        where T : class
    {
        PublishedMessage = values;
        return Task.CompletedTask;
    }

    public Task Publish<T>(
        object values,
        IPipe<PublishContext> publishPipe,
        CancellationToken cancellationToken = default)
        where T : class
    {
        PublishedMessage = values;
        return Task.CompletedTask;
    }
}

internal sealed class FakeTokenService : ITokenService
{
    public User? GeneratedFor { get; private set; }
    public int GenerateCalls { get; private set; }
    public TokenGenerationResult Result { get; set; } = new(
        new NewToken("access", DateTime.UtcNow.AddMinutes(15)),
        new NewToken("refresh", DateTime.UtcNow.AddDays(7)));

    public Task<TokenGenerationResult> GenerateTokensAsync(User user, CancellationToken ct)
    {
        GenerateCalls++;
        GeneratedFor = user;
        return Task.FromResult(Result);
    }

    public Task<TokenGenerationResult> UpdateTokenAsync(string refreshToken, CancellationToken ct) =>
        Task.FromResult(Result);

    public Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct) =>
        Task.CompletedTask;

    public Task RevokeAllTokensAsync(Guid userId, CancellationToken ct) =>
        Task.CompletedTask;
}

internal sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    public List<RefreshToken> Tokens { get; } = [];
    public List<RefreshToken> Deleted { get; } = [];
    public List<RefreshToken> Stored { get; } = [];

    public Task<RefreshToken?> GetByHashedTokenAsync(string refreshToken, CancellationToken ct = default) =>
        Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == refreshToken));

    public Task<ICollection<RefreshToken>> GetValidUserTokensAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<ICollection<RefreshToken>>(
            [.. Tokens.Where(t => t.UserId == userId && t.IsValid)]);

    public Task StoreAsync(RefreshToken refreshToken, CancellationToken ct = default)
    {
        Stored.Add(refreshToken);
        Tokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(RefreshToken refreshToken, CancellationToken ct = default)
    {
        Deleted.Add(refreshToken);
        Tokens.Remove(refreshToken);
        return Task.CompletedTask;
    }

    public Task DeleteAllAsync(Guid userId, CancellationToken ct = default)
    {
        Tokens.RemoveAll(t => t.UserId == userId);
        return Task.CompletedTask;
    }
}

internal sealed class FakeStatisticsRepository : IStatisticsRepository
{
    public StatisticsOverviewDto Overview { get; set; } = new(0, 0, 0, 0, 0, 0, 0, null, null);
    public List<ChallengeStatisticsDto> Challenges { get; } = [];
    public List<SolutionAttemptStatisticsRowDto> Rows { get; } = [];
    public List<SolutionAttemptStatisticsDocument> Documents { get; } = [];
    public List<(int Skip, int Take)> DocumentRequests { get; } = [];

    public Task<StatisticsOverviewDto> GetOverviewAsync(
        DateTime? from,
        DateTime? to,
        CancellationToken ct = default) =>
        Task.FromResult(Overview);

    public Task<IReadOnlyList<ChallengeStatisticsDto>> GetChallengeStatisticsAsync(
        Guid? challengeId,
        DateTime? from,
        DateTime? to,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ChallengeStatisticsDto>>(Challenges);

    public Task<IReadOnlyList<SolutionAttemptStatisticsRowDto>> GetAttemptRowsAsync(
        Guid? challengeId,
        DateTime? from,
        DateTime? to,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SolutionAttemptStatisticsRowDto>>(Rows);

    public Task<IReadOnlyList<SolutionAttemptStatisticsDocument>> GetDocumentsAsync(
        int skip,
        int take,
        Guid? challengeId,
        CancellationToken ct = default)
    {
        DocumentRequests.Add((skip, take));
        return Task.FromResult<IReadOnlyList<SolutionAttemptStatisticsDocument>>(
            [.. Documents.Skip(skip).Take(take)]);
    }
}

internal sealed class FakeStatisticsSearchService : IStatisticsSearchService
{
    public bool Enabled { get; set; }
    public int IndexManyResult { get; set; }
    public int IndexManyCalls { get; private set; }
    public int RefreshCalls { get; private set; }
    public List<SolutionAttemptStatisticsDocument> Indexed { get; } = [];

    public Task<bool> EnsureIndexAsync(CancellationToken ct = default) =>
        Task.FromResult(Enabled);

    public Task<bool> IndexAsync(
        SolutionAttemptStatisticsDocument document,
        CancellationToken ct = default)
    {
        Indexed.Add(document);
        return Task.FromResult(IndexManyResult > 0);
    }

    public Task<int> IndexManyAsync(
        IReadOnlyCollection<SolutionAttemptStatisticsDocument> documents,
        CancellationToken ct = default)
    {
        IndexManyCalls++;
        Indexed.AddRange(documents);
        return Task.FromResult(IndexManyResult);
    }

    public Task RefreshAsync(CancellationToken ct = default)
    {
        RefreshCalls++;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SolutionAttemptStatisticsDocument>> SearchAsync(
        string? query,
        int take,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SolutionAttemptStatisticsDocument>>(Indexed.Take(take).ToList());

    public Task<OpenSearchStatusDto> GetStatusAsync(CancellationToken ct = default) =>
        Task.FromResult(new OpenSearchStatusDto(Enabled, Enabled, null, null, null, null));
}
