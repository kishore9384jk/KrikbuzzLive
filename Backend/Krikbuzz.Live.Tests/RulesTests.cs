using Krikbuzz.Live.Domain.Rules;
using Krikbuzz.Live.Application.Interfaces;
using Krikbuzz.Live.Application.Helpers;
using Krikbuzz.Live.Domain.Models;
using Krikbuzz.Live.Application.Services;
using Xunit;

namespace Krikbuzz.Live.Tests;

public record Delivery(int Runs = 0, int Extras = 0, ExtraType ExtraType = ExtraType.None, bool Wicket = false,
    WicketType? WicketType = null, int BatsmanId = 1, int BowlerId = 20, int OverNumber = 1, int? DismissedPlayerId = null) : IBallFacts;

public class RulesTests
{
    [Fact]
    public void Score_counts_extras_and_only_legal_balls()
    {
        IBallFacts[] balls =
        [
            new Delivery(4), new Delivery(Extras: 1, ExtraType: ExtraType.Wide),
            new Delivery(2, 1, ExtraType.NoBall), new Delivery(Extras: 2, ExtraType: ExtraType.LegBye),
            new Delivery(Wicket: true, WicketType: WicketType.Bowled)
        ];
        var s = ScoringEngine.Summarize(balls);
        Assert.Equal((10, 1, 3, "0.3"), (s.Runs, s.Wickets, s.LegalBalls, s.Overs));
        Assert.Equal(20.00m, s.RunRate);
        var bowling = Assert.Single(ScoringEngine.Bowling(balls));
        Assert.Equal((8, 1, 1, 1), (bowling.RunsConceded, bowling.Wickets, bowling.Wides, bowling.NoBalls));
        var bat = Assert.Single(ScoringEngine.Batting(balls));
        Assert.Equal((6, 4, true), (bat.Runs, bat.Balls, bat.IsOut));
    }

    [Theory]
    [InlineData(ExtraType.Wide, 1, 1)]
    [InlineData(ExtraType.NoBall, 0, 2)]
    [InlineData(ExtraType.Bye, 0, 0)]
    public void Rejects_impossible_extras(ExtraType type, int runs, int extras) =>
        Assert.NotNull(ScoringEngine.Validate(type, runs, extras, false, null));

    [Fact]
    public void Bowled_off_a_no_ball_is_rejected_but_run_out_is_not()
    {
        Assert.NotNull(ScoringEngine.Validate(ExtraType.NoBall, 0, 1, true, WicketType.Bowled));
        Assert.Null(ScoringEngine.Validate(ExtraType.NoBall, 0, 1, true, WicketType.RunOut));
    }

    [Fact]
    public void Strike_rotates_on_odd_runs_and_over_end()
    {
        int[] order = [1, 2, 3];
        Assert.Equal((2, 1), ScoringEngine.NextBatters([new Delivery(1)], order));
        Assert.Equal((2, 1), ScoringEngine.NextBatters(Enumerable.Range(0, 6).Select(_ => new Delivery()).ToArray(), order));
        Assert.Equal((3, 2), ScoringEngine.NextBatters([new Delivery(Wicket: true, WicketType: WicketType.Caught)], order));
    }

    [Theory]
    [InlineData("0-5", 5, 10)]
    [InlineData("0-5", 6, 3)]
    [InlineData("0-5", 11, 0)]
    [InlineData("11+", 10, 3)]
    public void Prediction_scoring(string bucket, int runs, int points) =>
        Assert.Equal(points, PredictionRules.Points(bucket, PredictionRules.BucketFor(runs)));

    [Fact]
    public void Limiter_allows_five_per_window()
    {
        var time = new ManualTime();
        var limiter = new SlidingWindowLimiter(5, TimeSpan.FromSeconds(10), time);
        var user = Guid.NewGuid();
        for (var i = 0; i < 5; i++) Assert.True(limiter.TryAcquire(user));
        Assert.False(limiter.TryAcquire(user));
        time.Now += TimeSpan.FromSeconds(10);
        Assert.True(limiter.TryAcquire(user));
    }

    [Fact]
    public void Ai_answer_must_preserve_facts()
    {
        const string facts = "Arun Vale has 42 runs.";
        Assert.True(AnswerValidator.IsFaithful(facts, "So far Arun Vale has scored 42 runs.", ["Arun Vale"]));
        Assert.False(AnswerValidator.IsFaithful(facts, "Arun Vale has 43 runs.", ["Arun Vale"]));
        Assert.False(AnswerValidator.IsFaithful(facts, "Bala Reef has 42 runs.", ["Arun Vale"]));
        Assert.False(AnswerValidator.IsFaithful(facts, "Arun Vale has 42 runs and two sixes.", ["Arun Vale"]));
    }

    [Theory]
    [InlineData(null, ModerationResult.Unavailable)]
    [InlineData("nonsense", ModerationResult.Unavailable)]
    [InlineData("{\"allowed\":false}", ModerationResult.Blocked)]
    [InlineData("{\"allowed\":true}", ModerationResult.Allowed)]
    public async Task Moderation_fails_closed(string? reply, ModerationResult expected) =>
        Assert.Equal(expected, await new ChatModerationService(new StubAI(reply)).CheckAsync("hi", default));
}

public class ManualTime : TimeProvider
{
    public DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    public override DateTimeOffset GetUtcNow() => Now;
}

public class StubAI(string? reply) : IAIService
{
    public Task<string?> GenerateAsync(string instruction, string input, bool json, CancellationToken ct) => Task.FromResult(reply);
}
