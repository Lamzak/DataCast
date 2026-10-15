using DataCast.Application.Common.Models;

namespace DataCast.Application.Common.Interfaces;

// The scored file people download: the uploaded columns first, then the prediction (and probability) columns.
public interface IPredictionWorkbook
{
    const string Extension = ".xlsx";

    byte[] Write(TabularData data, FileFormat format, IReadOnlyList<string> addedHeaders, IReadOnlyList<RowPrediction> scored);
}
