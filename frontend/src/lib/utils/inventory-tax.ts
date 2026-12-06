import type { InventoryTaxMode } from '$lib/types/settings';
import { getCountryInfo, getCurrencyDecimals, type TaxPresetSeed } from '$lib/utils/currency';

export type TaxPreset = {
	id: string;
	percent: number;
	labelKey: string;
	fallbackLabel?: string;
};

export const INDONESIAN_TAX_PRESETS: TaxPreset[] = [
	{ id: 'pkp', percent: 11, labelKey: 'inventory.taxPreset.pkp' },
	{ id: 'umkm', percent: 0.5, labelKey: 'inventory.taxPreset.umkm' },
	{ id: 'nonPkp', percent: 0, labelKey: 'inventory.taxPreset.nonPkp' }
];

export const INTERNATIONAL_TAX_PRESETS: TaxPreset[] = [
	{ id: 'exempt', percent: 0, labelKey: 'inventory.taxPreset.exempt' },
	{ id: 'rate5', percent: 5, labelKey: 'inventory.taxPreset.rate5' },
	{ id: 'rate10', percent: 10, labelKey: 'inventory.taxPreset.rate10' },
	{ id: 'rate15', percent: 15, labelKey: 'inventory.taxPreset.rate15' },
	{ id: 'rate20', percent: 20, labelKey: 'inventory.taxPreset.rate20' }
];

export function getTaxPresets(currencyCode: string | null | undefined): TaxPreset[] {
	return currencyCode === 'IDR' ? INDONESIAN_TAX_PRESETS : INTERNATIONAL_TAX_PRESETS;
}

export function getCountryTaxPresets(countryCode: string | null | undefined): TaxPresetSeed[] {
	return getCountryInfo(countryCode).taxPresets;
}

export function roundMoney(value: number, currencyCode?: string | null): number {
	const dp = getCurrencyDecimals(currencyCode);
	const factor = Math.pow(10, dp);
	return Math.round((value + Number.EPSILON) * factor) / factor;
}

export interface TaxLineInput {
	lineTotal: number;
	isTaxExempt?: boolean;
}

export interface DocumentTaxSummary {
	subtotalAmount: number;
	discountAmount: number;
	shippingAmount: number;
	taxableBaseAmount: number;
	taxAmount: number;
	netAmount: number;
	grandTotal: number;
}

export function calculateDocumentTax(
	lines: TaxLineInput[],
	discountAmount: number,
	shippingAmount: number,
	taxRatePercent: number,
	taxMode: 'Exclusive' | 'Inclusive' | string,
	currencyCode?: string | null
): DocumentTaxSummary {
	const subtotal = roundMoney(lines.reduce((sum, l) => sum + Math.max(0, l.lineTotal || 0), 0), currencyCode);
	const discount = roundMoney(Math.max(0, Math.min(discountAmount || 0, subtotal)), currencyCode);
	const shipping = roundMoney(Math.max(0, shippingAmount || 0), currencyCode);
	const safeRate = Math.max(0, taxRatePercent || 0);

	const taxableLineSum = lines
		.filter((l) => !l.isTaxExempt)
		.reduce((sum, l) => sum + Math.max(0, l.lineTotal || 0), 0);
	const exemptLineSum = lines
		.filter((l) => Boolean(l.isTaxExempt))
		.reduce((sum, l) => sum + Math.max(0, l.lineTotal || 0), 0);

	const totalLineSum = taxableLineSum + exemptLineSum;
	const taxableDiscount = totalLineSum > 0 ? roundMoney((discount * taxableLineSum) / totalLineSum, currencyCode) : 0;
	const exemptDiscount = roundMoney(discount - taxableDiscount, currencyCode);

	const taxableAfterDiscount = Math.max(0, roundMoney(taxableLineSum - taxableDiscount + shipping, currencyCode));
	const exemptAfterDiscount = Math.max(0, roundMoney(exemptLineSum - exemptDiscount, currencyCode));

	if (safeRate <= 0 || taxableAfterDiscount <= 0) {
		const grandTotal = roundMoney(taxableAfterDiscount + exemptAfterDiscount, currencyCode);
		return {
			subtotalAmount: subtotal,
			discountAmount: discount,
			shippingAmount: shipping,
			taxableBaseAmount: 0,
			taxAmount: 0,
			netAmount: grandTotal,
			grandTotal
		};
	}

	if (taxMode === 'Inclusive') {
		const taxAmount = roundMoney(taxableAfterDiscount * (safeRate / (100 + safeRate)), currencyCode);
		const taxableNet = roundMoney(taxableAfterDiscount - taxAmount, currencyCode);
		const grandTotal = roundMoney(taxableAfterDiscount + exemptAfterDiscount, currencyCode);
		const netAmount = roundMoney(taxableNet + exemptAfterDiscount, currencyCode);
		return {
			subtotalAmount: subtotal,
			discountAmount: discount,
			shippingAmount: shipping,
			taxableBaseAmount: taxableNet,
			taxAmount,
			netAmount,
			grandTotal
		};
	}

	const taxAmount = roundMoney((taxableAfterDiscount * safeRate) / 100, currencyCode);
	const netAmount = roundMoney(taxableAfterDiscount + exemptAfterDiscount, currencyCode);
	const grandTotal = roundMoney(netAmount + taxAmount, currencyCode);
	return {
		subtotalAmount: subtotal,
		discountAmount: discount,
		shippingAmount: shipping,
		taxableBaseAmount: taxableAfterDiscount,
		taxAmount,
		netAmount,
		grandTotal
	};
}

export function normalizeTaxMode(mode: string | null | undefined): InventoryTaxMode {
	return mode === 'Multiplier' ? 'Multiplier' : 'Percentage';
}

export function taxInputFromPercent(percent: number, mode: InventoryTaxMode): number {
	const safe = Math.max(0, Number.isFinite(percent) ? percent : 0);
	if (mode === 'Multiplier') {
		return Number((1 + safe / 100).toFixed(4));
	}
	return Number(safe.toFixed(4));
}

export function taxPercentFromInput(raw: number | string, mode: InventoryTaxMode): number {
	const parsed = Number(raw);
	if (!Number.isFinite(parsed)) return 0;
	if (mode === 'Multiplier') {
		return Math.max(0, Number(((parsed - 1) * 100).toFixed(4)));
	}
	return Math.max(0, Number(parsed.toFixed(4)));
}

export function isPresetActive(currentPercent: number, presetPercent: number): boolean {
	return Math.abs(currentPercent - presetPercent) < 0.005;
}

export function formatTaxRateSummary(percent: number, mode: InventoryTaxMode): string {
	const safe = Math.max(0, Number.isFinite(percent) ? percent : 0);
	const pct = Number(safe.toFixed(2));
	const mult = Number((1 + safe / 100).toFixed(4));
	return mode === 'Multiplier' ? `×${mult} (${pct}%)` : `${pct}% (×${mult})`;
}
