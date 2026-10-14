using DataCast.Application.Common.Models;
using FluentValidation;

namespace DataCast.Application.Features.Datasets.Commands.CreateDataset;

public sealed class CreateDatasetCommandValidator : AbstractValidator<CreateDatasetCommand>
{
    public CreateDatasetCommandValidator()
    {
        RuleFor(c => c.FileKey)
            .Must(DatasetFileRules.IsStagedKey)
            .WithErrorCode(DatasetErrors.StagedFileMissing.Code)
            .WithMessage(DatasetErrors.StagedFileMissing.Message);

        RuleFor(c => c.Name)
            .NotEmpty()
            .WithErrorCode(DatasetErrors.NameRequired.Code)
            .WithMessage(DatasetErrors.NameRequired.Message)
            .MaximumLength(200)
            .WithErrorCode(DatasetErrors.NameTooLong.Code)
            .WithMessage(DatasetErrors.NameTooLong.Message);

        RuleFor(c => c.OriginalFileName)
            .Must(name => DatasetFileRules.IsAllowedFileName(name) && name.Length <= 260)
            .WithErrorCode(DatasetErrors.UnsupportedFileType.Code)
            .WithMessage(DatasetErrors.UnsupportedFileType.Message);

        RuleFor(c => c.Format)
            .Must(f => f is not null
                       && f.SkipRows is >= 0 and <= 50
                       && (f.FileType != SourceFileType.Csv || !string.IsNullOrEmpty(f.Delimiter)))
            .WithErrorCode(DatasetErrors.InvalidFormat.Code)
            .WithMessage(DatasetErrors.InvalidFormat.Message);
    }
}
