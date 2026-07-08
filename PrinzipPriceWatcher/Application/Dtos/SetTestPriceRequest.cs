using System.ComponentModel.DataAnnotations;

namespace PrinzipPriceWatcher.Application.Dtos;

public class SetTestPriceRequest
{
    [Required]
    [Range(1, double.MaxValue)]
    public decimal Price { get; set; }
}
