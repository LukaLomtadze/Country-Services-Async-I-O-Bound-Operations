using System.Net;
using System.Text.Json;

namespace CountryServices;

public class CountryService : ICountryService
{
    private const string ServiceUrl = "https://restcountries.com/v2";

    private static readonly HttpClient HttpClient = new ()
    {
        BaseAddress = new Uri(ServiceUrl + "/"),
    };

    private static readonly JsonSerializerOptions JsonOptions = new ()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly Dictionary<string, WeakReference<LocalCurrency>> currencyCountries = new ();

    public LocalCurrency GetLocalCurrencyByAlpha2Or3Code(string? alpha2Or3Code)
    {
        ValidateCode(alpha2Or3Code);
        alpha2Or3Code = alpha2Or3Code!.Trim();

        if (this.currencyCountries.TryGetValue(alpha2Or3Code, out var weakRef) &&
            weakRef.TryGetTarget(out var cached))
        {
            return cached;
        }

        using var client = new WebClient();
        string json;

        try
        {
            json = client.DownloadString($"{ServiceUrl}/alpha/{alpha2Or3Code}");
        }
        catch (WebException)
        {
            throw new ArgumentException("Invalid country code.");
        }

        var info = JsonSerializer.Deserialize<LocalCurrencyInfo>(json, JsonOptions)
                   ?? throw new ArgumentException("Invalid country data.");

        var currencyInfo = info.Currencies?.FirstOrDefault()
                           ?? throw new ArgumentException("Currency not found.");

        var result = new LocalCurrency
        {
            CountryName = info.CountryName,
            CurrencyCode = currencyInfo.Code,
            CurrencySymbol = currencyInfo.Symbol,
        };

        this.currencyCountries[alpha2Or3Code] = new WeakReference<LocalCurrency>(result);
        return result;
    }

    public async Task<LocalCurrency> GetLocalCurrencyByAlpha2Or3CodeAsync(
        string? alpha2Or3Code,
        CancellationToken token)
    {
        ValidateCode(alpha2Or3Code);
        alpha2Or3Code = alpha2Or3Code!.Trim();

        if (this.currencyCountries.TryGetValue(alpha2Or3Code, out var weakRef) &&
            weakRef.TryGetTarget(out var cached))
        {
            return cached;
        }

        var response = await HttpClient.GetAsync(
            new Uri($"alpha/{alpha2Or3Code}", UriKind.Relative),
            token);

        if (!response.IsSuccessStatusCode)
        {
            throw new ArgumentException("Invalid country code.");
        }

        var json = await response.Content.ReadAsStringAsync(token);

        var info = JsonSerializer.Deserialize<LocalCurrencyInfo>(json, JsonOptions)
                   ?? throw new ArgumentException("Invalid country data.");

        var currencyInfo = info.Currencies?.FirstOrDefault()
                           ?? throw new ArgumentException("Currency not found.");

        var result = new LocalCurrency
        {
            CountryName = info.CountryName,
            CurrencyCode = currencyInfo.Code,
            CurrencySymbol = currencyInfo.Symbol,
        };

        this.currencyCountries[alpha2Or3Code] = new WeakReference<LocalCurrency>(result);
        return result;
    }

    public Country GetCountryInfoByCapital(string? capital)
    {
        ValidateCapital(capital);
        capital = capital!.Trim();

        using var client = new WebClient();
        string json;

        try
        {
            json = client.DownloadString($"{ServiceUrl}/capital/{capital}");
        }
        catch (WebException)
        {
            throw new ArgumentException("Capital not found.");
        }

        var infos = JsonSerializer.Deserialize<List<CountryInfo>>(json, JsonOptions);

        var info = infos?.FirstOrDefault()
                   ?? throw new ArgumentException("Capital not found.");

        return new Country
        {
            Name = info.Name,
            CapitalName = info.CapitalName,
            Area = info.Area,
            Population = info.Population,
            Flag = info.Flag,
        };
    }

    public async Task<Country> GetCountryInfoByCapitalAsync(
        string? capital,
        CancellationToken token)
    {
        ValidateCapital(capital);
        capital = capital!.Trim();

        var response = await HttpClient.GetAsync(
            new Uri($"capital/{capital}", UriKind.Relative),
            token);

        if (!response.IsSuccessStatusCode)
        {
            throw new ArgumentException("Capital not found.");
        }

        var json = await response.Content.ReadAsStringAsync(token);

        var infos = JsonSerializer.Deserialize<List<CountryInfo>>(json, JsonOptions);

        var info = infos?.FirstOrDefault()
                   ?? throw new ArgumentException("Capital not found.");

        return new Country
        {
            Name = info.Name,
            CapitalName = info.CapitalName,
            Area = info.Area,
            Population = info.Population,
            Flag = info.Flag,
        };
    }

    private static void ValidateCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Country code is null or empty.");
        }

        code = code.Trim();

        if (code.Length != 2 && code.Length != 3)
        {
            throw new ArgumentException("Invalid country code.");
        }
    }

    private static void ValidateCapital(string? capital)
    {
        if (string.IsNullOrWhiteSpace(capital))
        {
            throw new ArgumentException("Capital is null or empty.");
        }
    }
}
