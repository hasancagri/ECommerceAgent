namespace Customer.Api.Domains.Countries;

// Il/eyalet — Country aggregate'inin ic child entity'si (lab StateProvince portu, 031).
public class StateProvince
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;

    private StateProvince() { }

    internal static StateProvince Create(string name) =>
        new() { Id = Guid.NewGuid(), Name = name };
}

// Ulke aggregate'i (lab Country portu, 031). Il/eyaletler child entity olarak icinde yasar.
public class Country : AggregateRoot
{
    [JsonProperty("StateProvinces")] private List<StateProvince> _stateProvinces = new();

    public string Name { get; private set; } = default!;
    public string TwoLetterIsoCode { get; private set; } = default!;
    public bool AllowsShipping { get; private set; } = true;

    /// <summary>Il/eyaletleri salt-okunur liste olarak dondurur.</summary>
    [JsonIgnore] public IReadOnlyList<StateProvince> StateProvinces => _stateProvinces.AsReadOnly();

    private Country() { }

    /// <summary>Ulke olusturur. Ad bos → Error. ISO kodu buyuk harfe cevrilir.</summary>
    public static ResultDomain<Country> Create(string name, string twoLetterIsoCode)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Country>.Error(new MessageItem { Code = CustomerResourceConstants.COUNTRY_NAME_REQUIRED });

        return ResultDomain<Country>.Ok(new Country
        {
            Name = name.Trim(),
            TwoLetterIsoCode = (twoLetterIsoCode ?? string.Empty).Trim().ToUpperInvariant()
        });
    }

    /// <summary>Il/eyalet ekler. Ad bos → Error.</summary>
    public ResultDomain AddState(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain.Error(new MessageItem { Code = CustomerResourceConstants.STATE_NAME_REQUIRED });

        _stateProvinces.Add(StateProvince.Create(name.Trim()));
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
