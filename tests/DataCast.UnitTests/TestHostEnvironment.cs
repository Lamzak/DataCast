using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace DataCast.UnitTests;

// Enough of a host for LocalFileStorage, which resolves relative storage paths against the content root.
internal sealed class TestHostEnvironment(string? contentRoot = null) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Test";
    public string ApplicationName { get; set; } = "DataCast.UnitTests";
    public string ContentRootPath { get; set; } = contentRoot ?? AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
