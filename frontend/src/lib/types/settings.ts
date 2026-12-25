export type InventoryTaxMode = 'Percentage' | 'Multiplier';

export type ShopProfileSettings = {
	shopName: string;
	phoneNumber: string;
	whatsAppNumber: string;
	email: string;
	address: string;
	ticketPrefix: string;
	ticketDateFormat: string;
	ticketStartNumber: number;
	ticketMinDigits: number;
	currencyCode: 'IDR' | 'USD' | 'SGD' | 'EUR' | 'MYR' | 'GBP' | 'AUD' | string;
	receiptFooter: string;
	inventoryDefaultTaxPercent: number;
	inventoryDefaultTaxMode?: InventoryTaxMode;
	inventoryRoundingIncrement: number;
	inventoryDefaultUnit: string;
	inventoryAllowDecimalQuantity: boolean;
	inventoryAutoCreateCategoryOnImport: boolean;
	requirePhotoEvidenceOnIntake: boolean;
	showPhotoEvidenceOnPublicTracking: boolean;
	requireApprovalEstimate: boolean;
	allowUnpaidPickupOverride: boolean;
	operationalOpenTime?: string;
	operationalCloseTime?: string;
	operationalRequiredWorkingDaysPerWeek?: number;
	operationalRequiredWorkingDaysPerMonth?: number;
	operationalDefaultBreakMinutes?: number;
	operationalTimeZone?: string;
	countryCode?: string;
	taxEnabled?: boolean;
	taxLabel?: string;
	taxRegistrationNumber?: string;
	defaultTaxCalculationMode?: 'Exclusive' | 'Inclusive' | string;
	defaultSalesTaxRateId?: number | null;
	defaultPurchaseTaxRateId?: number | null;
	logoUrl?: string | null;
	updatedAt?: string | null;
	maskPhoneCountryCode?: boolean;
	maskWhatsAppCountryCode?: boolean;
};

export type ReceiptPaperFormat =
	| 'a4_half'
	| 'dotmatrix_full'
	| 'dotmatrix_prs'
	| 'thermal'
	| 'thermal_58';

export const RECEIPT_PAPER_FORMATS: readonly ReceiptPaperFormat[] = [
	'a4_half',
	'dotmatrix_full',
	'dotmatrix_prs',
	'thermal',
	'thermal_58'
] as const;

export const RECEIPT_PAPER_FORMAT_META: readonly {
	id: ReceiptPaperFormat;
	labelKey: string;
	dimKey: string;
	icon: string;
}[] = [
	{
		id: 'a4_half',
		labelKey: 'settings.receiptPaperA4',
		dimKey: 'settings.receiptPaperDimA4Half',
		icon: 'description'
	},
	{
		id: 'dotmatrix_full',
		labelKey: 'settings.receiptPaperDotMatrixFull',
		dimKey: 'settings.receiptPaperDimDotMatrixFull',
		icon: 'feed'
	},
	{
		id: 'dotmatrix_prs',
		labelKey: 'settings.receiptPaperDotMatrixPrs',
		dimKey: 'settings.receiptPaperDimDotMatrixPrs',
		icon: 'splitscreen'
	},
	{
		id: 'thermal',
		labelKey: 'settings.receiptPaperThermal',
		dimKey: 'settings.receiptPaperDimThermal',
		icon: 'receipt_long'
	},
	{
		id: 'thermal_58',
		labelKey: 'settings.receiptPaperThermal58',
		dimKey: 'settings.receiptPaperDimThermal58',
		icon: 'receipt'
	}
] as const;

export function normalizeReceiptPaperFormat(value?: string | null): ReceiptPaperFormat {
	if (!value) return 'a4_half';
	const normalized = value.trim().toLowerCase();
	if (normalized === 'a4' || normalized === 'a5' || normalized === 'a4_half') return 'a4_half';
	if (normalized === 'thermal80mm' || normalized === 'thermal') return 'thermal';
	if (normalized === 'thermal58mm' || normalized === 'thermal_58') return 'thermal_58';
	if (normalized === 'dotmatrix_full') return 'dotmatrix_full';
	if (normalized === 'dotmatrix_prs') return 'dotmatrix_prs';
	return 'a4_half';
}

export type PrintTemplateSettings = {
	termsAndConditions: string;
	showPhysicalCondition: boolean;
	showAccessories: boolean;
	showPhotoNotes: boolean;
	showQrCode: boolean;
	showPhoneNumber: boolean;
	showPaymentSummary: boolean;
	showPaymentQrCode?: boolean;
	defaultPaperFormat?: ReceiptPaperFormat | string;
	showTaxBreakdown?: boolean;
	showTaxRegistrationNumber?: boolean;
};
