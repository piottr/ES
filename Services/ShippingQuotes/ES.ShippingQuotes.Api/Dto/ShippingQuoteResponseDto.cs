namespace ES.ShippingQuotes.Api.Dto;

public class ShippingQuoteResponseDto
{
    public string Country { get; set; } = null!;

    public int WeightGrams { get; set; }

    public string Service { get; set; } = null!;

    public decimal GrossAmount { get; set; }

    public string Currency { get; set; } = null!;

    public string Source { get; set; } = null!;
}
