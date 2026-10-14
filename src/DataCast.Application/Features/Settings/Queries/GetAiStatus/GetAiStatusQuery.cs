using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Settings.Queries.GetAiStatus;

public sealed record GetAiStatusQuery : IQuery<Result<IReadOnlyList<AiRoleStatus>>>;

public sealed class GetAiStatusQueryHandler(IAiStatusChecker checker)
    : IQueryHandler<GetAiStatusQuery, Result<IReadOnlyList<AiRoleStatus>>>
{
    public async ValueTask<Result<IReadOnlyList<AiRoleStatus>>> Handle(GetAiStatusQuery query, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<AiRoleStatus>>.Success(await checker.CheckAsync(cancellationToken));
}
