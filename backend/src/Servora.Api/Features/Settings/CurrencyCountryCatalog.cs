using System.Globalization;
using Servora.Api.Features.Finance;

namespace Servora.Api.Features.Settings;

public sealed record CurrencyMetadata(
    string Code,
    string Name,
    string Symbol,
    int DecimalPlaces,
    decimal DefaultRoundingIncrement,
    bool IsAsean = false);

public sealed record TaxPresetSeed(
    string Name,
    string Code,
    decimal RatePercent,
    TaxRateScope TaxType,
    bool IsDefault = false);

public sealed record CountryMetadata(
    string Code,
    string Name,
    string DefaultCurrencyCode,
    string DefaultTimeZone,
    string DefaultTaxLabel,
    string TaxIdLabel,
    bool IsAsean,
    TaxPresetSeed[] TaxPresets);

public static class CurrencyCountryCatalog
{
    public const string DefaultCountryCode = "ID";
    public const string DefaultCurrencyCode = "IDR";

    private static readonly CurrencyMetadata[] RawCurrencies =
    [
        // ASEAN Currencies (Pinned First)
        new("IDR", "Indonesian Rupiah", "Rp", 0, 1000m, true),
        new("SGD", "Singapore Dollar", "S$", 2, 1m, true),
        new("MYR", "Malaysian Ringgit", "RM", 2, 1m, true),
        new("THB", "Thai Baht", "฿", 2, 1m, true),
        new("PHP", "Philippine Peso", "₱", 2, 1m, true),
        new("VND", "Vietnamese Dong", "₫", 0, 1000m, true),
        new("BND", "Brunei Dollar", "B$", 2, 1m, true),
        new("KHR", "Cambodian Riel", "៛", 0, 100m, true),
        new("LAK", "Lao Kip", "₭", 0, 1000m, true),
        new("MMK", "Myanmar Kyat", "K", 0, 100m, true),

        // Global ISO 4217 Currencies
        new("AED", "UAE Dirham", "د.إ", 2, 1m),
        new("AFN", "Afghan Afghani", "؋", 2, 1m),
        new("ALL", "Albanian Lek", "L", 2, 1m),
        new("AMD", "Armenian Dram", "֏", 2, 1m),
        new("ANG", "Netherlands Antillean Guilder", "ƒ", 2, 1m),
        new("AOA", "Angolan Kwanza", "Kz", 2, 1m),
        new("ARS", "Argentine Peso", "$", 2, 1m),
        new("AUD", "Australian Dollar", "A$", 2, 1m),
        new("AWG", "Aruban Florin", "ƒ", 2, 1m),
        new("AZN", "Azerbaijani Manat", "₼", 2, 1m),
        new("BAM", "Bosnia-Herzegovina Convertible Mark", "KM", 2, 1m),
        new("BBD", "Barbadian Dollar", "$", 2, 1m),
        new("BDT", "Bangladeshi Taka", "৳", 2, 1m),
        new("BGN", "Bulgarian Lev", "лв", 2, 1m),
        new("BHD", "Bahraini Dinar", ".د.ب", 3, 1m),
        new("BIF", "Burundian Franc", "FBu", 0, 100m),
        new("BMD", "Bermudian Dollar", "$", 2, 1m),
        new("BOB", "Bolivian Boliviano", "Bs.", 2, 1m),
        new("BRL", "Brazilian Real", "R$", 2, 1m),
        new("BSD", "Bahamian Dollar", "$", 2, 1m),
        new("BTN", "Bhutanese Ngultrum", "Nu.", 2, 1m),
        new("BWP", "Botswana Pula", "P", 2, 1m),
        new("BYN", "Belarusian Ruble", "Br", 2, 1m),
        new("BZD", "Belize Dollar", "BZ$", 2, 1m),
        new("CAD", "Canadian Dollar", "CA$", 2, 1m),
        new("CDF", "Congolese Franc", "FC", 2, 1m),
        new("CHF", "Swiss Franc", "CHF", 2, 1m),
        new("CLP", "Chilean Peso", "$", 0, 100m),
        new("CNY", "Chinese Yuan", "¥", 2, 1m),
        new("COP", "Colombian Peso", "$", 2, 100m),
        new("CRC", "Costa Rican Colón", "₡", 2, 1m),
        new("CUP", "Cuban Peso", "$", 2, 1m),
        new("CVE", "Cape Verdean Escudo", "$", 2, 1m),
        new("CZK", "Czech Koruna", "Kč", 2, 1m),
        new("DJF", "Djiboutian Franc", "Fdj", 0, 100m),
        new("DKK", "Danish Krone", "kr", 2, 1m),
        new("DOP", "Dominican Peso", "RD$", 2, 1m),
        new("DZD", "Algerian Dinar", "د.ج", 2, 1m),
        new("EGP", "Egyptian Pound", "£", 2, 1m),
        new("ERN", "Eritrean Nakfa", "Nfk", 2, 1m),
        new("ETB", "Ethiopian Birr", "Br", 2, 1m),
        new("EUR", "Euro", "€", 2, 1m),
        new("FJD", "Fijian Dollar", "$", 2, 1m),
        new("FKP", "Falkland Islands Pound", "£", 2, 1m),
        new("GBP", "British Pound Sterling", "£", 2, 1m),
        new("GEL", "Georgian Lari", "₾", 2, 1m),
        new("GHS", "Ghanaian Cedi", "₵", 2, 1m),
        new("GIP", "Gibraltar Pound", "£", 2, 1m),
        new("GMD", "Gambian Dalasi", "D", 2, 1m),
        new("GNF", "Guinean Franc", "FG", 0, 100m),
        new("GTQ", "Guatemalan Quetzal", "Q", 2, 1m),
        new("GYD", "Guyanese Dollar", "$", 2, 1m),
        new("HKD", "Hong Kong Dollar", "HK$", 2, 1m),
        new("HNL", "Honduran Lempira", "L", 2, 1m),
        new("HTG", "Haitian Gourde", "G", 2, 1m),
        new("HUF", "Hungarian Forint", "Ft", 2, 1m),
        new("ILS", "Israeli New Shekel", "₪", 2, 1m),
        new("INR", "Indian Rupee", "₹", 2, 1m),
        new("IQD", "Iraqi Dinar", "ع.د", 3, 1m),
        new("IRR", "Iranian Rial", "﷼", 2, 1m),
        new("ISK", "Icelandic Króna", "kr", 0, 100m),
        new("JMD", "Jamaican Dollar", "J$", 2, 1m),
        new("JOD", "Jordanian Dinar", "د.ا", 3, 1m),
        new("JPY", "Japanese Yen", "¥", 0, 100m),
        new("KES", "Kenyan Shilling", "KSh", 2, 1m),
        new("KGS", "Kyrgystani Som", "с", 2, 1m),
        new("KMF", "Comorian Franc", "CF", 0, 100m),
        new("KRW", "South Korean Won", "₩", 0, 100m),
        new("KWD", "Kuwaiti Dinar", "د.ك", 3, 1m),
        new("KYD", "Cayman Islands Dollar", "$", 2, 1m),
        new("KZT", "Kazakhstani Tenge", "₸", 2, 1m),
        new("LBP", "Lebanese Pound", "£", 2, 1m),
        new("LKR", "Sri Lankan Rupee", "Rs", 2, 1m),
        new("LRD", "Liberian Dollar", "$", 2, 1m),
        new("LSL", "Lesotho Loti", "L", 2, 1m),
        new("LYD", "Libyan Dinar", "ل.د", 3, 1m),
        new("MAD", "Moroccan Dirham", "د.م.", 2, 1m),
        new("MDL", "Moldovan Leu", "L", 2, 1m),
        new("MGA", "Malagasy Ariary", "Ar", 2, 1m),
        new("MKD", "Macedonian Denar", "ден", 2, 1m),
        new("MNT", "Mongolian Tugrik", "₮", 2, 1m),
        new("MOP", "Macanese Pataca", "MOP$", 2, 1m),
        new("MRU", "Mauritanian Ouguiya", "UM", 2, 1m),
        new("MUR", "Mauritian Rupee", "₨", 2, 1m),
        new("MVR", "Maldivian Rufiyaa", "Rf", 2, 1m),
        new("MWK", "Malawian Kwacha", "MK", 2, 1m),
        new("MXN", "Mexican Peso", "MX$", 2, 1m),
        new("MZN", "Mozambican Metical", "MT", 2, 1m),
        new("NAD", "Namibian Dollar", "$", 2, 1m),
        new("NGN", "Nigerian Naira", "₦", 2, 1m),
        new("NIO", "Nicaraguan Córdoba", "C$", 2, 1m),
        new("NOK", "Norwegian Krone", "kr", 2, 1m),
        new("NPR", "Nepalese Rupee", "₨", 2, 1m),
        new("NZD", "New Zealand Dollar", "NZ$", 2, 1m),
        new("OMR", "Omani Rial", "ر.ع.", 3, 1m),
        new("PAB", "Panamanian Balboa", "B/.", 2, 1m),
        new("PEN", "Peruvian Sol", "S/.", 2, 1m),
        new("PGK", "Papua New Guinean Kina", "K", 2, 1m),
        new("PKR", "Pakistani Rupee", "₨", 2, 1m),
        new("PLN", "Polish Zloty", "zł", 2, 1m),
        new("PYG", "Paraguayan Guarani", "₲", 0, 100m),
        new("QAR", "Qatari Rial", "ر.ق", 2, 1m),
        new("RON", "Romanian Leu", "lei", 2, 1m),
        new("RSD", "Serbian Dinar", "дин.", 2, 1m),
        new("RUB", "Russian Ruble", "₽", 2, 1m),
        new("RWF", "Rwandan Franc", "FRw", 0, 100m),
        new("SAR", "Saudi Riyal", "ر.س", 2, 1m),
        new("SBD", "Solomon Islands Dollar", "$", 2, 1m),
        new("SCR", "Seychellois Rupee", "₨", 2, 1m),
        new("SDG", "Sudanese Pound", "£", 2, 1m),
        new("SEK", "Swedish Krona", "kr", 2, 1m),
        new("SHP", "Saint Helena Pound", "£", 2, 1m),
        new("SLE", "Sierra Leonean Leone", "Le", 2, 1m),
        new("SOS", "Somali Shilling", "S", 2, 1m),
        new("SRD", "Surinamese Dollar", "$", 2, 1m),
        new("SSP", "South Sudanese Pound", "£", 2, 1m),
        new("STN", "São Tomé and Príncipe Dobra", "Db", 2, 1m),
        new("SYP", "Syrian Pound", "£", 2, 1m),
        new("SZL", "Swazi Lilangeni", "E", 2, 1m),
        new("TJS", "Tajikistani Somoni", "SM", 2, 1m),
        new("TMT", "Turkmenistani Manat", "T", 2, 1m),
        new("TND", "Tunisian Dinar", "د.ت", 3, 1m),
        new("TOP", "Tongan Paʻanga", "T$", 2, 1m),
        new("TRY", "Turkish Lira", "₺", 2, 1m),
        new("TTD", "Trinidad and Tobago Dollar", "TT$", 2, 1m),
        new("TWD", "New Taiwan Dollar", "NT$", 2, 1m),
        new("TZS", "Tanzanian Shilling", "TSh", 2, 1m),
        new("UAH", "Ukrainian Hryvnia", "₴", 2, 1m),
        new("UGX", "Ugandan Shilling", "USh", 0, 100m),
        new("USD", "US Dollar", "$", 2, 1m),
        new("UYU", "Uruguayan Peso", "$U", 2, 1m),
        new("UZS", "Uzbekistani Som", "so'm", 2, 1m),
        new("VES", "Venezuelan Bolívar", "Bs.", 2, 1m),
        new("VUV", "Vanuatu Vatu", "VT", 0, 100m),
        new("WST", "Samoan Tala", "WS$", 2, 1m),
        new("XAF", "Central African CFA Franc", "FCFA", 0, 100m),
        new("XCD", "East Caribbean Dollar", "$", 2, 1m),
        new("XOF", "West African CFA Franc", "CFA", 0, 100m),
        new("XPF", "CFP Franc", "₣", 0, 100m),
        new("YER", "Yemeni Rial", "﷼", 2, 1m),
        new("ZAR", "South African Rand", "R", 2, 1m),
        new("ZMW", "Zambian Kwacha", "ZK", 2, 1m),
        new("ZWL", "Zimbabwean Dollar", "$", 2, 1m)
    ];

    private static readonly CountryMetadata[] RawCountries =
    [
        // ASEAN Countries (Pinned First)
        new("ID", "Indonesia", "IDR", "Asia/Jakarta", "PPN", "NPWP", true,
        [
            new("PPN 11%", "PPN11", 11m, TaxRateScope.Both, true),
            new("PPN 12%", "PPN12", 12m, TaxRateScope.Both, false),
            new("PPh Final UMKM 0.5%", "UMKM05", 0.5m, TaxRateScope.Sales, false),
            new("Tax Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("SG", "Singapore", "SGD", "Asia/Singapore", "GST", "GST Reg. No.", true,
        [
            new("GST 9%", "GST9", 9m, TaxRateScope.Both, true),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("MY", "Malaysia", "MYR", "Asia/Kuala_Lumpur", "SST", "SST Reg. No.", true,
        [
            new("SST Service Tax 8%", "SST8", 8m, TaxRateScope.Sales, true),
            new("SST Sales Tax 10%", "SST10", 10m, TaxRateScope.Both, false),
            new("SST Reduced 5%", "SST5", 5m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("TH", "Thailand", "THB", "Asia/Bangkok", "VAT", "Tax ID", true,
        [
            new("VAT 7%", "VAT7", 7m, TaxRateScope.Both, true),
            new("Zero-Rated / Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("PH", "Philippines", "PHP", "Asia/Manila", "VAT", "TIN", true,
        [
            new("VAT 12%", "VAT12", 12m, TaxRateScope.Both, true),
            new("Non-VAT Percentage 3%", "NONVAT3", 3m, TaxRateScope.Sales, false),
            new("VAT Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("VN", "Vietnam", "VND", "Asia/Ho_Chi_Minh", "VAT", "MST / Tax Code", true,
        [
            new("VAT 10%", "VAT10", 10m, TaxRateScope.Both, true),
            new("VAT 8% (Reduced)", "VAT8", 8m, TaxRateScope.Both, false),
            new("VAT 5%", "VAT5", 5m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("BN", "Brunei Darussalam", "BND", "Asia/Brunei", "Tax", "ROC / Tax ID", true,
        [
            new("Standard (0%)", "STD0", 0m, TaxRateScope.Both, true)
        ]),
        new("KH", "Cambodia", "KHR", "Asia/Phnom_Penh", "VAT", "VAT TIN", true,
        [
            new("VAT 10%", "VAT10", 10m, TaxRateScope.Both, true),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("LA", "Laos", "LAK", "Asia/Vientiane", "VAT", "TIN", true,
        [
            new("VAT 10%", "VAT10", 10m, TaxRateScope.Both, true),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("MM", "Myanmar", "MMK", "Asia/Yangon", "Commercial Tax", "TIN", true,
        [
            new("Commercial Tax 5%", "CT5", 5m, TaxRateScope.Both, true),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),

        // Global Countries (Alphabetical)
        new("AU", "Australia", "AUD", "Australia/Sydney", "GST", "ABN", false,
        [
            new("GST 10%", "GST10", 10m, TaxRateScope.Both, true),
            new("GST-Free (0%)", "GST0", 0m, TaxRateScope.Both, false)
        ]),
        new("BR", "Brazil", "BRL", "America/Sao_Paulo", "Tax", "CNPJ / CPF", false,
        [
            new("Standard Tax 17%", "TAX17", 17m, TaxRateScope.Both, true),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("CA", "Canada", "CAD", "America/Toronto", "GST/HST", "BN / GST#", false,
        [
            new("GST 5%", "GST5", 5m, TaxRateScope.Both, true),
            new("HST 13%", "HST13", 13m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("CH", "Switzerland", "CHF", "Europe/Zurich", "MWST/TVA", "UID / VAT", false,
        [
            new("Standard VAT 8.1%", "VAT81", 8.1m, TaxRateScope.Both, true),
            new("Reduced VAT 2.6%", "VAT26", 2.6m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("CN", "China", "CNY", "Asia/Shanghai", "VAT", "Tax ID / USCC", false,
        [
            new("VAT 13%", "VAT13", 13m, TaxRateScope.Both, true),
            new("VAT 6% (Services)", "VAT6", 6m, TaxRateScope.Sales, false),
            new("Small-Scale 3%", "VAT3", 3m, TaxRateScope.Sales, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("DE", "Germany", "EUR", "Europe/Berlin", "MwSt", "USt-IdNr.", false,
        [
            new("MwSt 19%", "VAT19", 19m, TaxRateScope.Both, true),
            new("Reduced 7%", "VAT7", 7m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("EU", "European Union (General)", "EUR", "Europe/Brussels", "VAT", "VAT ID", false,
        [
            new("Standard VAT 20%", "VAT20", 20m, TaxRateScope.Both, true),
            new("Reduced VAT 10%", "VAT10", 10m, TaxRateScope.Both, false),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("FR", "France", "EUR", "Europe/Paris", "TVA", "Numéro TVA", false,
        [
            new("TVA 20%", "TVA20", 20m, TaxRateScope.Both, true),
            new("TVA 10%", "TVA10", 10m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("GB", "United Kingdom", "GBP", "Europe/London", "VAT", "VAT Reg. No.", false,
        [
            new("Standard VAT 20%", "VAT20", 20m, TaxRateScope.Both, true),
            new("Reduced VAT 5%", "VAT5", 5m, TaxRateScope.Both, false),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("HK", "Hong Kong", "HKD", "Asia/Hong_Kong", "Tax", "BRN", false,
        [
            new("Tax-Free (0%)", "STD0", 0m, TaxRateScope.Both, true)
        ]),
        new("IN", "India", "INR", "Asia/Kolkata", "GST", "GSTIN", false,
        [
            new("GST 18%", "GST18", 18m, TaxRateScope.Both, true),
            new("GST 12%", "GST12", 12m, TaxRateScope.Both, false),
            new("GST 5%", "GST5", 5m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("JP", "Japan", "JPY", "Asia/Tokyo", "Consumption Tax", "Invoice Reg. No.", false,
        [
            new("Standard 10%", "JCT10", 10m, TaxRateScope.Both, true),
            new("Reduced 8%", "JCT8", 8m, TaxRateScope.Both, false),
            new("Tax-Free (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("KR", "South Korea", "KRW", "Asia/Seoul", "VAT", "Business Reg. No.", false,
        [
            new("VAT 10%", "VAT10", 10m, TaxRateScope.Both, true),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("KW", "Kuwait", "KWD", "Asia/Kuwait", "Tax", "Tax ID", false,
        [
            new("Standard (0%)", "STD0", 0m, TaxRateScope.Both, true)
        ]),
        new("MX", "Mexico", "MXN", "America/Mexico_City", "IVA", "RFC", false,
        [
            new("IVA 16%", "IVA16", 16m, TaxRateScope.Both, true),
            new("IVA 0%", "IVA0", 0m, TaxRateScope.Both, false)
        ]),
        new("NL", "Netherlands", "EUR", "Europe/Amsterdam", "BTW", "BTW-nummer", false,
        [
            new("BTW 21%", "BTW21", 21m, TaxRateScope.Both, true),
            new("BTW 9%", "BTW9", 9m, TaxRateScope.Both, false),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("NZ", "New Zealand", "NZD", "Pacific/Auckland", "GST", "GST / IRD No.", false,
        [
            new("GST 15%", "GST15", 15m, TaxRateScope.Both, true),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("SA", "Saudi Arabia", "SAR", "Asia/Riyadh", "VAT", "VAT Registration No.", false,
        [
            new("VAT 15%", "VAT15", 15m, TaxRateScope.Both, true),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("TW", "Taiwan", "TWD", "Asia/Taipei", "VAT", "Tax ID (統一編號)", false,
        [
            new("Business Tax 5%", "VAT5", 5m, TaxRateScope.Both, true),
            new("Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, false)
        ]),
        new("AE", "United Arab Emirates", "AED", "Asia/Dubai", "VAT", "TRN", false,
        [
            new("VAT 5%", "VAT5", 5m, TaxRateScope.Both, true),
            new("Zero-Rated (0%)", "ZR0", 0m, TaxRateScope.Both, false)
        ]),
        new("US", "United States", "USD", "America/New_York", "Sales Tax", "EIN / Tax ID", false,
        [
            new("Sales Tax 8.25%", "ST825", 8.25m, TaxRateScope.Sales, false),
            new("Sales Tax 6%", "ST6", 6m, TaxRateScope.Sales, false),
            new("Tax Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, true)
        ]),
        new("OTHER", "Other / International", "USD", "UTC", "Tax", "Tax ID", false,
        [
            new("Standard 10%", "TAX10", 10m, TaxRateScope.Both, false),
            new("Tax Exempt (0%)", "EXEMPT", 0m, TaxRateScope.Both, true)
        ])
    ];

    private static readonly Dictionary<string, CurrencyMetadata> CurrencyLookup =
        RawCurrencies.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, CountryMetadata> CountryLookup =
        RawCountries.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<CurrencyMetadata> Currencies => RawCurrencies;
    public static IReadOnlyList<CountryMetadata> Countries => RawCountries;

    public static bool IsSupportedCurrency(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        return CurrencyLookup.ContainsKey(code.Trim());
    }

    public static CurrencyMetadata GetCurrency(string? code)
    {
        if (!string.IsNullOrWhiteSpace(code) && CurrencyLookup.TryGetValue(code.Trim(), out var meta))
        {
            return meta;
        }
        return CurrencyLookup[DefaultCurrencyCode];
    }

    public static int GetDecimalPlaces(string? code) => GetCurrency(code).DecimalPlaces;

    public static decimal GetDefaultRoundingIncrement(string? code) => GetCurrency(code).DefaultRoundingIncrement;

    /// <summary>
    /// Currency/country-driven workspace settings applied at setup, so a new workspace starts with
    /// defaults that match its locale instead of the static (IDR-tuned) ones in <see cref="ShopProfileSettingKeys.Defaults"/>.
    /// </summary>
    public static IReadOnlyDictionary<string, string> GetSetupSettingDefaults(string? countryCode, string? currencyCode)
    {
        var defaultTax = GetCountry(countryCode).TaxPresets.FirstOrDefault(p => p.IsDefault)?.RatePercent ?? 0m;

        return new Dictionary<string, string>
        {
            [ShopProfileSettingKeys.InventoryRoundingIncrement] = GetDefaultRoundingIncrement(currencyCode).ToString(CultureInfo.InvariantCulture),
            [ShopProfileSettingKeys.InventoryDefaultTaxPercent] = defaultTax.ToString(CultureInfo.InvariantCulture)
        };
    }

    public static bool IsSupportedCountry(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        return CountryLookup.ContainsKey(code.Trim());
    }

    public static CountryMetadata GetCountry(string? code)
    {
        if (!string.IsNullOrWhiteSpace(code) && CountryLookup.TryGetValue(code.Trim(), out var meta))
        {
            return meta;
        }
        return CountryLookup[DefaultCountryCode];
    }

    public static string GetExcelCurrencyFormat(string? code)
    {
        var meta = GetCurrency(code);
        var escapedSymbol = meta.Symbol.Replace("\"", "\\\"");
        return meta.DecimalPlaces switch
        {
            0 => $"\"{escapedSymbol} \"#,##0;-\"{escapedSymbol} \"#,##0;\"{escapedSymbol} \"0",
            3 => $"\"{escapedSymbol} \"#,##0.000;-\"{escapedSymbol} \"#,##0.000;\"{escapedSymbol} \"0.000",
            _ => $"\"{escapedSymbol} \"#,##0.00;-\"{escapedSymbol} \"#,##0.00;\"{escapedSymbol} \"0.00"
        };
    }
}
