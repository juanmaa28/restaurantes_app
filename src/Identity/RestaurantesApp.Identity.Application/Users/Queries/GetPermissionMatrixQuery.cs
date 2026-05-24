using MediatR;
using RestaurantesApp.Identity.Application.Authorization;

namespace RestaurantesApp.Identity.Application.Users.Queries;

public sealed record GetPermissionMatrixQuery : IRequest<IReadOnlyDictionary<string, IReadOnlyList<string>>>;

public sealed class GetPermissionMatrixQueryHandler
    : IRequestHandler<GetPermissionMatrixQuery, IReadOnlyDictionary<string, IReadOnlyList<string>>>
{
    public Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> Handle(
        GetPermissionMatrixQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(PermissionMatrix.All);
}
