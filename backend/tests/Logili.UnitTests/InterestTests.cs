using Logili.Domain.Enquiries;

namespace Logili.UnitTests;
public sealed class InterestTests
{
    [Theory]
    [InlineData(null, 0, "Unknown")]
    [InlineData(1, 119, "Standard")]
    [InlineData(1, 120, "High")]
    [InlineData(2, 0, "High")]
    public void ScoreUsesSharedPropertySignalsOnly(int? views, int seconds, string expected) => Assert.Equal(expected, Interest.Assess(views, seconds).Grade);
}
