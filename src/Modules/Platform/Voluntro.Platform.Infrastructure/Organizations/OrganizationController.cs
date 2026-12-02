using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voluntro.BuildingBlocks.Application;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Platform.Application.Organizations;

namespace Voluntro.Platform.Infrastructure.Organizations;

/// <summary>
/// The Organization. There is one, so it has no ID in the route. Created by Setup (M1.3), which has no endpoint here;
/// updated by the profile and localization endpoints (#28). Open for now: authorization arrives with Identity (#26).
/// </summary>
[Route("api/platform/organization")]
public sealed class OrganizationController(IQueryHandler<GetOrganization, OrganizationDto> getOrganization) : ApiController
{
    /// <summary>
    /// <c>GET /api/platform/organization</c>: the Organization with its <c>version</c>, or 404
    /// <c>platform.organization.not_found</c> before Setup.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<OrganizationDto>> Get(CancellationToken cancellationToken)
    {
        var result = await getOrganization.HandleAsync(new GetOrganization(), cancellationToken);

        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }
}
