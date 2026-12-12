namespace EGX.Vision.Domain.Companies;

public class Company
{
    private Company()
    {
    }

    public Company(
        string symbol,
        string nameEn,
        string nameAr)
    {
        Id = Guid.NewGuid();

        Symbol = symbol;
        NameEn = nameEn;
        NameAr = nameAr;
    }

    public Guid Id
    {
        get; private set;
    }

    public string Symbol { get; private set; } = default!;

    public string NameEn { get; private set; } = default!;

    public string NameAr { get; private set; } = default!;
}
