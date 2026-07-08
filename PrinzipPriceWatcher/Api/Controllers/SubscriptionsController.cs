using Microsoft.AspNetCore.Mvc;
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
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubscriptionResponse>> Create(
        [FromBody] CreateSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await subscriptionService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetPrices), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(CreateProblem(StatusCodes.Status400BadRequest, ex.Message));
        }
    }

    [HttpGet("prices")]
    [ProducesResponseType(typeof(IReadOnlyList<PriceListItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PriceListItem>>> GetPrices(CancellationToken cancellationToken)
    {
        var result = await subscriptionService.GetPricesAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/test-price")]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriptionResponse>> SetTestPrice(
        Guid id,
        [FromBody] SetTestPriceRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await subscriptionService.SetTestPriceAsync(id, request.Price, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(CreateProblem(StatusCodes.Status404NotFound, ex.Message));
        }
    }

    private ProblemDetails CreateProblem(int statusCode, string detail) =>
        new()
        {
            Status = statusCode,
            Title = statusCode switch
            {
                StatusCodes.Status404NotFound => "Subscription not found",
                _ => "Bad request"
            },
            Detail = detail
        };
}
