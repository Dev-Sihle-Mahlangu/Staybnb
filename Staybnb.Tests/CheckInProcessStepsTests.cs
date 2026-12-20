using Staybnb.Web.Services;
using Xunit;

namespace Staybnb.Tests;

public class CheckInProcessStepsTests
{
    [Fact]
    public void Json_round_trip_keeps_rules_and_documents()
    {
        var steps = new CheckInProcessSteps
        {
            Rules = new List<string> { "No smoking" },
            RequiredDocuments = new List<string> { "ID or Passport" }
        };

        var parsed = CheckInProcessSteps.Parse(steps.ToJson());

        Assert.Equal(steps.Rules, parsed.Rules);
        Assert.Equal(steps.RequiredDocuments, parsed.RequiredDocuments);
    }

    [Fact]
    public void Parse_of_invalid_json_returns_empty_steps()
    {
        var parsed = CheckInProcessSteps.Parse("not json");
        Assert.Empty(parsed.Rules);
    }

    [Fact]
    public void SplitLines_trims_removes_blanks_and_duplicates()
    {
        var lines = CheckInProcessSteps.SplitLines("  A \r\n\r\nB\na\n");
        Assert.Equal(new[] { "A", "B" }, lines);
    }
}
