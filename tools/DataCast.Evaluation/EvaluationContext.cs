using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.ML.Profiling;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.Evaluation;

// Shared setup: the repository paths and the same reader and profiler the app uses.
internal sealed class EvaluationContext
{
    public EvaluationContext()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        RepositoryRoot = FindRepositoryRoot();
        SamplesRoot = Path.Combine(RepositoryRoot, "data", "samples");

        var storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = SamplesRoot }), new ToolHostEnvironment(RepositoryRoot));
        Reader = new TabularFileReader(storage, NullLogger<TabularFileReader>.Instance);
    }

    public string RepositoryRoot { get; }
    public string SamplesRoot { get; }
    public TabularFileReader Reader { get; }
    public DatasetProfiler Profiler { get; } = new();

    public bool SampleExists(string file) => File.Exists(Path.Combine(SamplesRoot, file));

    public async Task<(TabularData Data, FileFormat Format, DatasetProfile Profile)> LoadAsync(string file)
    {
        var format = (await Reader.InspectAsync(file)).Value.Format;
        var data = (await Reader.ReadAsync(file, format)).Value;
        return (data, format, Profiler.Profile(data, format));
    }

    public string WriteReport(string relativePath, string content)
    {
        var path = Path.Combine(RepositoryRoot, "docs", "evaluation", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DataCast.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private sealed class ToolHostEnvironment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Evaluation";
        public string ApplicationName { get; set; } = "DataCast.Evaluation";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
