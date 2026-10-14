using DataCast.Infrastructure.AI;

namespace DataCast.UnitTests.Agent;

public class AiStatusCheckerTests
{
    [Theory]
    [InlineData("gemma3:4b", "gemma3:4b", true)]
    [InlineData("GEMMA3:4B", "gemma3:4b", true)]
    [InlineData("gemma3:latest", "gemma3", true)]
    [InlineData("gemma3:12b", "gemma3:4b", false)]
    [InlineData("gemma3:4b", "gemma3", false)]
    [InlineData(null, "gemma3", false)]
    public void Matches_model_names_from_the_tag_list(string? name, string model, bool expected) =>
        Assert.Equal(expected, AiStatusChecker.IsModel(name, model));
}
