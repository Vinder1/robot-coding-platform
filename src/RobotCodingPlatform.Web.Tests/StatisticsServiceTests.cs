using System.Text;
using RobotCodingPlatform.Web.Features.Statistics;
using RobotCodingPlatform.Web.Features.Statistics.Search;

namespace RobotCodingPlatform.Web.Tests;

public class StatisticsServiceTests
{
    [Test]
    public async Task GetOverviewAsync_DelegatesToRepository()
    {
        var repository = new FakeStatisticsRepository
        {
            Overview = new StatisticsOverviewDto(10, 4, 5, 1, 3, 2, 40, null, null)
        };
        var service = new StatisticsService(repository, new FakeStatisticsSearchService());

        var result = await service.GetOverviewAsync(null, null);

        await Assert.That(result).IsEqualTo(repository.Overview);
    }

    [Test]
    public async Task GetChallengesAsync_DelegatesToRepository()
    {
        var challenge = new ChallengeStatisticsDto(
            Guid.NewGuid(), "Испытание", 1, 1, 0, 0, 1, 100, null, null);
        var repository = new FakeStatisticsRepository();
        repository.Challenges.Add(challenge);
        var service = new StatisticsService(repository, new FakeStatisticsSearchService());

        var result = await service.GetChallengesAsync(null, null, null);

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result[0]).IsEqualTo(challenge);
    }

    [Test]
    public async Task ExportAsync_Detail_UsesDetailRowsAndFileName()
    {
        var row = new SolutionAttemptStatisticsRowDto(
            Guid.NewGuid(),
            "Испытание",
            Guid.NewGuid(),
            "Пользователь",
            "user@example.com",
            "Succeeded",
            true,
            null,
            5,
            new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            null);
        var repository = new FakeStatisticsRepository();
        repository.Rows.Add(row);
        var service = new StatisticsService(repository, new FakeStatisticsSearchService());

        var result = await service.ExportAsync(null, null, null, detail: true);

        await Assert.That(result.FileName.StartsWith("statistics-detail-")).IsTrue();
        await Assert.That(result.FileName.EndsWith(".csv")).IsTrue();
        var text = Encoding.UTF8.GetString(result.Content);
        await Assert.That(text.Contains("Пользователь")).IsTrue();
        await Assert.That(text.Contains("Succeeded")).IsTrue();
    }

    [Test]
    public async Task ExportAsync_Summary_UsesChallengeStatistics()
    {
        var repository = new FakeStatisticsRepository();
        repository.Challenges.Add(new ChallengeStatisticsDto(
            Guid.NewGuid(), "Испытание", 1, 1, 0, 0, 1, 100, null, null));
        var service = new StatisticsService(repository, new FakeStatisticsSearchService());

        var result = await service.ExportAsync(null, null, null, detail: false);

        await Assert.That(result.FileName.StartsWith("statistics-summary-")).IsTrue();
        var text = Encoding.UTF8.GetString(result.Content);
        await Assert.That(text.Contains("Испытание")).IsTrue();
        await Assert.That(text.Contains("Всего попыток")).IsTrue();
    }

    [Test]
    public async Task ReindexOpenSearchAsync_WhenDisabled_ReturnsDisabledResult()
    {
        var repository = new FakeStatisticsRepository();
        var search = new FakeStatisticsSearchService { Enabled = false };
        var service = new StatisticsService(repository, search);

        var result = await service.ReindexOpenSearchAsync();

        await Assert.That(result.Enabled).IsFalse();
        await Assert.That(result.Indexed).IsEqualTo(0);
        await Assert.That(result.Message).IsNotNull();
        await Assert.That(search.IndexManyCalls).IsEqualTo(0);
    }

    [Test]
    public async Task ReindexOpenSearchAsync_WhenEnabled_IndexesDocumentsAndRefreshes()
    {
        var repository = new FakeStatisticsRepository();
        repository.Documents.AddRange(Enumerable.Range(0, 3).Select(_ => Document()));
        var search = new FakeStatisticsSearchService { Enabled = true, IndexManyResult = 3 };
        var service = new StatisticsService(repository, search);

        var result = await service.ReindexOpenSearchAsync();

        await Assert.That(result.Enabled).IsTrue();
        await Assert.That(result.Indexed).IsEqualTo(3);
        await Assert.That(result.Message).IsNull();
        await Assert.That(search.IndexManyCalls).IsEqualTo(1);
        await Assert.That(search.RefreshCalls).IsEqualTo(1);
        await Assert.That(search.Indexed.Count).IsEqualTo(3);
        await Assert.That(repository.DocumentRequests.Count).IsEqualTo(1);
        await Assert.That(repository.DocumentRequests[0]).IsEqualTo((0, 500));
    }

    [Test]
    public async Task ReindexOpenSearchAsync_WhenIndexingFails_StopsAndReturnsMessage()
    {
        var repository = new FakeStatisticsRepository();
        repository.Documents.AddRange(Enumerable.Range(0, 3).Select(_ => Document()));
        var search = new FakeStatisticsSearchService { Enabled = true, IndexManyResult = 0 };
        var service = new StatisticsService(repository, search);

        var result = await service.ReindexOpenSearchAsync();

        await Assert.That(result.Enabled).IsTrue();
        await Assert.That(result.Indexed).IsEqualTo(0);
        await Assert.That(result.Message).IsNotNull();
        await Assert.That(result.Message!.Contains("недоступен")).IsTrue();
        await Assert.That(search.RefreshCalls).IsEqualTo(0);
        await Assert.That(repository.DocumentRequests.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReindexOpenSearchAsync_WhenNoDocuments_ReturnsEmptyResult()
    {
        var repository = new FakeStatisticsRepository();
        var search = new FakeStatisticsSearchService { Enabled = true };
        var service = new StatisticsService(repository, search);

        var result = await service.ReindexOpenSearchAsync();

        await Assert.That(result.Enabled).IsTrue();
        await Assert.That(result.Indexed).IsEqualTo(0);
        await Assert.That(result.Message).IsNull();
        await Assert.That(search.RefreshCalls).IsEqualTo(0);
    }

    private static SolutionAttemptStatisticsDocument Document() => new()
    {
        AttemptId = Guid.NewGuid().ToString(),
        ChallengeId = Guid.NewGuid().ToString(),
        ChallengeName = "Испытание",
        UserId = Guid.NewGuid().ToString(),
        UserName = "Пользователь",
        Status = "Succeeded",
        Success = true,
        CreatedAt = DateTime.UtcNow
    };
}
