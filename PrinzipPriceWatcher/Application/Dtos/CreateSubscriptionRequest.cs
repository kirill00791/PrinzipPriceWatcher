using System.ComponentModel.DataAnnotations;

namespace PrinzipPriceWatcher.Application.Dtos;

public class CreateSubscriptionRequest
{
    [Required]
    [Url]
    public string Url { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
