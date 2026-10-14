using DataCast.Application.Common.Results;

namespace DataCast.Application.Features.Datasets;

// Codes double as resource keys in the UI ("Error_" + code with dots replaced).
public static class DatasetErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Dataset.NotFound", "The dataset was not found.");

    public static readonly Error FileEmpty =
        Error.Validation("Dataset.FileEmpty", "The file is empty.");

    public static readonly Error FileTooLarge =
        Error.Validation("Dataset.FileTooLarge", "The file is larger than 50 MB.");

    public static readonly Error UnsupportedFileType =
        Error.Validation("Dataset.UnsupportedFileType", "Only CSV and Excel files (.csv, .txt, .tsv, .xlsx, .xls) are supported.");

    public static readonly Error FileUnreadable =
        Error.Failure("Dataset.FileUnreadable", "The file could not be read. Check that it is a valid CSV or Excel file.");

    public static readonly Error NoDataRows =
        Error.Validation("Dataset.NoDataRows", "The file has no data rows.");

    public static readonly Error SheetNotFound =
        Error.Validation("Dataset.SheetNotFound", "The selected sheet was not found in the file.");

    public static readonly Error StagedFileMissing =
        Error.NotFound("Dataset.StagedFileMissing", "The uploaded file is no longer available. Please upload it again.");

    public static readonly Error ProfileMissing =
        Error.Failure("Dataset.ProfileMissing", "This dataset has no profile.");

    public static readonly Error NameRequired =
        Error.Validation("Dataset.NameRequired", "Enter a name for the dataset.");

    public static readonly Error NameTooLong =
        Error.Validation("Dataset.NameTooLong", "The name can be at most 200 characters.");

    public static readonly Error InvalidFormat =
        Error.Validation("Dataset.InvalidFormat", "The file format settings are not valid.");
}
