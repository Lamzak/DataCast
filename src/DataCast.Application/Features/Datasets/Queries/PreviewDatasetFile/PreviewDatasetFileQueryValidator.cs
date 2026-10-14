using FluentValidation;

namespace DataCast.Application.Features.Datasets.Queries.PreviewDatasetFile;

public sealed class PreviewDatasetFileQueryValidator : AbstractValidator<PreviewDatasetFileQuery>
{
    public PreviewDatasetFileQueryValidator()
    {
        RuleFor(q => q.FileKey)
            .Must(DatasetFileRules.IsStagedKey)
            .WithErrorCode(DatasetErrors.StagedFileMissing.Code)
            .WithMessage(DatasetErrors.StagedFileMissing.Message);

        RuleFor(q => q.Format)
            .Must(f => f is not null && f.SkipRows is >= 0 and <= 50)
            .WithErrorCode(DatasetErrors.InvalidFormat.Code)
            .WithMessage(DatasetErrors.InvalidFormat.Message);
    }
}
