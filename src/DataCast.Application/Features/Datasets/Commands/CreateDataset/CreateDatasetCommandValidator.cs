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
            .WithErrorCode("Dataset.NameRequired")
            .WithMessage("Enter a name for the dataset.")
            .MaximumLength(200)
            .WithErrorCode("Dataset.NameTooLong")
            .WithMessage("The name can be at most 200 characters.");

        RuleFor(c => c.OriginalFileName).NotEmpty().MaximumLength(260);

        RuleFor(c => c.Format).NotNull();

        RuleFor(c => c.Format.Delimiter)
            .NotEmpty()
            .When(c => c.Format is { FileType: SourceFileType.Csv });
    }
}
