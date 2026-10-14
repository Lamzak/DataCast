using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.ML.Profiling;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Samples;

// Runs the real sample files from data/samples through detection and profiling.
// Skipped when the files have not been downloaded (data/samples/download.ps1).
public class SampleDatasetTests
{
    private static readonly string SamplesRoot = Path.Combine(TestPaths.RepositoryRoot, "data", "samples");

    private readonly TabularFileReader _reader;
    private readonly DatasetProfiler _profiler = new();

    public SampleDatasetTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = SamplesRoot }), new TestHostEnvironment());
        _reader = new TabularFileReader(storage, NullLogger<TabularFileReader>.Instance);
    }

    [Fact]
    public async Task Telco_churn()
    {
        var (format, profile) = await LoadAsync("classification/telco-customer-churn.csv");

        Assert.Equal((",", ".", true), (format.Delimiter, format.DecimalSeparator, format.HasHeader));
        Assert.Equal(7043, profile.RowCount);
        Assert.True(Column(profile, "customerID").IsIdentifier);
        Assert.Equal(ColumnDataType.Boolean, Column(profile, "Churn").DataType);
        Assert.Equal(ColumnDataType.Numeric, Column(profile, "TotalCharges").DataType);
        Assert.Equal(11, Column(profile, "TotalCharges").MissingCount);
        Assert.Equal(ColumnDataType.Categorical, Column(profile, "Contract").DataType);
    }

    [Fact]
    public async Task Bank_marketing_uses_semicolons()
    {
        var (format, profile) = await LoadAsync("classification/bank-marketing.csv");

        Assert.Equal((";", true), (format.Delimiter, format.HasHeader));
        Assert.Equal(45211, profile.RowCount);
        Assert.Equal(ColumnDataType.Boolean, Column(profile, "y").DataType);
        Assert.Equal(ColumnDataType.Numeric, Column(profile, "age").DataType);
        Assert.Equal(ColumnDataType.Categorical, Column(profile, "job").DataType);
    }

    [Fact]
    public async Task California_housing()
    {
        var (format, profile) = await LoadAsync("regression/california-housing.csv");

        Assert.Equal((",", "."), (format.Delimiter, format.DecimalSeparator));
        Assert.Equal(20640, profile.RowCount);
        Assert.Equal(207, Column(profile, "total_bedrooms").MissingCount);
        Assert.Equal(ColumnDataType.Categorical, Column(profile, "ocean_proximity").DataType);
        Assert.Contains(profile.Correlations, c => c.ColumnA == "total_rooms" && c.ColumnB == "total_bedrooms" && c.Coefficient > 0.9);
    }

    [Fact]
    public async Task Wine_quality_uses_semicolons_and_decimal_dots()
    {
        var (format, profile) = await LoadAsync("regression/wine-quality-red.csv");

        Assert.Equal((";", "."), (format.Delimiter, format.DecimalSeparator));
        Assert.Equal(12, profile.ColumnCount);
        Assert.All(profile.Columns, c => Assert.Equal(ColumnDataType.Numeric, c.DataType));
        Assert.True(Column(profile, "quality").Numeric!.IsInteger);
    }

    [Theory]
    [InlineData("forecasting/airline-passengers.csv", "Month", 144)]
    [InlineData("forecasting/monthly-car-sales.csv", "Month", 108)]
    [InlineData("forecasting/monthly-champagne-sales.csv", "Month", 105)]
    public async Task Monthly_series(string file, string dateColumn, int periods)
    {
        var (_, profile) = await LoadAsync(file);

        var date = Column(profile, dateColumn).Date!;
        Assert.Equal(TimeFrequency.Monthly, date.Frequency);
        Assert.Equal(periods, date.PeriodCount);
        Assert.Equal(0, date.GapCount);
    }

    [Fact]
    public async Task Daily_series()
    {
        var (_, profile) = await LoadAsync("forecasting/daily-female-births.csv");

        var date = Column(profile, "Date").Date!;
        Assert.Equal(TimeFrequency.Daily, date.Frequency);
        Assert.Equal(365, date.PeriodCount);
    }

    [Fact]
    public async Task Kosovo_format_export()
    {
        var (format, profile) = await LoadAsync("forecasting/champagne-sales-kosovo-format.csv");

        Assert.Equal((";", ",", "."), (format.Delimiter, format.DecimalSeparator, format.ThousandsSeparator));
        var date = Column(profile, "Data");
        Assert.Equal(ColumnDataType.DateTime, date.DataType);
        Assert.Equal("dd.MM.yyyy", date.Date!.Format);
        Assert.Equal(TimeFrequency.Monthly, date.Date.Frequency);

        var sales = Column(profile, "Shitjet (EUR)");
        Assert.Equal(ColumnDataType.Numeric, sales.DataType);
        Assert.Equal(0, sales.InvalidCount);
        // Lowest month is 1,413 units, written as "17.478,81".
        Assert.Equal(1413 * 12.37, sales.Numeric!.Min, 2);
    }

    [Fact]
    public async Task Kosovo_trade_excel_with_title_row()
    {
        var (format, profile) = await LoadAsync("forecasting/kosovo-trade-monthly.xlsx");

        Assert.Equal((SourceFileType.Excel, 1, true, false), (format.FileType, format.SkipRows, format.HasHeader, format.Transpose));
        Assert.Equal(104, profile.RowCount);

        var month = profile.Columns[0].Date!;
        Assert.Equal(TimeFrequency.Monthly, month.Frequency);
        Assert.Equal(0, month.GapCount);
        Assert.Equal(ColumnDataType.Numeric, Column(profile, "2 Eksportet (FOB)").DataType);
    }

    [Fact]
    public async Task Kosovo_electricity_excel_is_rotated()
    {
        var (format, profile) = await LoadAsync("forecasting/kosovo-electricity-monthly.xlsx");

        Assert.True(format.Transpose);
        var period = Column(profile, "Period");
        Assert.Equal(ColumnDataType.DateTime, period.DataType);
        Assert.Equal(TimeFrequency.Monthly, period.Date!.Frequency);
        Assert.Equal(profile.RowCount, period.Date.PeriodCount);
        Assert.Contains(profile.Columns, c => c.Name.StartsWith("Prodhimi Bruto nga Termocentralet") && c.DataType == ColumnDataType.Numeric);
    }

    [Fact]
    public async Task Credit_card_default_xls_with_two_header_rows()
    {
        var (format, profile) = await LoadAsync("classification/credit-card-default.xls");

        Assert.Equal((1, true), (format.SkipRows, format.HasHeader));
        Assert.Equal(30000, profile.RowCount);
        Assert.True(Column(profile, "ID").IsIdentifier);
        Assert.Equal(ColumnDataType.Numeric, Column(profile, "LIMIT_BAL").DataType);
        Assert.Contains(profile.Columns, c => c.Name == "default payment next month");
    }

    [Fact]
    public async Task Energy_efficiency_xlsx()
    {
        var (format, profile) = await LoadAsync("regression/energy-efficiency.xlsx");

        Assert.Equal((0, true), (format.SkipRows, format.HasHeader));
        Assert.Equal((768, 10), (profile.RowCount, profile.ColumnCount));
        Assert.All(profile.Columns, c => Assert.Equal(ColumnDataType.Numeric, c.DataType));
    }

    [Fact]
    public async Task Concrete_strength_xls()
    {
        var (_, profile) = await LoadAsync("regression/concrete-strength.xls");

        Assert.Equal((1030, 9), (profile.RowCount, profile.ColumnCount));
        Assert.All(profile.Columns, c => Assert.Equal(ColumnDataType.Numeric, c.DataType));
    }

    private async Task<(FileFormat Format, DatasetProfile Profile)> LoadAsync(string relativePath)
    {
        Assert.SkipUnless(File.Exists(Path.Combine(SamplesRoot, relativePath)), $"Sample {relativePath} not downloaded.");

        var inspection = await _reader.InspectAsync(relativePath, TestContext.Current.CancellationToken);
        Assert.True(inspection.IsSuccess);

        var data = await _reader.ReadAsync(relativePath, inspection.Value.Format, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(data.IsSuccess);

        return (inspection.Value.Format, _profiler.Profile(data.Value, inspection.Value.Format));
    }

    private static ColumnProfile Column(DatasetProfile profile, string name) =>
        profile.Columns.Single(c => c.Name == name);


    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "DataCast.UnitTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
