using Staybnb.Web.Services;
using Xunit;

namespace Staybnb.Tests;

public class BookingPricingTests
{
    [Fact]
    public void Total_is_nights_times_price_plus_cleaning_plus_service_fee()
    {
        var p = BookingPricing.Calculate(pricePerNight: 1000m, nights: 3, cleaningFee: 200m);

        Assert.Equal(3000m, p.Subtotal);
        Assert.Equal(360m, p.ServiceFee);        // 12% of 3000
        Assert.Equal(3560m, p.Total);            // 3000 + 200 + 360
    }

    [Fact]
    public void Nights_counts_whole_days_between_dates()
    {
        Assert.Equal(4, BookingPricing.Nights(new DateTime(2026, 11, 1), new DateTime(2026, 11, 5)));
    }

    [Fact]
    public void Service_fee_is_rounded_to_two_decimals()
    {
        var p = BookingPricing.Calculate(99.99m, 1, 0m);
        Assert.Equal(12.00m, p.ServiceFee);      // 11.9988 -> 12.00
    }
}
