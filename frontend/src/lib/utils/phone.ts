/**
 * Utility functions for sanitizing and formatting phone/WhatsApp numbers.
 * Supports multi-country dial/trunk prefix rules (defaulting to Indonesia 'ID').
 */

export type CountryPhoneRule = {
	dialCode: string;
	trunkPrefix: string;
};

const COUNTRY_PHONE_RULES: Record<string, CountryPhoneRule> = {
	// ASEAN
	ID: { dialCode: '62', trunkPrefix: '0' },
	MY: { dialCode: '60', trunkPrefix: '0' },
	TH: { dialCode: '66', trunkPrefix: '0' },
	PH: { dialCode: '63', trunkPrefix: '0' },
	VN: { dialCode: '84', trunkPrefix: '0' },
	KH: { dialCode: '855', trunkPrefix: '0' },
	LA: { dialCode: '856', trunkPrefix: '0' },
	MM: { dialCode: '95', trunkPrefix: '0' },
	SG: { dialCode: '65', trunkPrefix: '' },
	BN: { dialCode: '673', trunkPrefix: '' },
	// Global
	US: { dialCode: '1', trunkPrefix: '' },
	CA: { dialCode: '1', trunkPrefix: '' },
	GB: { dialCode: '44', trunkPrefix: '0' },
	AU: { dialCode: '61', trunkPrefix: '0' },
	NZ: { dialCode: '64', trunkPrefix: '0' },
	JP: { dialCode: '81', trunkPrefix: '0' },
	KR: { dialCode: '82', trunkPrefix: '0' },
	CN: { dialCode: '86', trunkPrefix: '' },
	HK: { dialCode: '852', trunkPrefix: '' },
	TW: { dialCode: '886', trunkPrefix: '0' },
	IN: { dialCode: '91', trunkPrefix: '0' },
	DE: { dialCode: '49', trunkPrefix: '0' },
	FR: { dialCode: '33', trunkPrefix: '0' },
	NL: { dialCode: '31', trunkPrefix: '0' },
	AE: { dialCode: '971', trunkPrefix: '0' },
	SA: { dialCode: '966', trunkPrefix: '0' }
};

export function getCountryPhoneRule(countryCode?: string | null): CountryPhoneRule {
	const key = (countryCode ?? 'ID').trim().toUpperCase();
	return COUNTRY_PHONE_RULES[key] ?? COUNTRY_PHONE_RULES.ID;
}

export function formatDisplayPhoneNumber(
	val: string | null | undefined,
	maskCountryCode = false,
	countryCode?: string | null
): string {
	if (!val) return '';
	const trimmed = val.trim();
	if (!trimmed || !maskCountryCode) return trimmed;

	const { dialCode, trunkPrefix } = getCountryPhoneRule(countryCode);
	const pattern = new RegExp(`^\\+?${dialCode}[\\s\\-]*([0-9].*)$`);
	const match = pattern.exec(trimmed);
	if (!match) return trimmed;

	const rest = match[1].trim();
	if (!rest) return trimmed;
	if (!trunkPrefix) return rest;
	return rest.startsWith(trunkPrefix) ? rest : `${trunkPrefix}${rest}`;
}

export function toWhatsAppDigits(
	val: string | null | undefined,
	countryCode?: string | null
): string {
	const digits = (val ?? '').replace(/\D/g, '');
	if (!digits) return '';

	const { dialCode, trunkPrefix } = getCountryPhoneRule(countryCode);
	if (trunkPrefix && digits.startsWith(trunkPrefix)) {
		return `${dialCode}${digits.slice(trunkPrefix.length)}`;
	}
	return digits;
}

export function sanitizePhoneNumber(val: string | null | undefined, defaultCountryCode = '+62'): string {
	if (!val) return '';
	val = val.trim();
	if (!val) return '';

	// Clean out any whitespace (including Unicode NBSP, zero-width, tabs)
	val = val.replace(/[\s\u00A0\u202F\u200B\uFEFF]+/g, '');

	const hasPlus = val.startsWith('+');
	const digits = val.replace(/\D/g, '');

	if (hasPlus && !digits) {
		return '+';
	}
	if (!digits) {
		return '';
	}

	const cc = defaultCountryCode.startsWith('+') ? defaultCountryCode : `+${defaultCountryCode}`;
	const rawCc = cc.replace(/\D/g, '');

	// If starts with '0' (e.g. 0823-0167-0863 or 0857 90784739), replace leading 0 with country code
	if (val.startsWith('0') || (!hasPlus && digits.startsWith('0'))) {
		return `${cc}${digits.slice(1)}`;
	}

	// If it already had a leading plus, keep the plus and clean digits (e.g. +62 823-0167-0863 or +1 555-234-5678)
	if (hasPlus) {
		return `+${digits}`;
	}

	// If it starts with raw country code digits without plus (e.g. 6282301670863)
	if (digits.startsWith(rawCc)) {
		return `+${digits}`;
	}

	// If it starts with common Indonesian mobile prefix '8' without 0 or + (e.g. 823-0167-0863)
	if (digits.startsWith('8') && digits.length >= 8) {
		return `${cc}${digits}`;
	}

	return `+${digits}`;
}

/**
 * Event handler for real-time phone input sanitization on <input type="tel">
 */
export function handlePhoneInput(e: Event, defaultCountryCode = '+62'): void {
	const input = e.currentTarget as HTMLInputElement;
	if (!input) return;
	const original = input.value;
	const sanitized = sanitizePhoneNumber(original, defaultCountryCode);
	if (original !== sanitized) {
		input.value = sanitized;
	}
}

/**
 * Event handler for paste events on phone inputs, stripping spaces/dashes immediately
 */
export function handlePhonePaste(e: ClipboardEvent, defaultCountryCode = '+62'): void {
	const clipboardData = e.clipboardData;
	if (!clipboardData) return;
	const text = clipboardData.getData('text');
	if (!text) return;

	e.preventDefault();
	const sanitized = sanitizePhoneNumber(text, defaultCountryCode);
	const input = e.currentTarget as HTMLInputElement;
	if (!input) return;

	const start = input.selectionStart ?? 0;
	const end = input.selectionEnd ?? input.value.length;
	const nextValue = input.value.slice(0, start) + sanitized + input.value.slice(end);
	const finalSanitized = sanitizePhoneNumber(nextValue, defaultCountryCode);

	input.value = finalSanitized;
	input.dispatchEvent(new Event('input', { bubbles: true }));
}
