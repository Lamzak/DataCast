using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Settings.Queries.GetEmailStatus;

// Where invitations and reset links go, for the settings page; the SMTP password is never part of it.
public sealed record GetEmailStatusQuery : IQuery<Result<EmailStatus>>;

public sealed class GetEmailStatusQueryHandler(IEmailSender sender) : IQueryHandler<GetEmailStatusQuery, Result<EmailStatus>>
{
    public ValueTask<Result<EmailStatus>> Handle(GetEmailStatusQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Result<EmailStatus>.Success(sender.Status));
}
