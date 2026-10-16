using DataCast.Application.Common.Models;
using Microsoft.JSInterop;

namespace DataCast.Web.Common;

// Sends a file from the server to the browser's downloads (see wwwroot/js/files.js).ow 
public sealed class FileDownloader(IJSRuntime js)
{
    public Task DownloadAsync(FileDto file) => DownloadAsync(file.FileName, file.Content);

    public async Task DownloadAsync(string fileName, byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var reference = new DotNetStreamReference(stream);
        try
        {
            await js.InvokeVoidAsync("dataCast.downloadFile", fileName, reference);
        }
        catch (JSDisconnectedException)
        {
            // The tab was closed or reloaded while the file was on its way; there is no one to give it to.
        }
    }
}
