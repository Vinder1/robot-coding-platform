using System.Text;
using RobotCodingPlatform.Web.Features.Statistics;

namespace RobotCodingPlatform.Web.Tests;

public class StatisticsCsvBuilderTests
{
    [Test]
    public async Task BuildSummary_WritesBomHeaderAndRowValues()
    {
        var challengeId = Guid.NewGuid();
        var rows = new List<ChallengeStatisticsDto>
        {
            new(
                challengeId,
                "Испытание",
                10,
                4,
                5,
                1,
                3,
                40,
                new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                new DateTime(2026, 1, 3, 4, 5, 6, DateTimeKind.Utc))
        };

        var text = Encoding.UTF8.GetString(StatisticsCsvBuilder.BuildSummary(rows));

        await Assert.That(text.StartsWith('\uFEFF')).IsTrue();
        await Assert.That(text.Contains("Испытание")).IsTrue();
        await Assert.That(text.Contains(challengeId.ToString())).IsTrue();
        await Assert.That(text.Contains("2026-01-02 03:04:05")).IsTrue();
        await Assert.That(text.Contains("2026-01-03 04:05:06")).IsTrue();
        await Assert.That(text.Contains("40")).IsTrue();
    }

    [Test]
    public async Task BuildDetail_FormatsSuccessAsRussianYesNoAndEmpty()
    {
        var rows = new List<SolutionAttemptStatisticsRowDto>
        {
            Row(success: true),
            Row(success: false),
            Row(success: null)
        };

        var text = Encoding.UTF8.GetString(StatisticsCsvBuilder.BuildDetail(rows));

        await Assert.That(text.Contains("Да")).IsTrue();
        await Assert.That(text.Contains("Нет")).IsTrue();
        await Assert.That(text.Contains("Пользователь")).IsTrue();
    }

    [Test]
    public async Task BuildDetail_EscapesSemicolonsAndQuotes()
    {
        var rows = new List<SolutionAttemptStatisticsRowDto>
        {
            Row(userName: "Иван; \"Тест\"")
        };

        var text = Encoding.UTF8.GetString(StatisticsCsvBuilder.BuildDetail(rows));

        await Assert.That(text.Contains("\"Иван; \"\"Тест\"\"\"")).IsTrue();
    }

    [Test]
    public async Task BuildSummary_PreventsCsvFormulaInjection()
    {
        var rows = new List<ChallengeStatisticsDto>
        {
            new(
                Guid.NewGuid(),
                "=cmd|' /C calc'!A0",
                1,
                1,
                0,
                0,
                1,
                100,
                null,
                null)
        };

        var text = Encoding.UTF8.GetString(StatisticsCsvBuilder.BuildSummary(rows));

        await Assert.That(text.Contains("'=cmd|' /C calc'!A0")).IsTrue();
    }

    [Test]
    public async Task BuildDetail_WritesEmptyValuesForMissingFields()
    {
        var rows = new List<SolutionAttemptStatisticsRowDto>
        {
            Row(success: null, error: null, iterations: null, completedAt: null)
        };

        var text = Encoding.UTF8.GetString(StatisticsCsvBuilder.BuildDetail(rows));
        var dataLine = text.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries)[1];

        await Assert.That(dataLine.EndsWith(";")).IsTrue();
    }

    private static SolutionAttemptStatisticsRowDto Row(
        bool? success = true,
        string? userName = "Пользователь",
        string? error = "Ошибка",
        int? iterations = 5,
        DateTime? completedAt = null) => new(
        Guid.NewGuid(),
        "Испытание",
        Guid.NewGuid(),
        userName!,
        "user@example.com",
        "Succeeded",
        success,
        error,
        iterations,
        new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        completedAt);
}
