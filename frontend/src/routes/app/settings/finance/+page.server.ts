import { fail, redirect } from '@sveltejs/kit';
import { createTranslator } from '$lib/i18n';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import type { ShopProfileSettings } from '$lib/types/settings';
import type { TaxRateDto } from '$lib/types/finance';
import type { WorkspaceFeatureConfig } from '$lib/types/auth';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ parent, cookies, fetch }) => {
	await parent();
	const token = cookies.get('servora_session');
	if (!token) throw redirect(303, '/login');

	const [profile, taxRates] = await Promise.all([
		serverApiRequest<ShopProfileSettings>(fetch, '/settings/shop-profile', { token }),
		serverApiRequest<TaxRateDto[]>(fetch, '/tax-rates', { token }).catch(() => [] as TaxRateDto[])
	]);

	return {
		profile,
		taxRates
	};
};

export const actions: Actions = {
	saveProfile: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		if (!token) throw redirect(303, '/login');

		const form = await request.formData();
		try {
			const current = await serverApiRequest<ShopProfileSettings>(fetch, '/settings/shop-profile', { token });
			const defaultSalesRaw = String(form.get('defaultSalesTaxRateId') ?? '').trim();
			const defaultPurchaseRaw = String(form.get('defaultPurchaseTaxRateId') ?? '').trim();

			const payload: ShopProfileSettings = {
				...current,
				countryCode: String(form.get('countryCode') ?? current.countryCode ?? 'ID').toUpperCase(),
				currencyCode: String(form.get('currencyCode') ?? current.currencyCode ?? 'IDR').toUpperCase(),
				taxEnabled: form.get('taxEnabled') === 'on',
				taxLabel: String(form.get('taxLabel') ?? current.taxLabel ?? 'PPN').trim(),
				taxRegistrationNumber: String(form.get('taxRegistrationNumber') ?? '').trim(),
				defaultTaxCalculationMode: String(form.get('defaultTaxCalculationMode') ?? 'Exclusive') === 'Inclusive' ? 'Inclusive' : 'Exclusive',
				defaultSalesTaxRateId: defaultSalesRaw ? Number(defaultSalesRaw) : null,
				defaultPurchaseTaxRateId: defaultPurchaseRaw ? Number(defaultPurchaseRaw) : null
			};

			const settings = await serverApiRequest<ShopProfileSettings>(fetch, '/settings/shop-profile', {
				method: 'PUT',
				token,
				body: payload
			});
			return { settings, ok: true, message: t('settings.finance.profileSaved') };
		} catch (error) {
			if (error instanceof ServerApiError) {
				return fail(error.status, { ok: false, message: error.message });
			}
			return fail(400, { ok: false, message: t('settings.saveFailed') });
		}
	},

	createTaxRate: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest<TaxRateDto>(fetch, '/tax-rates', {
				method: 'POST',
				token,
				body: {
					name: String(form.get('name') ?? '').trim(),
					code: String(form.get('code') ?? '').trim() || null,
					ratePercent: Number(form.get('ratePercent') ?? 0),
					taxType: String(form.get('taxType') ?? 'Both'),
					isDefault: form.get('isDefault') === 'on',
					isActive: form.get('isActive') !== 'off',
					sortOrder: Number(form.get('sortOrder') ?? 0) || 0
				}
			});
			return { ok: true, message: t('settings.tax.rateCreated') };
		} catch (error) {
			if (error instanceof ServerApiError) return fail(error.status, { ok: false, message: error.message });
			throw error;
		}
	},

	updateTaxRate: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest<TaxRateDto>(fetch, `/tax-rates/${id}`, {
				method: 'PUT',
				token,
				body: {
					name: String(form.get('name') ?? '').trim(),
					code: String(form.get('code') ?? '').trim() || null,
					ratePercent: Number(form.get('ratePercent') ?? 0),
					taxType: String(form.get('taxType') ?? 'Both'),
					isDefault: form.get('isDefault') === 'on',
					isActive: form.get('isActive') === 'on',
					sortOrder: Number(form.get('sortOrder') ?? 0) || 0
				}
			});
			return { ok: true, message: t('settings.tax.rateUpdated') };
		} catch (error) {
			if (error instanceof ServerApiError) return fail(error.status, { ok: false, message: error.message });
			throw error;
		}
	},

	deleteTaxRate: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest(fetch, `/tax-rates/${id}`, { method: 'DELETE', token });
			return { ok: true, message: t('settings.tax.rateDeleted') };
		} catch (error) {
			if (error instanceof ServerApiError) return fail(error.status, { ok: false, message: error.message });
			throw error;
		}
	},

	applyPresets: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/tax-rates/apply-country-presets', {
				method: 'POST',
				token,
				body: {
					countryCode: String(form.get('countryCode') ?? '').trim() || null,
					replaceExisting: form.get('replaceExisting') === 'on'
				}
			});
			return { ok: true, message: t('settings.tax.presetsApplied') };
		} catch (error) {
			if (error instanceof ServerApiError) return fail(error.status, { ok: false, message: error.message });
			throw error;
		}
	},

	saveFeatureConfig: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			const result = await serverApiRequest<{ featureConfig: WorkspaceFeatureConfig }>(fetch, '/finance/feature-config', {
				method: 'PUT',
				token,
				body: {
					enableFinance: form.get('enableFinance') === 'on',
					enableStandaloneSales: form.get('enableStandaloneSales') === 'on',
					enableOperationalFloats: form.get('enableOperationalFloats') === 'on',
					enableExternalReconciliation: form.get('enableExternalReconciliation') === 'on',
					enableMonthEndClose: form.get('enableMonthEndClose') === 'on',
					enableProfitDistribution: form.get('enableProfitDistribution') === 'on'
				}
			});
			return { ok: true, featureConfig: result.featureConfig, message: t('settings.financeModules.saved') };
		} catch (error) {
			if (error instanceof ServerApiError) return fail(error.status, { ok: false, message: error.message });
			throw error;
		}
	},

	applyTemplate: async ({ request, cookies, fetch, locals }) => {
		const t = createTranslator(locals.locale);
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const templateKey = String(form.get('templateKey') ?? '');
		try {
			await serverApiRequest(fetch, '/finance/setup-templates/apply', {
				method: 'POST',
				token,
				body: { templateKey }
			});
			return { ok: true, message: t('settings.financeTemplates.applied') };
		} catch (error) {
			if (error instanceof ServerApiError) return fail(error.status, { ok: false, message: error.message });
			throw error;
		}
	}
};
