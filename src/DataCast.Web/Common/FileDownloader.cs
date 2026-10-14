using Microsoft.JSInterop;

namespace DataCast.Web.Common;

// Sends a file from the server to the browser's downloads (see wwwroot/js/files.js).
public sealed class FileDownloader(IJSRuntime js)
{
    public async Task DownloadAsync(string fileName, byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var reference = new DotNetStreamReference(stream);
        await js.InvokeVoidAsync("dataCast.downloadFile", fileName, reference);
    }
}
