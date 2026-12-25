using EduEscape.Api.Services;

namespace EduEscape.Api.Tests.Unit;

/// <summary>Strategy pattern: each pass policy on its own.</summary>
public class PassPolicyTests
{
    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(4, 5, false)]
    [InlineData(0, 5, false)]
    [InlineData(0, 0, false)]
    public void All_correct_policy(int score, int total, bool expected) =>
        Assert.Equal(expected, new AllCorrectPassPolicy().IsPassed(score, total));

    [Theory]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(3, false)]
    public void Threshold_policy(int score, bool expected) =>
        Assert.Equal(expected, new ThresholdPassPolicy(4).IsPassed(score, 5));

    [Fact]
    public void Threshold_below_one_is_not_allowed() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThresholdPassPolicy(0));
}
