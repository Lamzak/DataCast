using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Infrastructure.AI;
using DataCast.Infrastructure.AI.Agent;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.ML.Profiling;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.Evaluation;

// Shared setup: the repository paths and the same reader and profiler the app uses.
internal sealed class EvaluationContext
{
    // UserSecretsId of src/DataCast.Web.
    private const string WebUserSecretsId = "c7982c46-5b49-4008-a019-08bbfd1638f7";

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

    // Read from the web app's user secrets, so keys never have to be typed on the command line.
    public string? WriterApiKey => new ConfigurationBuilder()
        .AddUserSecrets(WebUserSecretsId)
        .Build()["Llm:Writer:ApiKey"];

    public bool SampleExists(string file) => File.Exists(Path.Combine(SamplesRoot, file));

    // The app's agent with one model in both roles. Ollama Cloud needs a key: OLLAMA_API_KEY or the user secret.
    public (AnalysisAgent Agent, IChatClient Client) CreateAgent(string model, string endpoint, ILogger<AnalysisAgent> logger)
    {
        var settings = new LlmEndpointOptions
        {
            Endpoint = endpoint,
            Model = model,
            ApiKey = IsLocal(endpoint) ? null : Environment.GetEnvironmentVariable("OLLAMA_API_KEY") ?? WriterApiKey
        };
        var client = ChatClientFactory.Create(settings);
        var agent = new AnalysisAgent(client, client, new AnalysisPlanValidator(),
            Options.Create(new LlmOptions { Planner = settings, Writer = settings }), logger);
        return (agent, client);
    }

    public static bool IsLocal(string endpoint) => endpoint.Contains("localhost") || endpoint.Contains("127.0.0.1");

    // "gemma3:4b" -> "gemma3-4b", for report file names.
    public static string FileName(string model) => new(model.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' ? c : '-').ToArray());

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
