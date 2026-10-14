using DataCast.Application.Common.Validation;
using DataCast.Application.Features.Datasets;
using FluentValidation;

namespace DataCast.Application.Features.Predictions.Commands.Predict;

// Same file rules as dataset uploads.
public sealed class PredictCommandValidator : AbstractValidator<PredictCommand>
{
    public PredictCommandValidator()
    {
        RuleFor(c => c.FileName)
            .Must(DatasetFileRules.IsAllowedFileName)
            .WithError(DatasetErrors.UnsupportedFileType);

        RuleFor(c => c.FileSize)
            .GreaterThan(0)
            .WithError(DatasetErrors.FileEmpty)
            .LessThanOrEqualTo(DatasetFileRules.MaxFileSizeBytes)
            .WithError(DatasetErrors.FileTooLarge);
    }
}
