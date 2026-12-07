using EGX.Vision.Domain.Common;
using EGX.Vision.Domain.Companies;
using System;
using System.Collections.Generic;
using System.Text;

namespace EGX.Vision.Domain.Market
{
    public class DailyPrice
    {
        private DailyPrice() { }
        public DailyPrice(int companyId, DateOnly date, decimal open, decimal high,
                          decimal low, decimal close, long volume)
        {
            if (high < low) throw new DomainException("High must be greater than or equal to Low");
            if (open <= 0 || high <= 0 || low <= 0 || close <= 0)
                throw new DomainException("Prices must be greater than zero");

            CompanyId = companyId; Date = date;
            Open = open; High = high; Low = low; Close = close; Volume = volume;
        }

        public long Id { get; private set; }
        public Company Company { get; private set; } = default!;
        public int CompanyId { get; private set; }
        public DateOnly Date { get; private set; }
        public decimal Open { get; private set; }
        public decimal High { get; private set; }
        public decimal Low { get; private set; }
        public decimal Close { get; private set; }
        public long Volume { get; private set; }
    }
}
