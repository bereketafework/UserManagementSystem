// =============================================================================
// FILE    : PlatformTenantsController.cs
// LAYER   : WebAPI -> Central -> Controllers
// PURPOSE : Internal API for the platform operator / billing (X-Api-Key):
//             GET    /tenants                                   companies + products
//             GET    /tenants/{tenantId}/subscriptions          all subscriptions
//             PUT    /tenants/{tenantId}/subscriptions/{product} start / renew
//             DELETE /tenants/{tenantId}/subscriptions/{product} cancel now
//           Changes apply to the company's users on their next request; their
//           access tokens carry the new product list from the next sign-in or
//           workspace switch.
// =============================================================================
using Application.Central.Subscription;
using Application.Central.Subscription.ActivateSubscription;
using Application.Central.Subscription.CancelSubscription;
using Application.Central.Subscription.ListTenants;
using Application.Central.Subscription.ListTenantSubscriptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Authorization;
using WebAPI.Central.Contracts.Tenant;

namespace WebAPI.Central.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.PlatformOperator)]
[Produces("application/json")]
[Route(CentralApiRoutes.InternalTenants)]
public sealed class PlatformTenantsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TenantSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListTenants(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TenantSummaryDto> tenants = await mediator.Send(new ListTenantsQuery(), cancellationToken);
        return Ok(tenants);
    }

    [HttpGet(CentralApiRoutes.TenantSubscriptions)]
    [ProducesResponseType<IReadOnlyList<SubscriptionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListSubscriptions(Guid tenantId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SubscriptionDto> subscriptions =
            await mediator.Send(new ListTenantSubscriptionsQuery(tenantId), cancellationToken);

        return Ok(subscriptions);
    }

    [HttpPut(CentralApiRoutes.TenantSubscriptionByProduct)]
    [ProducesResponseType<SubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateSubscription(
        Guid tenantId,
        string productCode,
        [FromBody] ActivateSubscriptionRequest? request,
        CancellationToken cancellationToken = default)
    {
        SubscriptionDto subscription = await mediator.Send(
            new ActivateSubscriptionCommand(tenantId, productCode, request?.ExpiresAt),
            cancellationToken);

        return Ok(subscription);
    }

    [HttpDelete(CentralApiRoutes.TenantSubscriptionByProduct)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelSubscription(
        Guid tenantId,
        string productCode,
        CancellationToken cancellationToken = default)
    {
        await mediator.Send(new CancelSubscriptionCommand(tenantId, productCode), cancellationToken);
        return NoContent();
    }
}
