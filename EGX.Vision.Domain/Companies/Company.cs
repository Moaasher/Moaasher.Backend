using System;
using System.Collections.Generic;
using System.Text;

namespace EGX.Vision.Domain.Companies
{
    public class Company
    {
        private Company() { }
        public Company(string symbol, string nameEn, string nameAr)
        {
            Symbol = symbol; NameEn = nameEn; NameAr = nameAr;
        }

        public int Id { get; private set; }
        public string Symbol { get; private set; } = default!;   
        public string NameEn { get; private set; } = default!;
        public string NameAr { get; private set; } = default!;
    }
}
