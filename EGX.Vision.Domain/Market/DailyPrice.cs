using EGX.Vision.Domain.Common;
using EGX.Vision.Domain.Companies;

namespace EGX.Vision.Domain.Market;

public class DailyPrice
{
    private DailyPrice()
    {
    }

    public DailyPrice(
        Guid companyId,
        DateOnly date,
        decimal open,
        decimal high,
        decimal low,
        decimal close,
        long? volume)
    {
        if (high < low)
        {
            throw new DomainException(
                "High must be greater than or equal to Low");
        }

        if (open <= 0 || high <= 0 || low <= 0 || close <= 0)
        {
            throw new DomainException(
                "Prices must be greater than zero");
        }

        if (open < low || open > high || close < low || close > high)
        {
            throw new DomainException(
                "Open and Close prices must be between Low and High");
        }

        if (volume < 0)
        {
            throw new DomainException(
                "Volume cannot be negative");
        }

        Id = Guid.NewGuid();

        CompanyId = companyId;
        Date = date;
        Open = open;
        High = high;
        Low = low;
        Close = close;
        Volume = volume;
    }

    public Guid Id
    {
        get; private set;
    }

    public Guid CompanyId
    {
        get; private set;
    }

    public Company Company { get; private set; } = default!;

    public DateOnly Date
    {
        get; private set;
    }

    public decimal Open
    {
        get; private set;
    }

    public decimal High
    {
        get; private set;
    }

    public decimal Low
    {
        get; private set;
    }

    public decimal Close
    {
        get; private set;
    }

    public long? Volume
    {
        get; private set;
    }
}
