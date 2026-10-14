using FluentValidation;

namespace DataCast.Application.Features.Datasets.Commands.StageDatasetFile;

public sealed class StageDatasetFileCommandValidator : AbstractValidator<StageDatasetFileCommand>
{
    public StageDatasetFileCommandValidator()
    {
        RuleFor(c => c.FileName)
            .Must(DatasetFileRules.IsAllowedFileName)
            .WithErrorCode(DatasetErrors.UnsupportedFileType.Code)
            .WithMessage(DatasetErrors.UnsupportedFileType.Message);

        RuleFor(c => c.FileSize)
            .GreaterThan(0)
            .WithErrorCode(DatasetErrors.FileEmpty.Code)
            .WithMessage(DatasetErrors.FileEmpty.Message)
            .LessThanOrEqualTo(DatasetFileRules.MaxFileSizeBytes)
            .WithErrorCode(DatasetErrors.FileTooLarge.Code)
            .WithMessage(DatasetErrors.FileTooLarge.Message);
    }
}
