export interface CurrencyMetadata {
	code: string;
	name: string;
	symbol: string;
	decimalPlaces: number;
	defaultRoundingIncrement: number;
	isAsean?: boolean;
}

export interface TaxPresetSeed {
	name: string;
	code: string;
	ratePercent: number;
	taxType: 'Sales' | 'Purchase' | 'Both';
	isDefault?: boolean;
}

export interface CountryMetadata {
	code: string;
	name: string;
	defaultCurrencyCode: string;
	defaultTimeZone: string;
	defaultTaxLabel: string;
	taxIdLabel: string;
	isAsean: boolean;
	taxPresets: TaxPresetSeed[];
}

export const DEFAULT_COUNTRY_CODE = 'ID';
export const DEFAULT_CURRENCY_CODE = 'IDR';

export const CURRENCIES: CurrencyMetadata[] = [
	// ASEAN Currencies (Pinned First)
	{ code: 'IDR', name: 'Indonesian Rupiah', symbol: 'Rp', decimalPlaces: 0, defaultRoundingIncrement: 1000, isAsean: true },
	{ code: 'SGD', name: 'Singapore Dollar', symbol: 'S$', decimalPlaces: 2, defaultRoundingIncrement: 1, isAsean: true },
	{ code: 'MYR', name: 'Malaysian Ringgit', symbol: 'RM', decimalPlaces: 2, defaultRoundingIncrement: 1, isAsean: true },
	{ code: 'THB', name: 'Thai Baht', symbol: '฿', decimalPlaces: 2, defaultRoundingIncrement: 1, isAsean: true },
	{ code: 'PHP', name: 'Philippine Peso', symbol: '₱', decimalPlaces: 2, defaultRoundingIncrement: 1, isAsean: true },
	{ code: 'VND', name: 'Vietnamese Dong', symbol: '₫', decimalPlaces: 0, defaultRoundingIncrement: 1000, isAsean: true },
	{ code: 'BND', name: 'Brunei Dollar', symbol: 'B$', decimalPlaces: 2, defaultRoundingIncrement: 1, isAsean: true },
	{ code: 'KHR', name: 'Cambodian Riel', symbol: '៛', decimalPlaces: 0, defaultRoundingIncrement: 100, isAsean: true },
	{ code: 'LAK', name: 'Lao Kip', symbol: '₭', decimalPlaces: 0, defaultRoundingIncrement: 1000, isAsean: true },
	{ code: 'MMK', name: 'Myanmar Kyat', symbol: 'K', decimalPlaces: 0, defaultRoundingIncrement: 100, isAsean: true },

	// Global ISO 4217 Currencies
	{ code: 'AED', name: 'UAE Dirham', symbol: 'د.إ', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'AFN', name: 'Afghan Afghani', symbol: '؋', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ALL', name: 'Albanian Lek', symbol: 'L', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'AMD', name: 'Armenian Dram', symbol: '֏', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ANG', name: 'Netherlands Antillean Guilder', symbol: 'ƒ', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'AOA', name: 'Angolan Kwanza', symbol: 'Kz', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ARS', name: 'Argentine Peso', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'AUD', name: 'Australian Dollar', symbol: 'A$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'AWG', name: 'Aruban Florin', symbol: 'ƒ', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'AZN', name: 'Azerbaijani Manat', symbol: '₼', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BAM', name: 'Bosnia-Herzegovina Convertible Mark', symbol: 'KM', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BBD', name: 'Barbadian Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BDT', name: 'Bangladeshi Taka', symbol: '৳', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BGN', name: 'Bulgarian Lev', symbol: 'лв', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BHD', name: 'Bahraini Dinar', symbol: '.د.ب', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'BIF', name: 'Burundian Franc', symbol: 'FBu', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'BMD', name: 'Bermudian Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BOB', name: 'Bolivian Boliviano', symbol: 'Bs.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BRL', name: 'Brazilian Real', symbol: 'R$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BSD', name: 'Bahamian Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BTN', name: 'Bhutanese Ngultrum', symbol: 'Nu.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BWP', name: 'Botswana Pula', symbol: 'P', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BYN', name: 'Belarusian Ruble', symbol: 'Br', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'BZD', name: 'Belize Dollar', symbol: 'BZ$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CAD', name: 'Canadian Dollar', symbol: 'CA$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CDF', name: 'Congolese Franc', symbol: 'FC', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CHF', name: 'Swiss Franc', symbol: 'CHF', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CLP', name: 'Chilean Peso', symbol: '$', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'CNY', name: 'Chinese Yuan', symbol: '¥', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'COP', name: 'Colombian Peso', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 100 },
	{ code: 'CRC', name: 'Costa Rican Colón', symbol: '₡', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CUP', name: 'Cuban Peso', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CVE', name: 'Cape Verdean Escudo', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'CZK', name: 'Czech Koruna', symbol: 'Kč', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'DJF', name: 'Djiboutian Franc', symbol: 'Fdj', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'DKK', name: 'Danish Krone', symbol: 'kr', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'DOP', name: 'Dominican Peso', symbol: 'RD$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'DZD', name: 'Algerian Dinar', symbol: 'د.ج', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'EGP', name: 'Egyptian Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ERN', name: 'Eritrean Nakfa', symbol: 'Nfk', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ETB', name: 'Ethiopian Birr', symbol: 'Br', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'EUR', name: 'Euro', symbol: '€', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'FJD', name: 'Fijian Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'FKP', name: 'Falkland Islands Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GBP', name: 'British Pound Sterling', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GEL', name: 'Georgian Lari', symbol: '₾', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GHS', name: 'Ghanaian Cedi', symbol: '₵', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GIP', name: 'Gibraltar Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GMD', name: 'Gambian Dalasi', symbol: 'D', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GNF', name: 'Guinean Franc', symbol: 'FG', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'GTQ', name: 'Guatemalan Quetzal', symbol: 'Q', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'GYD', name: 'Guyanese Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'HKD', name: 'Hong Kong Dollar', symbol: 'HK$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'HNL', name: 'Honduran Lempira', symbol: 'L', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'HTG', name: 'Haitian Gourde', symbol: 'G', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'HUF', name: 'Hungarian Forint', symbol: 'Ft', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ILS', name: 'Israeli New Shekel', symbol: '₪', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'INR', name: 'Indian Rupee', symbol: '₹', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'IQD', name: 'Iraqi Dinar', symbol: 'ع.د', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'IRR', name: 'Iranian Rial', symbol: '﷼', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ISK', name: 'Icelandic Króna', symbol: 'kr', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'JMD', name: 'Jamaican Dollar', symbol: 'J$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'JOD', name: 'Jordanian Dinar', symbol: 'د.ا', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'JPY', name: 'Japanese Yen', symbol: '¥', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'KES', name: 'Kenyan Shilling', symbol: 'KSh', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'KGS', name: 'Kyrgystani Som', symbol: 'с', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'KMF', name: 'Comorian Franc', symbol: 'CF', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'KRW', name: 'South Korean Won', symbol: '₩', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'KWD', name: 'Kuwaiti Dinar', symbol: 'د.ك', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'KYD', name: 'Cayman Islands Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'KZT', name: 'Kazakhstani Tenge', symbol: '₸', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'LBP', name: 'Lebanese Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'LKR', name: 'Sri Lankan Rupee', symbol: 'Rs', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'LRD', name: 'Liberian Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'LSL', name: 'Lesotho Loti', symbol: 'L', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'LYD', name: 'Libyan Dinar', symbol: 'ل.د', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'MAD', name: 'Moroccan Dirham', symbol: 'د.م.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MDL', name: 'Moldovan Leu', symbol: 'L', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MGA', name: 'Malagasy Ariary', symbol: 'Ar', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MKD', name: 'Macedonian Denar', symbol: 'ден', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MNT', name: 'Mongolian Tugrik', symbol: '₮', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MOP', name: 'Macanese Pataca', symbol: 'MOP$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MRU', name: 'Mauritanian Ouguiya', symbol: 'UM', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MUR', name: 'Mauritian Rupee', symbol: '₨', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MVR', name: 'Maldivian Rufiyaa', symbol: 'Rf', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MWK', name: 'Malawian Kwacha', symbol: 'MK', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MXN', name: 'Mexican Peso', symbol: 'MX$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'MZN', name: 'Mozambican Metical', symbol: 'MT', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'NAD', name: 'Namibian Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'NGN', name: 'Nigerian Naira', symbol: '₦', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'NIO', name: 'Nicaraguan Córdoba', symbol: 'C$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'NOK', name: 'Norwegian Krone', symbol: 'kr', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'NPR', name: 'Nepalese Rupee', symbol: '₨', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'NZD', name: 'New Zealand Dollar', symbol: 'NZ$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'OMR', name: 'Omani Rial', symbol: 'ر.ع.', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'PAB', name: 'Panamanian Balboa', symbol: 'B/.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'PEN', name: 'Peruvian Sol', symbol: 'S/.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'PGK', name: 'Papua New Guinean Kina', symbol: 'K', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'PKR', name: 'Pakistani Rupee', symbol: '₨', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'PLN', name: 'Polish Zloty', symbol: 'zł', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'PYG', name: 'Paraguayan Guarani', symbol: '₲', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'QAR', name: 'Qatari Rial', symbol: 'ر.ق', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'RON', name: 'Romanian Leu', symbol: 'lei', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'RSD', name: 'Serbian Dinar', symbol: 'дин.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'RUB', name: 'Russian Ruble', symbol: '₽', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'RWF', name: 'Rwandan Franc', symbol: 'FRw', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'SAR', name: 'Saudi Riyal', symbol: 'ر.س', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SBD', name: 'Solomon Islands Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SCR', name: 'Seychellois Rupee', symbol: '₨', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SDG', name: 'Sudanese Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SEK', name: 'Swedish Krona', symbol: 'kr', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SHP', name: 'Saint Helena Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SLE', name: 'Sierra Leonean Leone', symbol: 'Le', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SOS', name: 'Somali Shilling', symbol: 'S', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SRD', name: 'Surinamese Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SSP', name: 'South Sudanese Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'STN', name: 'São Tomé and Príncipe Dobra', symbol: 'Db', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SYP', name: 'Syrian Pound', symbol: '£', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'SZL', name: 'Swazi Lilangeni', symbol: 'E', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TJS', name: 'Tajikistani Somoni', symbol: 'SM', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TMT', name: 'Turkmenistani Manat', symbol: 'T', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TND', name: 'Tunisian Dinar', symbol: 'د.ت', decimalPlaces: 3, defaultRoundingIncrement: 1 },
	{ code: 'TOP', name: 'Tongan Paʻanga', symbol: 'T$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TRY', name: 'Turkish Lira', symbol: '₺', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TTD', name: 'Trinidad and Tobago Dollar', symbol: 'TT$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TWD', name: 'New Taiwan Dollar', symbol: 'NT$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'TZS', name: 'Tanzanian Shilling', symbol: 'TSh', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'UAH', name: 'Ukrainian Hryvnia', symbol: '₴', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'UGX', name: 'Ugandan Shilling', symbol: 'USh', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'USD', name: 'US Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'UYU', name: 'Uruguayan Peso', symbol: '$U', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'UZS', name: 'Uzbekistani Som', symbol: "so'm", decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'VES', name: 'Venezuelan Bolívar', symbol: 'Bs.', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'VUV', name: 'Vanuatu Vatu', symbol: 'VT', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'WST', name: 'Samoan Tala', symbol: 'WS$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'XAF', name: 'Central African CFA Franc', symbol: 'FCFA', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'XCD', name: 'East Caribbean Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'XOF', name: 'West African CFA Franc', symbol: 'CFA', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'XPF', name: 'CFP Franc', symbol: '₣', decimalPlaces: 0, defaultRoundingIncrement: 100 },
	{ code: 'YER', name: 'Yemeni Rial', symbol: '﷼', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ZAR', name: 'South African Rand', symbol: 'R', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ZMW', name: 'Zambian Kwacha', symbol: 'ZK', decimalPlaces: 2, defaultRoundingIncrement: 1 },
	{ code: 'ZWL', name: 'Zimbabwean Dollar', symbol: '$', decimalPlaces: 2, defaultRoundingIncrement: 1 }
];

export const COUNTRIES: CountryMetadata[] = [
	// ASEAN Countries (Pinned First)
	{
		code: 'ID', name: 'Indonesia', defaultCurrencyCode: 'IDR', defaultTimeZone: 'Asia/Jakarta',
		defaultTaxLabel: 'PPN', taxIdLabel: 'NPWP', isAsean: true,
		taxPresets: [
			{ name: 'PPN 11%', code: 'PPN11', ratePercent: 11, taxType: 'Both', isDefault: true },
			{ name: 'PPN 12%', code: 'PPN12', ratePercent: 12, taxType: 'Both' },
			{ name: 'PPh Final UMKM 0.5%', code: 'UMKM05', ratePercent: 0.5, taxType: 'Sales' },
			{ name: 'Tax Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'SG', name: 'Singapore', defaultCurrencyCode: 'SGD', defaultTimeZone: 'Asia/Singapore',
		defaultTaxLabel: 'GST', taxIdLabel: 'GST Reg. No.', isAsean: true,
		taxPresets: [
			{ name: 'GST 9%', code: 'GST9', ratePercent: 9, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'MY', name: 'Malaysia', defaultCurrencyCode: 'MYR', defaultTimeZone: 'Asia/Kuala_Lumpur',
		defaultTaxLabel: 'SST', taxIdLabel: 'SST Reg. No.', isAsean: true,
		taxPresets: [
			{ name: 'SST Service Tax 8%', code: 'SST8', ratePercent: 8, taxType: 'Sales', isDefault: true },
			{ name: 'SST Sales Tax 10%', code: 'SST10', ratePercent: 10, taxType: 'Both' },
			{ name: 'SST Reduced 5%', code: 'SST5', ratePercent: 5, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'TH', name: 'Thailand', defaultCurrencyCode: 'THB', defaultTimeZone: 'Asia/Bangkok',
		defaultTaxLabel: 'VAT', taxIdLabel: 'Tax ID', isAsean: true,
		taxPresets: [
			{ name: 'VAT 7%', code: 'VAT7', ratePercent: 7, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated / Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'PH', name: 'Philippines', defaultCurrencyCode: 'PHP', defaultTimeZone: 'Asia/Manila',
		defaultTaxLabel: 'VAT', taxIdLabel: 'TIN', isAsean: true,
		taxPresets: [
			{ name: 'VAT 12%', code: 'VAT12', ratePercent: 12, taxType: 'Both', isDefault: true },
			{ name: 'Non-VAT Percentage 3%', code: 'NONVAT3', ratePercent: 3, taxType: 'Sales' },
			{ name: 'VAT Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'VN', name: 'Vietnam', defaultCurrencyCode: 'VND', defaultTimeZone: 'Asia/Ho_Chi_Minh',
		defaultTaxLabel: 'VAT', taxIdLabel: 'MST / Tax Code', isAsean: true,
		taxPresets: [
			{ name: 'VAT 10%', code: 'VAT10', ratePercent: 10, taxType: 'Both', isDefault: true },
			{ name: 'VAT 8% (Reduced)', code: 'VAT8', ratePercent: 8, taxType: 'Both' },
			{ name: 'VAT 5%', code: 'VAT5', ratePercent: 5, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'BN', name: 'Brunei Darussalam', defaultCurrencyCode: 'BND', defaultTimeZone: 'Asia/Brunei',
		defaultTaxLabel: 'Tax', taxIdLabel: 'ROC / Tax ID', isAsean: true,
		taxPresets: [{ name: 'Standard (0%)', code: 'STD0', ratePercent: 0, taxType: 'Both', isDefault: true }]
	},
	{
		code: 'KH', name: 'Cambodia', defaultCurrencyCode: 'KHR', defaultTimeZone: 'Asia/Phnom_Penh',
		defaultTaxLabel: 'VAT', taxIdLabel: 'VAT TIN', isAsean: true,
		taxPresets: [
			{ name: 'VAT 10%', code: 'VAT10', ratePercent: 10, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'LA', name: 'Laos', defaultCurrencyCode: 'LAK', defaultTimeZone: 'Asia/Vientiane',
		defaultTaxLabel: 'VAT', taxIdLabel: 'TIN', isAsean: true,
		taxPresets: [
			{ name: 'VAT 10%', code: 'VAT10', ratePercent: 10, taxType: 'Both', isDefault: true },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'MM', name: 'Myanmar', defaultCurrencyCode: 'MMK', defaultTimeZone: 'Asia/Yangon',
		defaultTaxLabel: 'Commercial Tax', taxIdLabel: 'TIN', isAsean: true,
		taxPresets: [
			{ name: 'Commercial Tax 5%', code: 'CT5', ratePercent: 5, taxType: 'Both', isDefault: true },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},

	// Global Countries
	{
		code: 'AU', name: 'Australia', defaultCurrencyCode: 'AUD', defaultTimeZone: 'Australia/Sydney',
		defaultTaxLabel: 'GST', taxIdLabel: 'ABN', isAsean: false,
		taxPresets: [
			{ name: 'GST 10%', code: 'GST10', ratePercent: 10, taxType: 'Both', isDefault: true },
			{ name: 'GST-Free (0%)', code: 'GST0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'BR', name: 'Brazil', defaultCurrencyCode: 'BRL', defaultTimeZone: 'America/Sao_Paulo',
		defaultTaxLabel: 'Tax', taxIdLabel: 'CNPJ / CPF', isAsean: false,
		taxPresets: [
			{ name: 'Standard Tax 17%', code: 'TAX17', ratePercent: 17, taxType: 'Both', isDefault: true },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'CA', name: 'Canada', defaultCurrencyCode: 'CAD', defaultTimeZone: 'America/Toronto',
		defaultTaxLabel: 'GST/HST', taxIdLabel: 'BN / GST#', isAsean: false,
		taxPresets: [
			{ name: 'GST 5%', code: 'GST5', ratePercent: 5, taxType: 'Both', isDefault: true },
			{ name: 'HST 13%', code: 'HST13', ratePercent: 13, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'CH', name: 'Switzerland', defaultCurrencyCode: 'CHF', defaultTimeZone: 'Europe/Zurich',
		defaultTaxLabel: 'MWST/TVA', taxIdLabel: 'UID / VAT', isAsean: false,
		taxPresets: [
			{ name: 'Standard VAT 8.1%', code: 'VAT81', ratePercent: 8.1, taxType: 'Both', isDefault: true },
			{ name: 'Reduced VAT 2.6%', code: 'VAT26', ratePercent: 2.6, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'CN', name: 'China', defaultCurrencyCode: 'CNY', defaultTimeZone: 'Asia/Shanghai',
		defaultTaxLabel: 'VAT', taxIdLabel: 'Tax ID / USCC', isAsean: false,
		taxPresets: [
			{ name: 'VAT 13%', code: 'VAT13', ratePercent: 13, taxType: 'Both', isDefault: true },
			{ name: 'VAT 6% (Services)', code: 'VAT6', ratePercent: 6, taxType: 'Sales' },
			{ name: 'Small-Scale 3%', code: 'VAT3', ratePercent: 3, taxType: 'Sales' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'DE', name: 'Germany', defaultCurrencyCode: 'EUR', defaultTimeZone: 'Europe/Berlin',
		defaultTaxLabel: 'MwSt', taxIdLabel: 'USt-IdNr.', isAsean: false,
		taxPresets: [
			{ name: 'MwSt 19%', code: 'VAT19', ratePercent: 19, taxType: 'Both', isDefault: true },
			{ name: 'Reduced 7%', code: 'VAT7', ratePercent: 7, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'EU', name: 'European Union (General)', defaultCurrencyCode: 'EUR', defaultTimeZone: 'Europe/Brussels',
		defaultTaxLabel: 'VAT', taxIdLabel: 'VAT ID', isAsean: false,
		taxPresets: [
			{ name: 'Standard VAT 20%', code: 'VAT20', ratePercent: 20, taxType: 'Both', isDefault: true },
			{ name: 'Reduced VAT 10%', code: 'VAT10', ratePercent: 10, taxType: 'Both' },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'FR', name: 'France', defaultCurrencyCode: 'EUR', defaultTimeZone: 'Europe/Paris',
		defaultTaxLabel: 'TVA', taxIdLabel: 'Numéro TVA', isAsean: false,
		taxPresets: [
			{ name: 'TVA 20%', code: 'TVA20', ratePercent: 20, taxType: 'Both', isDefault: true },
			{ name: 'TVA 10%', code: 'TVA10', ratePercent: 10, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'GB', name: 'United Kingdom', defaultCurrencyCode: 'GBP', defaultTimeZone: 'Europe/London',
		defaultTaxLabel: 'VAT', taxIdLabel: 'VAT Reg. No.', isAsean: false,
		taxPresets: [
			{ name: 'Standard VAT 20%', code: 'VAT20', ratePercent: 20, taxType: 'Both', isDefault: true },
			{ name: 'Reduced VAT 5%', code: 'VAT5', ratePercent: 5, taxType: 'Both' },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'HK', name: 'Hong Kong', defaultCurrencyCode: 'HKD', defaultTimeZone: 'Asia/Hong_Kong',
		defaultTaxLabel: 'Tax', taxIdLabel: 'BRN', isAsean: false,
		taxPresets: [{ name: 'Tax-Free (0%)', code: 'STD0', ratePercent: 0, taxType: 'Both', isDefault: true }]
	},
	{
		code: 'IN', name: 'India', defaultCurrencyCode: 'INR', defaultTimeZone: 'Asia/Kolkata',
		defaultTaxLabel: 'GST', taxIdLabel: 'GSTIN', isAsean: false,
		taxPresets: [
			{ name: 'GST 18%', code: 'GST18', ratePercent: 18, taxType: 'Both', isDefault: true },
			{ name: 'GST 12%', code: 'GST12', ratePercent: 12, taxType: 'Both' },
			{ name: 'GST 5%', code: 'GST5', ratePercent: 5, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'JP', name: 'Japan', defaultCurrencyCode: 'JPY', defaultTimeZone: 'Asia/Tokyo',
		defaultTaxLabel: 'Consumption Tax', taxIdLabel: 'Invoice Reg. No.', isAsean: false,
		taxPresets: [
			{ name: 'Standard 10%', code: 'JCT10', ratePercent: 10, taxType: 'Both', isDefault: true },
			{ name: 'Reduced 8%', code: 'JCT8', ratePercent: 8, taxType: 'Both' },
			{ name: 'Tax-Free (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'KR', name: 'South Korea', defaultCurrencyCode: 'KRW', defaultTimeZone: 'Asia/Seoul',
		defaultTaxLabel: 'VAT', taxIdLabel: 'Business Reg. No.', isAsean: false,
		taxPresets: [
			{ name: 'VAT 10%', code: 'VAT10', ratePercent: 10, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'KW', name: 'Kuwait', defaultCurrencyCode: 'KWD', defaultTimeZone: 'Asia/Kuwait',
		defaultTaxLabel: 'Tax', taxIdLabel: 'Tax ID', isAsean: false,
		taxPresets: [{ name: 'Standard (0%)', code: 'STD0', ratePercent: 0, taxType: 'Both', isDefault: true }]
	},
	{
		code: 'MX', name: 'Mexico', defaultCurrencyCode: 'MXN', defaultTimeZone: 'America/Mexico_City',
		defaultTaxLabel: 'IVA', taxIdLabel: 'RFC', isAsean: false,
		taxPresets: [
			{ name: 'IVA 16%', code: 'IVA16', ratePercent: 16, taxType: 'Both', isDefault: true },
			{ name: 'IVA 0%', code: 'IVA0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'NL', name: 'Netherlands', defaultCurrencyCode: 'EUR', defaultTimeZone: 'Europe/Amsterdam',
		defaultTaxLabel: 'BTW', taxIdLabel: 'BTW-nummer', isAsean: false,
		taxPresets: [
			{ name: 'BTW 21%', code: 'BTW21', ratePercent: 21, taxType: 'Both', isDefault: true },
			{ name: 'BTW 9%', code: 'BTW9', ratePercent: 9, taxType: 'Both' },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'NZ', name: 'New Zealand', defaultCurrencyCode: 'NZD', defaultTimeZone: 'Pacific/Auckland',
		defaultTaxLabel: 'GST', taxIdLabel: 'GST / IRD No.', isAsean: false,
		taxPresets: [
			{ name: 'GST 15%', code: 'GST15', ratePercent: 15, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'SA', name: 'Saudi Arabia', defaultCurrencyCode: 'SAR', defaultTimeZone: 'Asia/Riyadh',
		defaultTaxLabel: 'VAT', taxIdLabel: 'VAT Registration No.', isAsean: false,
		taxPresets: [
			{ name: 'VAT 15%', code: 'VAT15', ratePercent: 15, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'TW', name: 'Taiwan', defaultCurrencyCode: 'TWD', defaultTimeZone: 'Asia/Taipei',
		defaultTaxLabel: 'VAT', taxIdLabel: 'Tax ID (統一編號)', isAsean: false,
		taxPresets: [
			{ name: 'Business Tax 5%', code: 'VAT5', ratePercent: 5, taxType: 'Both', isDefault: true },
			{ name: 'Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'AE', name: 'United Arab Emirates', defaultCurrencyCode: 'AED', defaultTimeZone: 'Asia/Dubai',
		defaultTaxLabel: 'VAT', taxIdLabel: 'TRN', isAsean: false,
		taxPresets: [
			{ name: 'VAT 5%', code: 'VAT5', ratePercent: 5, taxType: 'Both', isDefault: true },
			{ name: 'Zero-Rated (0%)', code: 'ZR0', ratePercent: 0, taxType: 'Both' }
		]
	},
	{
		code: 'US', name: 'United States', defaultCurrencyCode: 'USD', defaultTimeZone: 'America/New_York',
		defaultTaxLabel: 'Sales Tax', taxIdLabel: 'EIN / Tax ID', isAsean: false,
		taxPresets: [
			{ name: 'Sales Tax 8.25%', code: 'ST825', ratePercent: 8.25, taxType: 'Sales' },
			{ name: 'Sales Tax 6%', code: 'ST6', ratePercent: 6, taxType: 'Sales' },
			{ name: 'Tax Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both', isDefault: true }
		]
	},
	{
		code: 'OTHER', name: 'Other / International', defaultCurrencyCode: 'USD', defaultTimeZone: 'UTC',
		defaultTaxLabel: 'Tax', taxIdLabel: 'Tax ID', isAsean: false,
		taxPresets: [
			{ name: 'Standard 10%', code: 'TAX10', ratePercent: 10, taxType: 'Both' },
			{ name: 'Tax Exempt (0%)', code: 'EXEMPT', ratePercent: 0, taxType: 'Both', isDefault: true }
		]
	}
];

const CURRENCY_MAP = new Map(CURRENCIES.map((c) => [c.code, c]));
const COUNTRY_MAP = new Map(COUNTRIES.map((c) => [c.code, c]));

export function getCurrencyInfo(code?: string | null): CurrencyMetadata {
	const normalized = (code || DEFAULT_CURRENCY_CODE).trim().toUpperCase();
	return CURRENCY_MAP.get(normalized) ?? {
		code: normalized || DEFAULT_CURRENCY_CODE,
		name: normalized || DEFAULT_CURRENCY_CODE,
		symbol: normalized || DEFAULT_CURRENCY_CODE,
		decimalPlaces: 2,
		defaultRoundingIncrement: 1
	};
}

export function getCurrencyDecimals(code?: string | null): number {
	return getCurrencyInfo(code).decimalPlaces;
}

export function getCurrencySymbol(code?: string | null): string {
	return getCurrencyInfo(code).symbol;
}

export function getDefaultRoundingIncrement(code?: string | null): number {
	return getCurrencyInfo(code).defaultRoundingIncrement;
}

export function getCountryInfo(code?: string | null): CountryMetadata {
	const normalized = (code || DEFAULT_COUNTRY_CODE).trim().toUpperCase();
	return COUNTRY_MAP.get(normalized) ?? COUNTRY_MAP.get(DEFAULT_COUNTRY_CODE)!;
}
