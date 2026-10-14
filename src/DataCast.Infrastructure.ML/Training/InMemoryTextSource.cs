using System.Text;
using Microsoft.ML.Data;

namespace DataCast.Infrastructure.ML.Training;

// Lets ML.NET's TextLoader read a tab-separated table built in memory, so no temp files are needed.
internal sealed class InMemoryTextSource(string content) : IMultiStreamSource
{
    public int Count => 1;

    public string? GetPathOrNull(int index) => null;

    public Stream Open(int index) => new MemoryStream(Encoding.UTF8.GetBytes(content));

    public TextReader OpenTextReader(int index) => new StringReader(content);
}
