using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets;
using ExcelDataReader;
using Microsoft.Extensions.Logging;

namespace DataCast.Infrastructure.Files;

internal sealed class TabularFileReader(IFileStorage storage, ILogger<TabularFileReader> logger) : ITabularFileReader
{
    private const int SampleBytes = 64 * 1024;
    private const int SampleLines = 100;
    private const string TransposedFirstHeader = "Period";

    public async Task<Result<FileInspection>> InspectAsync(string fileKey, CancellationToken cancellationToken = default)
    {
        try
        {
            return DatasetFileRules.IsExcel(fileKey)
                ? InspectExcel(fileKey)
                : await InspectCsvAsync(fileKey, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not inspect file {FileKey}", fileKey);
            return DatasetErrors.FileUnreadable;
        }
    }

    public async Task<Result<TabularData>> ReadAsync(
        string fileKey,
        FileFormat format,
        int? maxRows = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Rotated tables need every row, since each row becomes a column.
            var rowLimit = format.Transpose ? null : maxRows + format.SkipRows + (format.HasHeader ? 1 : 0);

            if (format.FileType == SourceFileType.Excel)
            {
                var sheet = ReadExcelSheet(fileKey, format.SheetName, rowLimit);
                return sheet is null ? DatasetErrors.SheetNotFound : BuildTable(sheet, format, maxRows);
            }

            var rows = await ReadCsvRowsAsync(fileKey, format, rowLimit, cancellationToken);
            return BuildTable(rows, format, maxRows);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not read file {FileKey}", fileKey);
            return DatasetErrors.FileUnreadable;
        }
    }

    private async Task<Result<FileInspection>> InspectCsvAsync(string fileKey, CancellationToken cancellationToken)
    {
        var buffer = new byte[SampleBytes];
        int read;
        await using (var stream = storage.OpenRead(fileKey))
        {
            read = await stream.ReadAtLeastAsync(buffer, SampleBytes, throwOnEndOfStream: false, cancellationToken);
        }

        if (read == 0)
            return DatasetErrors.FileEmpty;

        var isTruncated = read == SampleBytes;
        var (encoding, encodingName) = TableFormatDetector.DetectEncoding(buffer.AsSpan(0, read), isTruncated);

        var lines = encoding.GetString(buffer, 0, read).TrimStart('﻿').Split('\n');
        var sampleLines = (isTruncated ? lines[..^1] : lines)
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.Trim().Length > 0)
            .Take(SampleLines)
            .ToList();

        var delimiter = TableFormatDetector.DetectDelimiter(sampleLines);
        var rows = sampleLines
            .Select(l => (string?[])TableFormatDetector.SplitLine(l, delimiter))
            .Where(r => !TableFormatDetector.IsEmptyRow(r))
            .ToList();

        if (rows.Count == 0)
            return DatasetErrors.FileEmpty;

        var layout = TableFormatDetector.DetectLayout(rows);
        var (decimalSeparator, thousandsSeparator) = TableFormatDetector.DetectNumberFormat(
            rows.Skip(layout.SkipRows + (layout.HasHeader ? 1 : 0)).SelectMany(r => r).OfType<string>());

        var format = new FileFormat
        {
            FileType = SourceFileType.Csv,
            Delimiter = delimiter.ToString(),
            DecimalSeparator = decimalSeparator,
            ThousandsSeparator = thousandsSeparator,
            HasHeader = layout.HasHeader,
            SkipRows = layout.SkipRows,
            Transpose = layout.Transpose,
            Title = TableFormatDetector.Title(rows, layout.SkipRows),
            Encoding = encodingName
        };

        return new FileInspection(format, []);
    }

    private Result<FileInspection> InspectExcel(string fileKey)
    {
        var sheetNames = new List<string>();
        using (var stream = storage.OpenRead(fileKey))
        using (var reader = ExcelReaderFactory.CreateReader(stream))
        {
            do
            {
                sheetNames.Add(reader.Name);
            } while (reader.NextResult());
        }

        // Workbooks often carry empty "Sheet2", "Sheet3"; start with the first one that has data.
        foreach (var sheetName in sheetNames)
        {
            var rows = ReadExcelSheet(fileKey, sheetName, SampleLines);
            if (rows is not { Count: > 0 })
                continue;

            var layout = TableFormatDetector.DetectLayout(rows);
            var format = new FileFormat
            {
                FileType = SourceFileType.Excel,
                Delimiter = string.Empty,
                DecimalSeparator = ".",
                HasHeader = layout.HasHeader,
                SkipRows = layout.SkipRows,
                Transpose = layout.Transpose,
                Title = TableFormatDetector.Title(rows, layout.SkipRows),
                Encoding = string.Empty,
                SheetName = sheetName
            };

            return new FileInspection(format, sheetNames);
        }

        return DatasetErrors.FileEmpty;
    }

    // Completely empty rows are dropped here, so SkipRows counts only rows with content.
    private async Task<List<string?[]>> ReadCsvRowsAsync(
        string fileKey,
        FileFormat format,
        int? rowLimit,
        CancellationToken cancellationToken)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = format.Delimiter,
            HasHeaderRecord = false,
            BadDataFound = null,
            MissingFieldFound = null,
            IgnoreBlankLines = true,
            TrimOptions = TrimOptions.Trim,
            DetectColumnCountChanges = false
        };

        await using var stream = storage.OpenRead(fileKey);
        using var streamReader = new StreamReader(stream, GetEncoding(format.Encoding), detectEncodingFromByteOrderMarks: true);
        using var parser = new CsvParser(streamReader, config);

        var rows = new List<string?[]>();
        while ((rowLimit is null || rows.Count < rowLimit) && await parser.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (parser.Record is { } record && !TableFormatDetector.IsEmptyRow(record))
                rows.Add(record);
        }

        return rows;
    }

    // Returns null when the sheet does not exist.
    private List<string?[]>? ReadExcelSheet(string fileKey, string? sheetName, int? rowLimit)
    {
        using var stream = storage.OpenRead(fileKey);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        if (sheetName is not null)
        {
            while (reader.Name != sheetName)
            {
                if (!reader.NextResult())
                    return null;
            }
        }

        var rows = new List<string?[]>();
        while ((rowLimit is null || rows.Count < rowLimit) && reader.Read())
        {
            var cells = new string?[reader.FieldCount];
            for (var i = 0; i < cells.Length; i++)
                cells[i] = FormatExcelCell(reader.GetValue(i));

            if (!TableFormatDetector.IsEmptyRow(cells))
                rows.Add(cells);
        }

        // Excel often reports formatted but empty trailing columns.
        var width = rows.Count == 0 ? 0 : rows.Max(r => Array.FindLastIndex(r, c => !string.IsNullOrWhiteSpace(c)) + 1);
        return rows.Select(r => r.Take(width).ToArray()).ToList();
    }

    private static Result<TabularData> BuildTable(List<string?[]> rawRows, FileFormat format, int? maxRows)
    {
        var rows = TableFormatDetector.TrimFooter(rawRows.Skip(format.SkipRows).ToList());
        if (format.Transpose)
            rows = Transpose(rows);

        if (rows.Count == 0)
            return DatasetErrors.FileEmpty;

        var columnCount = format.HasHeader ? rows[0].Length : rows.Max(r => r.Length);
        var headerRow = format.HasHeader ? rows[0] : [];
        if (format.Transpose && headerRow.Length > 0 && string.IsNullOrWhiteSpace(headerRow[0]))
            headerRow[0] = TransposedFirstHeader;

        var dataRows = rows
            .Skip(format.HasHeader ? 1 : 0)
            .Take(maxRows ?? int.MaxValue)
            .Select(r => r.Length == columnCount ? r : Resize(r, columnCount))
            .ToList();

        return new TabularData(BuildHeaders(headerRow, columnCount), dataRows)
        {
            Title = format.Title ?? TableFormatDetector.Title(rawRows, format.SkipRows)
        };
    }

    private static List<string?[]> Transpose(List<string?[]> rows)
    {
        if (rows.Count == 0)
            return rows;

        var width = rows.Max(r => r.Length);
        var result = new List<string?[]>(width);
        for (var column = 0; column < width; column++)
            result.Add(rows.Select(r => column < r.Length ? r[column] : null).ToArray());

        return result;
    }

    // Fills blank names and makes duplicates unique: "Column3", "Sales_2".
    private static List<string> BuildHeaders(string?[] headerRow, int columnCount)
    {
        var headers = new List<string>(columnCount);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < columnCount; i++)
        {
            var name = i < headerRow.Length ? headerRow[i]?.Trim() : null;
            if (string.IsNullOrEmpty(name))
                name = $"Column{i + 1}";

            var unique = name;
            for (var suffix = 2; !seen.Add(unique); suffix++)
                unique = $"{name}_{suffix}";

            headers.Add(unique);
        }

        return headers;
    }

    private static string?[] Resize(string?[] row, int length)
    {
        var resized = new string?[length];
        Array.Copy(row, resized, Math.Min(row.Length, length));
        return resized;
    }

    private static string? FormatExcelCell(object? value) => value switch
    {
        null => null,
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        DateTime dt when dt.TimeOfDay == TimeSpan.Zero => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim()
    };

    private static Encoding GetEncoding(string name) =>
        string.IsNullOrEmpty(name) ? new UTF8Encoding(false) : Encoding.GetEncoding(name);
}
