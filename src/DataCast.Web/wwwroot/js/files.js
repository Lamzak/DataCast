// Saves a file streamed from the Blazor circuit (DotNetStreamReference) in the browser.
window.dataCast = window.dataCast || {};
window.dataCast.downloadFile = async (fileName, streamReference) => {
    const buffer = await streamReference.arrayBuffer();
    const url = URL.createObjectURL(new Blob([buffer]));
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
};
