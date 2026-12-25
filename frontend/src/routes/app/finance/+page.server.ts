import { fail, redirect } from '@sveltejs/kit';
import { createTranslator, resolveFeatureConfig } from '$lib/i18n';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import { can, permissions } from '$lib/auth/permissions';
import type {
	BalancesSummary,
	CostCategoryItem,
	FinancialPocketLookup,
	FinancialTransactionPage,
	MonthlyDistributionData,
	MonthlyFinancialReport,
	TaxRateDto
} from '$lib/types/finance';
import type { InventoryItemsResponse } from '$lib/types/inventory';
import type { ShopProfileSettings } from '$lib/types/settings';
import type { Actions, PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ parent, cookies, fetch, url }) => {
	const parentData = await parent();
	const token = cookies.get('servora_session');
	if (!token) throw redirect(303, '/login');

	const userPermissions = parentData.user?.permissions ?? [];
	const features = resolveFeatureConfig(parentData.user?.workspace?.featureConfig, parentData.user?.workspace?.operatingMode);
	const canRead = can(userPermissions, permissions.transactionsRead);

	if (!features.enableFinance || !canRead) {
		return {
			financeDisabled: !features.enableFinance,
			forbidden: features.enableFinance && !canRead,
			features,
			tab: 'ledger',
			balances: null as BalancesSummary | null,
			pockets: [] as FinancialPocketLookup[],
			costCategories: [] as CostCategoryItem[],
			transactionsPage: null as FinancialTransactionPage | null,
			report: null as MonthlyFinancialReport | null,
			distribution: null as MonthlyDistributionData | null,
			taxRates: [] as TaxRateDto[],
			inventoryItems: [] as { id: number; sku: string; name: string; unit: string; costPrice: number; salePrice: number; onHandQuantity: number }[],
			customers: [] as { id: number; name: string; phoneNumber?: string }[],
			shopUsers: [] as { id: number; fullName: string }[],
			shopProfile: parentData.shopProfile as ShopProfileSettings | null,
			filters: {
				tab: 'ledger',
				type: '',
				direction: '',
				pocketId: '',
				from: '',
				to: '',
				search: '',
				includeVoided: false,
				unreconciledOnly: false,
				page: 1,
				year: new Date().getFullYear(),
				month: new Date().getMonth() + 1
			}
		};
	}

	const now = new Date();
	const tab = url.searchParams.get('tab') || 'ledger';
	const type = url.searchParams.get('type') || '';
	const direction = url.searchParams.get('direction') || '';
	const pocketId = url.searchParams.get('pocketId') || '';
	const from = url.searchParams.get('from') || '';
	const to = url.searchParams.get('to') || '';
	const search = url.searchParams.get('search') || '';
	const includeVoided = url.searchParams.get('includeVoided') === 'true';
	const unreconciledOnly = url.searchParams.get('unreconciledOnly') === 'true';
	const page = Math.max(1, Number(url.searchParams.get('page') || 1) || 1);
	const year = Number(url.searchParams.get('year') || now.getFullYear()) || now.getFullYear();
	const month = Math.min(12, Math.max(1, Number(url.searchParams.get('month') || now.getMonth() + 1) || now.getMonth() + 1));

	const txQuery = new URLSearchParams();
	txQuery.set('page', String(page));
	txQuery.set('pageSize', '25');
	if (type) txQuery.set('type', type);
	if (direction) txQuery.set('direction', direction);
	if (pocketId) txQuery.set('pocketId', pocketId);
	if (from) txQuery.set('from', from);
	if (to) txQuery.set('to', to);
	if (search) txQuery.set('search', search);
	if (includeVoided) txQuery.set('includeVoided', 'true');
	if (unreconciledOnly) txQuery.set('unreconciledOnly', 'true');

	const [
		balances,
		pockets,
		costCategories,
		transactionsPage,
		report,
		distribution,
		taxRates,
		inventoryRes,
		customersRes,
		shopUsersRes,
		shopProfile
	] = await Promise.all([
		serverApiRequest<BalancesSummary>(fetch, '/finance/balances', { token }).catch(() => null),
		serverApiRequest<FinancialPocketLookup[]>(fetch, '/finance/pockets?includeArchived=true', { token }).catch(() => []),
		serverApiRequest<CostCategoryItem[]>(fetch, '/finance/cost-categories?includeInactive=true', { token }).catch(() => []),
		serverApiRequest<FinancialTransactionPage>(fetch, `/finance?${txQuery.toString()}`, { token }).catch(() => null),
		serverApiRequest<MonthlyFinancialReport>(fetch, `/finance/reports/monthly?year=${year}&month=${month}`, { token }).catch(() => null),
		features.enableProfitDistribution
			? serverApiRequest<MonthlyDistributionData>(fetch, `/finance/distribution/${year}/${month}`, { token }).catch(() => null)
			: Promise.resolve(null),
		serverApiRequest<TaxRateDto[]>(fetch, '/tax-rates?activeOnly=true', { token }).catch(() => []),
		serverApiRequest<InventoryItemsResponse>(fetch, '/inventory/items?pageSize=200', { token }).catch(() => ({ items: [] })),
		serverApiRequest<unknown>(fetch, '/customers?pageSize=200', { token }).catch(() => []),
		serverApiRequest<unknown>(fetch, '/shop-users', { token }).catch(() => []),
		serverApiRequest<ShopProfileSettings>(fetch, '/settings/shop-profile', { token }).catch(() => parentData.shopProfile)
	]);

	const customerList = Array.isArray(customersRes)
		? customersRes
		: Array.isArray((customersRes as { items?: unknown[] })?.items)
			? (customersRes as { items: unknown[] }).items
			: [];

	const shopUserList = Array.isArray(shopUsersRes)
		? shopUsersRes
		: Array.isArray((shopUsersRes as { items?: unknown[] })?.items)
			? (shopUsersRes as { items: unknown[] }).items
			: [];

	return {
		financeDisabled: false,
		forbidden: false,
		features,
		tab,
		balances,
		pockets,
		costCategories,
		transactionsPage,
		report,
		distribution,
		taxRates,
		inventoryItems: (inventoryRes.items ?? []).map((i) => ({
			id: i.id,
			sku: i.sku,
			name: i.name,
			unit: i.unit,
			costPrice: i.costPrice ?? 0,
			salePrice: i.salePrice,
			onHandQuantity: i.onHandQuantity
		})),
		customers: customerList as { id: number; name: string; phoneNumber?: string }[],
		shopUsers: shopUserList.map((u: unknown) => {
			const row = u as { id: number; fullName?: string; name?: string; email?: string };
			return { id: row.id, fullName: row.fullName || row.name || row.email || `#${row.id}` };
		}),
		shopProfile,
		filters: {
			tab,
			type,
			direction,
			pocketId,
			from,
			to,
			search,
			includeVoided,
			unreconciledOnly,
			page,
			year,
			month
		}
	};
};

function parseJsonArray<T>(raw: FormDataEntryValue | null): T[] {
	if (!raw) return [];
	try {
		const parsed = JSON.parse(String(raw));
		return Array.isArray(parsed) ? parsed : [];
	} catch {
		return [];
	}
}

export const actions: Actions = {
	createSale: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const items = parseJsonArray<Record<string, unknown>>(form.get('itemsJson'));
		const taxRateIdRaw = String(form.get('taxRateId') ?? '').trim();

		try {
			const res = await serverApiRequest(fetch, '/finance/sales', {
				method: 'POST',
				token,
				body: {
					pocketId: Number(form.get('pocketId')),
					customerId: form.get('customerId') ? Number(form.get('customerId')) : null,
					customerName: String(form.get('customerName') ?? '').trim() || null,
					discountAmount: Number(form.get('discountAmount') ?? 0) || 0,
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					referenceNumber: String(form.get('referenceNumber') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null,
					taxRateId: taxRateIdRaw ? Number(taxRateIdRaw) : null,
					taxCalculationMode: String(form.get('taxCalculationMode') ?? '').trim() || null,
					serviceTicketId: form.get('serviceTicketId') ? Number(form.get('serviceTicketId')) : null,
					items
				}
			});
			return { ok: true, data: res };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createSaleRefund: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/sale-refunds', {
				method: 'POST',
				token,
				body: {
					pocketId: Number(form.get('pocketId')),
					customerId: form.get('customerId') ? Number(form.get('customerId')) : null,
					customerName: String(form.get('customerName') ?? '').trim() || null,
					amount: Number(form.get('amount') ?? 0),
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					referenceNumber: String(form.get('referenceNumber') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null,
					returnInventoryItems: form.get('returnInventoryItems') === 'on'
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createPurchase: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const items = parseJsonArray<Record<string, unknown>>(form.get('itemsJson'));
		const taxRateIdRaw = String(form.get('taxRateId') ?? '').trim();

		try {
			await serverApiRequest(fetch, '/finance/purchases', {
				method: 'POST',
				token,
				body: {
					pocketId: Number(form.get('pocketId')),
					supplierName: String(form.get('supplierName') ?? '').trim() || null,
					invoiceNumber: String(form.get('invoiceNumber') ?? '').trim() || null,
					discountAmount: Number(form.get('discountAmount') ?? 0) || 0,
					shippingAmount: Number(form.get('shippingAmount') ?? 0) || 0,
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null,
					taxRateId: taxRateIdRaw ? Number(taxRateIdRaw) : null,
					taxCalculationMode: String(form.get('taxCalculationMode') ?? '').trim() || null,
					serviceTicketId: form.get('serviceTicketId') ? Number(form.get('serviceTicketId')) : null,
					items
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createCost: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const taxRateIdRaw = String(form.get('taxRateId') ?? '').trim();
		try {
			await serverApiRequest(fetch, '/finance/costs', {
				method: 'POST',
				token,
				body: {
					pocketId: Number(form.get('pocketId')),
					costCategoryId: Number(form.get('costCategoryId')),
					amount: Number(form.get('amount') ?? 0),
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					counterpartyName: String(form.get('counterpartyName') ?? '').trim() || null,
					referenceNumber: String(form.get('referenceNumber') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null,
					taxRateId: taxRateIdRaw ? Number(taxRateIdRaw) : null,
					taxCalculationMode: String(form.get('taxCalculationMode') ?? '').trim() || null,
					serviceTicketId: form.get('serviceTicketId') ? Number(form.get('serviceTicketId')) : null
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createTransfer: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/transfers', {
				method: 'POST',
				token,
				body: {
					fromPocketId: Number(form.get('fromPocketId')),
					toPocketId: Number(form.get('toPocketId')),
					amount: Number(form.get('amount') ?? 0),
					transferFee: Number(form.get('transferFee') ?? 0) || 0,
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					referenceNumber: String(form.get('referenceNumber') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createOwnerDraw: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/owner-draws', {
				method: 'POST',
				token,
				body: {
					pocketId: Number(form.get('pocketId')),
					amount: Number(form.get('amount') ?? 0),
					distributionOwnerId: form.get('distributionOwnerId') ? Number(form.get('distributionOwnerId')) : null,
					ownerName: String(form.get('ownerName') ?? '').trim() || null,
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					referenceNumber: String(form.get('referenceNumber') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createCapitalInjection: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/capital-injections', {
				method: 'POST',
				token,
				body: {
					pocketId: Number(form.get('pocketId')),
					amount: Number(form.get('amount') ?? 0),
					distributionOwnerId: form.get('distributionOwnerId') ? Number(form.get('distributionOwnerId')) : null,
					ownerName: String(form.get('ownerName') ?? '').trim() || null,
					transactionDate: String(form.get('transactionDate') ?? '').trim() || null,
					referenceNumber: String(form.get('referenceNumber') ?? '').trim() || null,
					notes: String(form.get('notes') ?? '').trim() || null
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	voidTransaction: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest(fetch, `/finance/${id}/void`, {
				method: 'POST',
				token,
				body: {
					reason: String(form.get('reason') ?? '').trim(),
					confirmTicketSync: form.get('confirmTicketSync') === 'on' || form.get('confirmTicketSync') === 'true'
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	reconcileTransaction: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest(fetch, `/finance/${id}/reconcile`, {
				method: 'PATCH',
				token,
				body: {
					isReconciled: form.get('isReconciled') === 'true',
					externalReference: String(form.get('externalReference') ?? '').trim() || null
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	batchReconcile: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const ids = parseJsonArray<number>(form.get('idsJson'));
		try {
			await serverApiRequest(fetch, '/finance/reconcile-batch', {
				method: 'POST',
				token,
				body: {
					transactionIds: ids,
					isReconciled: form.get('isReconciled') !== 'false'
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	savePocket: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = form.get('id') ? Number(form.get('id')) : null;
		const payload = {
			name: String(form.get('name') ?? '').trim(),
			pocketType: String(form.get('pocketType') ?? 'Cash'),
			allowForSalesPayments: form.get('allowForSalesPayments') === 'on',
			openingBalance: Number(form.get('openingBalance') ?? 0) || 0,
			notes: String(form.get('notes') ?? '').trim() || null,
			sortOrder: Number(form.get('sortOrder') ?? 0) || 0,
			isActive: form.get('isActive') !== 'off',
			accountGroup: String(form.get('accountGroup') ?? '').trim() || null,
			isOperationalFloat: form.get('isOperationalFloat') === 'on',
			targetFloatBalance: form.get('targetFloatBalance') ? Number(form.get('targetFloatBalance')) : null,
			defaultSettlementPocketId: form.get('defaultSettlementPocketId') ? Number(form.get('defaultSettlementPocketId')) : null,
			defaultFeePercent: form.get('defaultFeePercent') ? Number(form.get('defaultFeePercent')) : null,
			defaultFixedFee: form.get('defaultFixedFee') ? Number(form.get('defaultFixedFee')) : null
		};
		try {
			await serverApiRequest(fetch, id ? `/finance/pockets/${id}` : '/finance/pockets', {
				method: id ? 'PUT' : 'POST',
				token,
				body: payload
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	archivePocket: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest(fetch, `/finance/pockets/${id}`, { method: 'DELETE', token });
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	restorePocket: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest(fetch, `/finance/pockets/${id}/restore`, { method: 'POST', token });
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	saveCostCategory: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = form.get('id') ? Number(form.get('id')) : null;
		const payload = {
			name: String(form.get('name') ?? '').trim(),
			code: String(form.get('code') ?? '').trim() || null,
			description: String(form.get('description') ?? '').trim() || null,
			sortOrder: Number(form.get('sortOrder') ?? 0) || 0,
			isActive: form.get('isActive') !== 'off',
			isPostProfitAllocation: form.get('isPostProfitAllocation') === 'on'
		};
		try {
			await serverApiRequest(fetch, id ? `/finance/cost-categories/${id}` : '/finance/cost-categories', {
				method: id ? 'PUT' : 'POST',
				token,
				body: payload
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	deleteCostCategory: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const id = Number(form.get('id'));
		try {
			await serverApiRequest(fetch, `/finance/cost-categories/${id}`, { method: 'DELETE', token });
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	closeMonth: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const year = Number(form.get('year'));
		const month = Number(form.get('month'));
		try {
			await serverApiRequest(fetch, `/finance/months/${year}/${month}/close`, {
				method: 'POST',
				token,
				body: { notes: String(form.get('notes') ?? '').trim() || null }
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	reopenMonth: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const year = Number(form.get('year'));
		const month = Number(form.get('month'));
		try {
			await serverApiRequest(fetch, `/finance/months/${year}/${month}/reopen`, {
				method: 'POST',
				token,
				body: { reason: String(form.get('reason') ?? '').trim() }
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	updateDistributionConfig: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/distribution/config', {
				method: 'PUT',
				token,
				body: {
					baseMode: String(form.get('baseMode') ?? 'CashBasis'),
					defaultSourcePocketId: form.get('defaultSourcePocketId') ? Number(form.get('defaultSourcePocketId')) : null,
					remainderTargetPocketId: form.get('remainderTargetPocketId') ? Number(form.get('remainderTargetPocketId')) : null,
					defaultOwnerRoundingMode: String(form.get('defaultOwnerRoundingMode') ?? 'RoundDown'),
					defaultOwnerRoundingUnit: Number(form.get('defaultOwnerRoundingUnit') ?? 1000),
					includePendingPayroll: form.get('includePendingPayroll') === 'on',
					warnCashExceedsAccrual: form.get('warnCashExceedsAccrual') === 'on'
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createDistributionRule: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/distribution/rules', {
				method: 'POST',
				token,
				body: {
					name: String(form.get('name') ?? '').trim(),
					code: null,
					ruleType: String(form.get('ruleType') ?? 'FixedAmount'),
					actionType: String(form.get('actionType') ?? 'TransferToPocket'),
					percentage: form.get('percentage') ? Number(form.get('percentage')) : null,
					fixedAmount: form.get('fixedAmount') ? Number(form.get('fixedAmount')) : null,
					headcountSource: String(form.get('headcountSource') ?? 'ActiveShopUsers'),
					manualHeadcount: null,
					defaultSourcePocketId: null,
					targetPocketId: form.get('targetPocketId') ? Number(form.get('targetPocketId')) : null,
					costCategoryId: form.get('costCategoryId') ? Number(form.get('costCategoryId')) : null,
					roundingMode: 'None',
					roundingUnit: Number(form.get('roundingUnit') ?? 1) || 1,
					sortOrder: 0,
					isActive: true
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	deleteDistributionRule: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, `/finance/distribution/rules/${Number(form.get('id'))}`, { method: 'DELETE', token });
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	createDistributionOwner: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, '/finance/distribution/owners', {
				method: 'POST',
				token,
				body: {
					displayName: String(form.get('displayName') ?? '').trim(),
					shopUserId: form.get('shopUserId') ? Number(form.get('shopUserId')) : null,
					sharePercent: Number(form.get('sharePercent') ?? 0),
					defaultSourcePocketId: form.get('defaultSourcePocketId') ? Number(form.get('defaultSourcePocketId')) : null,
					roundingMode: String(form.get('roundingMode') ?? 'RoundDown'),
					roundingUnit: Number(form.get('roundingUnit') ?? 1000),
					sortOrder: 0,
					isActive: true
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	deleteDistributionOwner: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		try {
			await serverApiRequest(fetch, `/finance/distribution/owners/${Number(form.get('id'))}`, { method: 'DELETE', token });
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	saveDistributionDraft: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const year = Number(form.get('year'));
		const month = Number(form.get('month'));
		const overrides = parseJsonArray<Record<string, unknown>>(form.get('overridesJson'));
		const manualRaw = String(form.get('manualDistributableBaseAmount') ?? '').trim();

		try {
			await serverApiRequest(fetch, `/finance/distribution/${year}/${month}/draft`, {
				method: 'PUT',
				token,
				body: {
					baseMode: String(form.get('baseMode') ?? 'CashBasis'),
					manualDistributableBaseAmount: manualRaw ? Number(manualRaw) : null,
					remainderTargetPocketId: form.get('remainderTargetPocketId') ? Number(form.get('remainderTargetPocketId')) : null,
					notes: String(form.get('notes') ?? '').trim() || null,
					overrides
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	executeDistribution: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const year = Number(form.get('year'));
		const month = Number(form.get('month'));
		const overrides = parseJsonArray<Record<string, unknown>>(form.get('overridesJson'));
		const manualRaw = String(form.get('manualDistributableBaseAmount') ?? '').trim();

		try {
			await serverApiRequest(fetch, `/finance/distribution/${year}/${month}/execute`, {
				method: 'POST',
				token,
				body: {
					baseMode: String(form.get('baseMode') ?? 'CashBasis'),
					manualDistributableBaseAmount: manualRaw ? Number(manualRaw) : null,
					remainderTargetPocketId: form.get('remainderTargetPocketId') ? Number(form.get('remainderTargetPocketId')) : null,
					executionDate: null,
					notes: String(form.get('notes') ?? '').trim() || null,
					overrides
				}
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	},

	voidDistributionRun: async ({ request, cookies, fetch }) => {
		const token = cookies.get('servora_session');
		const form = await request.formData();
		const runId = Number(form.get('runId'));
		try {
			await serverApiRequest(fetch, `/finance/distribution/runs/${runId}/void`, {
				method: 'POST',
				token,
				body: { reason: String(form.get('reason') ?? '').trim() }
			});
			return { ok: true };
		} catch (err) {
			if (err instanceof ServerApiError) return fail(err.status, { ok: false, message: err.message });
			throw err;
		}
	}
};
