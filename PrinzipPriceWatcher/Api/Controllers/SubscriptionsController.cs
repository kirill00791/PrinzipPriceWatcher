using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PrinzipPriceWatcher.Api.Filters;
using PrinzipPriceWatcher.Application.Dtos;
using PrinzipPriceWatcher.Application.Interfaces;

namespace PrinzipPriceWatcher.Api.Controllers;

/// <summary>
/// HTTP API для подписок и просмотра актуальных цен.
/// </summary>
[ApiController]
[Route("api/subscriptions")]
public class SubscriptionsController(ISubscriptionService subscriptionService) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("subscriptions")]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SubscriptionResponse>> Create(
        [FromBody] CreateSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await subscriptionService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriptionResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await subscriptionService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("prices")]
    [ProducesResponseType(typeof(IReadOnlyList<PriceListItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PriceListItem>>> GetPrices(CancellationToken cancellationToken)
    {
        var result = await subscriptionService.GetPricesAsync(cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await subscriptionService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/test-price")]
    [DevelopmentOnly]
    [EnableRateLimiting("subscriptions")]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriptionResponse>> SetTestPrice(
        Guid id,
        [FromBody] SetTestPriceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await subscriptionService.SetTestPriceAsync(id, request.Price, cancellationToken);
        return Ok(result);
    }
}
