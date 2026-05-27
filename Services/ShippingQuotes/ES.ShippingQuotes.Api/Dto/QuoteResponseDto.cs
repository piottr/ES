namespace ES.ShippingQuotes.Api.Dto;

public class QuoteResponseDto
{
    public string Country { get; set; }

    public int WeightGrams { get; set; }

    public string Service { get; set; }

    public decimal GrossAmount { get; set; }

    public string Currency { get; set; }
}
