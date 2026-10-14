using DataCast.Application.Common.Results;
using FluentValidation;

namespace DataCast.Application.Common.Validation;

public static class ValidationExtensions
{
    // Uses a predefined Error, so validation failures carry codes the UI can translate.
    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        Error error) =>
        rule.WithErrorCode(error.Code).WithMessage(error.Message);
}
