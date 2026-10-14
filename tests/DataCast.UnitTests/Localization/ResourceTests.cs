using System.Reflection;
using System.Xml.Linq;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets;

namespace DataCast.UnitTests.Localization;

// Every UI string and every error code must exist in both Albanian and English.
public class ResourceTests
{
    private static readonly string ResourcesDir = Path.Combine(TestPaths.RepositoryRoot, "src", "DataCast.Web", "Resources");

    private static readonly HashSet<string> Albanian = Keys("SharedResource.resx");
    private static readonly HashSet<string> English = Keys("SharedResource.en.resx");

    [Fact]
    public void Albanian_and_english_have_the_same_keys()
    {
        Assert.Empty(Albanian.Except(English));
        Assert.Empty(English.Except(Albanian));
    }

    [Fact]
    public void Every_error_code_is_translated()
    {
        var missing = DefinedErrors()
            .Select(e => "Error_" + e.Code.Replace('.', '_'))
            .Where(key => !Albanian.Contains(key) || !English.Contains(key))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Generic_fallback_messages_exist()
    {
        Assert.Contains("Error_InvalidInput", Albanian);
        Assert.Contains("Error_Unexpected", Albanian);
    }

    // Public static Error fields on the *Errors classes of the Application layer.
    private static IEnumerable<Error> DefinedErrors() =>
        typeof(DatasetErrors).Assembly.GetTypes()
            .Where(t => t.Name.EndsWith("Errors", StringComparison.Ordinal))
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(f => f.FieldType == typeof(Error))
            .Select(f => (Error)f.GetValue(null)!);

    private static HashSet<string> Keys(string fileName) =>
        XDocument.Load(Path.Combine(ResourcesDir, fileName))
            .Root!.Elements("data")
            .Select(e => e.Attribute("name")!.Value)
            .ToHashSet();
}
