using DataCast.Application.Features.Analyses;

namespace DataCast.UnitTests.Analyses;

public class UnitRulesTests
{
    [Theory]
    [InlineData("Shitjet (EUR)", null, "EUR")]
    [InlineData("Konsumi i energjisë Elektrike", "Prodhimi dhe konsumi i energjisë elektrike sipas MWH dhe Viti/muaji", "MWh")]
    [InlineData("Prodhimi (GWh)", "sipas MWH", "GWh")]
    [InlineData("Përqindja e mbulimit", null, "%")]
    [InlineData("Price in €", null, "EUR")]
    [InlineData("2 Eksportet (FOB)", "Qarkullimi i mallrave në tregtinë e jashtme sipas Viti/muaji dhe Variabla", null)]
    [InlineData("Europe region", null, null)]
    public void Reads_only_units_that_are_written(string column, string? title, string? expected) =>
        Assert.Equal(expected, UnitRules.Detect(column, title));
}
