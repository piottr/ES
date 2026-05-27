namespace ES.ShippingQuotes.Api.Dto;

public class PartnerQuoteResponseDto
{
    public string Country { get; set; } = null!;

    public int WeightGrams { get; set; }

    public string Service { get; set; } = null!;

    public decimal GrossAmount { get; set; }

    public string Currency { get; set; } = null!;
}
