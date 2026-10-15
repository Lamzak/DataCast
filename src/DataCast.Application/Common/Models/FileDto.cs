namespace DataCast.Application.Common.Models;

// A file to hand to the browser: uploaded datasets, scored prediction files.
public sealed record FileDto(string FileName, byte[] Content);
