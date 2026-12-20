namespace Staybnb.Web.Services;

public record PriceBreakdown(int Nights, decimal Subtotal, decimal CleaningFee, decimal ServiceFee, decimal Total);

/// <summary>
/// Server-side price calculation.
/// TotalPrice = (PricePerNight x Nights) + CleaningFee + ServiceFee
/// ServiceFee is 12% of the nightly subtotal (PricePerNight x Nights).
/// </summary>
public static class BookingPricing
{
    public const decimal ServiceFeeRate = 0.12m;
    public const int MaxNights = 90;

    public static int Nights(DateTime checkIn, DateTime checkOut) => (checkOut.Date - checkIn.Date).Days;

    public static PriceBreakdown Calculate(decimal pricePerNight, int nights, decimal cleaningFee)
    {
        var subtotal = pricePerNight * nights;
        var serviceFee = Math.Round(subtotal * ServiceFeeRate, 2, MidpointRounding.AwayFromZero);
        var total = subtotal + cleaningFee + serviceFee;
        return new PriceBreakdown(nights, subtotal, cleaningFee, serviceFee, total);
    }
}
