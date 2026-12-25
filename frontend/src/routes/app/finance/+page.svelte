<script lang="ts">
	import { enhance } from '$app/forms';
	import { goto } from '$app/navigation';
	import { fade } from 'svelte/transition';
	import CurrencyInput from '$lib/components/CurrencyInput.svelte';
	import DeleteConfirmButton from '$lib/components/DeleteConfirmButton.svelte';
	import DistributionSettingsModal from '$lib/components/finance/DistributionSettingsModal.svelte';
	import EquityTransactionModal from '$lib/components/finance/EquityTransactionModal.svelte';
	import MonthlyFinancialReportPrint from '$lib/components/finance/MonthlyFinancialReportPrint.svelte';
	import ProfitDistributionPanel from '$lib/components/finance/ProfitDistributionPanel.svelte';
	import PageHeader from '$lib/components/PageHeader.svelte';
	import { DatePicker, DateTimePicker } from '$lib/components/ui/date-picker';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import Pagination from '$lib/components/ui/pagination/Pagination.svelte';
	import { can, permissions } from '$lib/auth/permissions';
	import { createTranslator, formatCurrency, formatDate } from '$lib/i18n';
	import { toast } from '$lib/stores/toast.svelte';
	import type { FinancialPocketLookup, FinancialTransactionDetail } from '$lib/types/finance';
	import { getCurrencySymbol } from '$lib/utils/currency';
	import { calculateDocumentTax } from '$lib/utils/inventory-tax';
	import type { ActionData, PageData } from './$types';

	let { data, form }: { data: PageData; form: ActionData } = $props();
	const t = $derived(createTranslator(data.locale));
	const currencyCode = $derived(data.shopProfile?.currencyCode || data.user.workspace.currencyCode || 'IDR');
	const currencySymbol = $derived(getCurrencySymbol(currencyCode));
	const fmt = (val: number | null | undefined) => formatCurrency(val ?? 0, data.locale, currencyCode);

	const canWrite = $derived(can(data.user.permissions, permissions.transactionsWrite));
	const canManage = $derived(can(data.user.permissions, permissions.transactionsManage));

	let activeTab = $state<'ledger' | 'pockets' | 'categories' | 'report' | 'distribution'>('ledger');
	$effect(() => {
		activeTab = (data.tab as typeof activeTab) || 'ledger';
	});

	let submitting = $state(false);
	let filterSearch = $state('');
	let filterType = $state('');
	let filterDirection = $state('');
	let filterPocketId = $state('');
	let filterFrom = $state('');
	let filterTo = $state('');
	let filterIncludeVoided = $state(false);
	let filterUnreconciledOnly = $state(false);
	let reportYear = $state(new Date().getFullYear());
	let reportMonth = $state(String(new Date().getMonth() + 1));

	$effect(() => {
		filterSearch = data.filters.search;
		filterType = data.filters.type;
		filterDirection = data.filters.direction;
		filterPocketId = data.filters.pocketId;
		filterFrom = data.filters.from;
		filterTo = data.filters.to;
		filterIncludeVoided = data.filters.includeVoided;
		filterUnreconciledOnly = data.filters.unreconciledOnly;
		reportYear = data.filters.year;
		reportMonth = String(data.filters.month);
	});

	$effect(() => {
		if (form && 'message' in form && form.message) {
			toast.error(String(form.message));
		}
	});

	function handleFormDone(closeFn: (() => void) | undefined = undefined) {
		submitting = true;
		return async ({
			result,
			update
		}: {
			result: { type: string; data?: Record<string, unknown> };
			update: () => Promise<void>;
		}) => {
			try {
				if (result.type === 'failure') {
					const msg = typeof result.data?.message === 'string' ? result.data.message : t('common.error');
					toast.error(msg);
					await update();
					return;
				}
				if (result.type === 'error') {
					toast.error(t('common.error'));
					return;
				}
				closeFn?.();
				toast.success(t('common.saved'));
				await update();
			} finally {
				submitting = false;
			}
		};
	}

	function buildFinanceHref(overrides: Record<string, string | number | boolean | undefined>) {
		const params = new URLSearchParams();
		const merged = {
			tab: activeTab,
			search: filterSearch,
			type: filterType,
			direction: filterDirection,
			pocketId: filterPocketId,
			from: filterFrom,
			to: filterTo,
			includeVoided: filterIncludeVoided ? 'true' : '',
			unreconciledOnly: filterUnreconciledOnly ? 'true' : '',
			year: reportYear,
			month: reportMonth,
			...overrides
		};
		for (const [k, v] of Object.entries(merged)) {
			if (v !== undefined && v !== '') params.set(k, String(v));
		}
		return `/app/finance?${params.toString()}`;
	}

	function navigateWithParams(overrides: Record<string, string | number | boolean | undefined>) {
		goto(buildFinanceHref(overrides), { keepFocus: true, noScroll: true });
	}

	function resetLedgerFilters() {
		filterSearch = '';
		filterType = '';
		filterDirection = '';
		filterPocketId = '';
		filterFrom = '';
		filterTo = '';
		filterIncludeVoided = false;
		filterUnreconciledOnly = false;
		navigateWithParams({
			page: 1,
			search: '',
			type: '',
			direction: '',
			pocketId: '',
			from: '',
			to: '',
			includeVoided: '',
			unreconciledOnly: ''
		});
	}

	const hasActiveFilters = $derived(
		Boolean(
			filterSearch ||
				filterType ||
				filterDirection ||
				filterPocketId ||
				filterFrom ||
				filterTo ||
				filterIncludeVoided ||
				filterUnreconciledOnly
		)
	);

	function todayLocalDateTime(): string {
		const now = new Date();
		const offsetMs = now.getTimezoneOffset() * 60000;
		return new Date(now.getTime() - offsetMs).toISOString().slice(0, 16);
	}

	// Selection & Modals
	let selectedTxIds = $state<number[]>([]);
	let detailModalOpen = $state(false);
	let detailLoading = $state(false);
	let detailTx = $state<FinancialTransactionDetail | null>(null);
	let voidModalTxId = $state<number | null>(null);
	let voidModalIsTicketPayment = $state(false);
	let voidModalTicketNumber = $state<string | null>(null);
	let voidConfirmTicketSync = $state(false);
	let voidReason = $state('');

	async function openDetail(id: number) {
		detailModalOpen = true;
		detailLoading = true;
		detailTx = null;
		try {
			const res = await fetch(`/app/finance/detail/${id}`);
			if (res.ok) detailTx = await res.json();
			else toast.error(t('common.error'));
		} finally {
			detailLoading = false;
		}
	}

	function toggleSelectTx(id: number) {
		selectedTxIds = selectedTxIds.includes(id)
			? selectedTxIds.filter((x) => x !== id)
			: [...selectedTxIds, id];
	}

	// Active pockets & categories lookups
	const activePockets = $derived(data.pockets.filter((p) => p.isActive && !p.archivedAt));
	const salesPockets = $derived(activePockets.filter((p) => p.allowForSalesPayments));
	const activeCategories = $derived(data.costCategories.filter((c) => c.isActive));
	const salesTaxRates = $derived(data.taxRates.filter((r) => r.isActive && (r.taxType === 'Sales' || r.taxType === 'Both')));
	const purchaseTaxRates = $derived(data.taxRates.filter((r) => r.isActive && (r.taxType === 'Purchase' || r.taxType === 'Both')));

	// ── Sale Modal State ──────────────────────────────────────────────────────────
	let saleModalOpen = $state(false);
	let salePocketId = $state('');
	let saleCustomerId = $state('');
	let saleCustomerName = $state('');
	let saleDate = $state('');
	let saleReference = $state('');
	let saleNotes = $state('');
	let saleDiscount = $state<number | string>(0);
	let saleTaxRateId = $state('');
	let saleTaxMode = $state<'Exclusive' | 'Inclusive'>('Exclusive');
	let saleLines = $state<{ inventoryItemId: string; description: string; quantity: number; unitPrice: number; isTaxExempt: boolean }[]>([]);

	function openSaleModal() {
		salePocketId = String(salesPockets[0]?.id ?? activePockets[0]?.id ?? '');
		saleCustomerId = '';
		saleCustomerName = '';
		saleDate = todayLocalDateTime();
		saleReference = '';
		saleNotes = '';
		saleDiscount = 0;
		saleTaxRateId = data.shopProfile?.taxEnabled && data.shopProfile?.defaultSalesTaxRateId
			? String(data.shopProfile.defaultSalesTaxRateId)
			: '';
		saleTaxMode = data.shopProfile?.defaultTaxCalculationMode === 'Inclusive' ? 'Inclusive' : 'Exclusive';
		saleLines = [{ inventoryItemId: '', description: '', quantity: 1, unitPrice: 0, isTaxExempt: false }];
		saleModalOpen = true;
	}

	const saleTaxRatePercent = $derived(
		salesTaxRates.find((r) => String(r.id) === saleTaxRateId)?.ratePercent ?? 0
	);
	const saleSummary = $derived(
		calculateDocumentTax(
			saleLines.map((l) => ({ lineTotal: (Number(l.quantity) || 0) * (Number(l.unitPrice) || 0), isTaxExempt: l.isTaxExempt })),
			Number(saleDiscount || 0),
			0,
			saleTaxRatePercent,
			saleTaxMode,
			currencyCode
		)
	);
	const saleItemsJson = $derived(
		JSON.stringify(
			saleLines
				.filter((l) => l.description.trim() || l.inventoryItemId)
				.map((l) => ({
					inventoryItemId: l.inventoryItemId ? Number(l.inventoryItemId) : null,
					description: l.description.trim() || null,
					quantity: Number(l.quantity) || 1,
					unitPrice: Number(l.unitPrice) || 0,
					isTaxExempt: l.isTaxExempt
				}))
		)
	);

	// ── Sale Refund Modal State ───────────────────────────────────────────────────
	let refundModalOpen = $state(false);
	let refundPocketId = $state('');
	let refundCustomerId = $state('');
	let refundCustomerName = $state('');
	let refundAmount = $state<number | string>(0);
	let refundDate = $state('');
	let refundReference = $state('');
	let refundNotes = $state('');

	function openRefundModal() {
		refundPocketId = String(salesPockets[0]?.id ?? activePockets[0]?.id ?? '');
		refundCustomerId = '';
		refundCustomerName = '';
		refundAmount = 0;
		refundDate = todayLocalDateTime();
		refundReference = '';
		refundNotes = '';
		refundModalOpen = true;
	}

	// ── Purchase Modal State ──────────────────────────────────────────────────────
	let purchaseModalOpen = $state(false);
	let purchasePocketId = $state('');
	let purchaseSupplier = $state('');
	let purchaseInvoice = $state('');
	let purchaseDate = $state('');
	let purchaseDiscount = $state<number | string>(0);
	let purchaseShipping = $state<number | string>(0);
	let purchaseNotes = $state('');
	let purchaseTaxRateId = $state('');
	let purchaseTaxMode = $state<'Exclusive' | 'Inclusive'>('Exclusive');
	let purchaseLines = $state<{ inventoryItemId: string; description: string; quantity: number; unitCost: number; updateCostPrice: boolean; isTaxExempt: boolean }[]>([]);

	function openPurchaseModal() {
		purchasePocketId = String(activePockets[0]?.id ?? '');
		purchaseSupplier = '';
		purchaseInvoice = '';
		purchaseDate = todayLocalDateTime();
		purchaseDiscount = 0;
		purchaseShipping = 0;
		purchaseNotes = '';
		purchaseTaxRateId = data.shopProfile?.taxEnabled && data.shopProfile?.defaultPurchaseTaxRateId
			? String(data.shopProfile.defaultPurchaseTaxRateId)
			: '';
		purchaseTaxMode = data.shopProfile?.defaultTaxCalculationMode === 'Inclusive' ? 'Inclusive' : 'Exclusive';
		purchaseLines = [{ inventoryItemId: '', description: '', quantity: 1, unitCost: 0, updateCostPrice: true, isTaxExempt: false }];
		purchaseModalOpen = true;
	}

	const purchaseTaxRatePercent = $derived(
		purchaseTaxRates.find((r) => String(r.id) === purchaseTaxRateId)?.ratePercent ?? 0
	);
	const purchaseSummary = $derived(
		calculateDocumentTax(
			purchaseLines.map((l) => ({ lineTotal: (Number(l.quantity) || 0) * (Number(l.unitCost) || 0), isTaxExempt: l.isTaxExempt })),
			Number(purchaseDiscount || 0),
			Number(purchaseShipping || 0),
			purchaseTaxRatePercent,
			purchaseTaxMode,
			currencyCode
		)
	);
	const purchaseItemsJson = $derived(
		JSON.stringify(
			purchaseLines
				.filter((l) => l.description.trim() || l.inventoryItemId)
				.map((l) => ({
					inventoryItemId: l.inventoryItemId ? Number(l.inventoryItemId) : null,
					description: l.description.trim() || null,
					quantity: Number(l.quantity) || 1,
					unitCost: Number(l.unitCost) || 0,
					updateCostPrice: l.updateCostPrice,
					isTaxExempt: l.isTaxExempt
				}))
		)
	);

	// ── Expense Modal State ───────────────────────────────────────────────────────
	let costModalOpen = $state(false);
	let costPocketId = $state('');
	let costCategoryId = $state('');
	let costAmount = $state<number | string>(0);
	let costDate = $state('');
	let costCounterparty = $state('');
	let costReference = $state('');
	let costNotes = $state('');
	let costTaxRateId = $state('');
	let costTaxMode = $state<'Exclusive' | 'Inclusive'>('Exclusive');

	function openCostModal() {
		costPocketId = String(activePockets[0]?.id ?? '');
		costCategoryId = String(activeCategories[0]?.id ?? '');
		costAmount = 0;
		costDate = todayLocalDateTime();
		costCounterparty = '';
		costReference = '';
		costNotes = '';
		costTaxRateId = '';
		costTaxMode = 'Exclusive';
		costModalOpen = true;
	}

	// ── Transfer Modal State ──────────────────────────────────────────────────────
	let transferModalOpen = $state(false);
	let fromPocketId = $state('');
	let toPocketId = $state('');
	let transferAmount = $state<number | string>(0);
	let transferFee = $state<number | string>(0);
	let transferDate = $state('');
	let transferReference = $state('');
	let transferNotes = $state('');

	function openTransferModal() {
		fromPocketId = String(activePockets[0]?.id ?? '');
		toPocketId = String(activePockets[1]?.id ?? activePockets[0]?.id ?? '');
		transferAmount = 0;
		transferFee = 0;
		transferDate = todayLocalDateTime();
		transferReference = '';
		transferNotes = '';
		transferModalOpen = true;
	}

	// ── Equity & Distribution Settings Modals ─────────────────────────────────────
	let equityModalOpen = $state(false);
	let equityMode = $state<'draw' | 'injection'>('draw');
	let distSettingsModalOpen = $state(false);

	// ── Account (Pocket) & Category Modals ────────────────────────────────────────
	let pocketModalOpen = $state(false);
	let editingPocket = $state<FinancialPocketLookup | null>(null);
	let pocketName = $state('');
	let pocketType = $state('Cash');
	let pocketOpening = $state<number | string>(0);
	let pocketAllowSales = $state(true);
	let pocketGroup = $state('');
	let pocketIsFloat = $state(false);
	let pocketTargetFloat = $state<number | string>(0);

	function openPocketModal(p: FinancialPocketLookup | undefined = undefined) {
		editingPocket = p ?? null;
		pocketName = p?.name ?? '';
		pocketType = p?.pocketType ?? 'Cash';
		pocketOpening = p?.openingBalance ?? 0;
		pocketAllowSales = p?.allowForSalesPayments ?? true;
		pocketGroup = p?.accountGroup ?? '';
		pocketIsFloat = Boolean(p?.isOperationalFloat);
		pocketTargetFloat = p?.targetFloatBalance ?? 0;
		pocketModalOpen = true;
	}

	let categoryModalOpen = $state(false);
	let editingCategoryId = $state<number | null>(null);
	let catName = $state('');
	let catCode = $state('');
	let catPostProfit = $state(false);

	function openCategoryModal(c: { id: number; name: string; code?: string | null; isPostProfitAllocation?: boolean } | undefined = undefined) {
		editingCategoryId = c?.id ?? null;
		catName = c?.name ?? '';
		catCode = c?.code ?? '';
		catPostProfit = Boolean(c?.isPostProfitAllocation);
		categoryModalOpen = true;
	}

	// ── Month Close / Reopen Modals ───────────────────────────────────────────────
	let closeMonthModalOpen = $state(false);
	let closeMonthNotes = $state('');
	let reopenMonthModalOpen = $state(false);
	let reopenMonthReason = $state('');

	// Quick-Create Inventory Item inline
	let localInventory = $state<typeof data.inventoryItems>([]);
	$effect(() => {
		localInventory = data.inventoryItems;
	});
	let quickInvOpen = $state(false);
	let quickInvName = $state('');
	let quickInvCost = $state<number | string>(0);
	let quickInvSale = $state<number | string>(0);

	async function createQuickInventory() {
		if (!quickInvName.trim()) return;
		const res = await fetch('/app/finance/quick-inventory', {
			method: 'POST',
			headers: { 'Content-Type': 'application/json' },
			body: JSON.stringify({
				name: quickInvName.trim(),
				costPrice: Number(quickInvCost || 0),
				salePrice: Number(quickInvSale || 0)
			})
		});
		if (res.ok) {
			const created = await res.json();
			localInventory = [created, ...localInventory];
			quickInvName = '';
			quickInvCost = 0;
			quickInvSale = 0;
			quickInvOpen = false;
			toast.success(created.name);
		} else {
			toast.error(t('common.error'));
		}
	}

	function typeBadgeLabel(type: string) {
		const key = `finance.types.${type}`;
		const tr = t(key);
		return tr === key ? type : tr;
	}

	function handleWindowKeydown(event: KeyboardEvent) {
		if (event.key !== 'Escape' || submitting) return;
		if (reopenMonthModalOpen) { reopenMonthModalOpen = false; return; }
		if (closeMonthModalOpen) { closeMonthModalOpen = false; return; }
		if (voidModalTxId) { voidModalTxId = null; return; }
		if (detailModalOpen) { detailModalOpen = false; return; }
		if (categoryModalOpen) { categoryModalOpen = false; return; }
		if (pocketModalOpen) { pocketModalOpen = false; return; }
		if (transferModalOpen) { transferModalOpen = false; return; }
		if (costModalOpen) { costModalOpen = false; return; }
		if (purchaseModalOpen) { purchaseModalOpen = false; return; }
		if (refundModalOpen) { refundModalOpen = false; return; }
		if (saleModalOpen) { saleModalOpen = false; }
	}

	// ── Dropdown Options ──────────────────────────────────────────────────────────
	const filterTypeOptions = $derived([
		{ value: '', label: t('finance.filters.allTypes') },
		...[
			'TicketSale',
			'StandaloneSale',
			'TicketRefund',
			'SaleRefund',
			'Purchase',
			'Cost',
			'Payroll',
			'TransferIn',
			'TransferOut',
			'OwnerDraw',
			'CapitalInjection',
			'DistributionAllocation'
		].map((tp) => ({ value: tp, label: typeBadgeLabel(tp) }))
	]);

	const filterPocketOptions = $derived([
		{ value: '', label: t('finance.filters.allAccounts') },
		...data.pockets.map((p) => ({ value: String(p.id), label: p.name }))
	]);

	const filterDirectionOptions = $derived([
		{ value: '', label: t('finance.filters.allDirections') },
		{ value: 'In', label: t('finance.filters.directionIn') },
		{ value: 'Out', label: t('finance.filters.directionOut') }
	]);

	const monthOptions = $derived.by(() => {
		const fmtMonth = new Intl.DateTimeFormat(data.locale === 'id' ? 'id-ID' : 'en-US', { month: 'long' });
		return Array.from({ length: 12 }, (_, idx) => ({
			value: String(idx + 1),
			label: `${String(idx + 1).padStart(2, '0')} — ${fmtMonth.format(new Date(2026, idx, 1))}`
		}));
	});

	const salesTaxOptions = $derived([
		{ value: '', label: t('finance.fields.noTax') },
		...salesTaxRates.map((r) => ({ value: String(r.id), label: `${r.name} (${r.ratePercent}%)` }))
	]);

	const purchaseTaxOptions = $derived([
		{ value: '', label: t('finance.fields.noTax') },
		...purchaseTaxRates.map((r) => ({ value: String(r.id), label: `${r.name} (${r.ratePercent}%)` }))
	]);

	const taxModeOptions = $derived([
		{ value: 'Exclusive', label: t('settings.tax.modeExclusive') },
		{ value: 'Inclusive', label: t('settings.tax.modeInclusive') }
	]);

	const pocketTypeOptions = $derived(
		['Cash', 'Bank', 'DigitalWallet', 'Savings', 'Other'].map((pt) => ({
			value: pt,
			label: t(`finance.pocketTypes.${pt}`)
		}))
	);

	const saleInventoryOptions = $derived([
		{ value: '', label: t('finance.fields.inventoryItem') },
		...localInventory.map((inv) => ({ value: String(inv.id), label: `${inv.name} (${inv.onHandQuantity})` }))
	]);

	const purchaseInventoryOptions = $derived([
		{ value: '', label: t('finance.fields.inventoryItem') },
		...localInventory.map((inv) => ({ value: String(inv.id), label: inv.name }))
	]);

	const netFilterAmount = $derived((data.transactionsPage?.totalIn ?? 0) - (data.transactionsPage?.totalOut ?? 0));
</script>

<svelte:window onkeydown={handleWindowKeydown} />

{#if data.financeDisabled}
	<div class="max-w-2xl mx-auto my-12 rounded-2xl border border-stone bg-white p-8 text-center shadow-2xs space-y-4">
		<div class="mx-auto flex h-12 w-12 items-center justify-center rounded-full border border-stone bg-ash text-secondary">
			<span class="material-symbols-outlined text-[24px]" aria-hidden="true">account_balance_wallet</span>
		</div>
		<h1 class="text-xl font-bold text-ink">{t('finance.disabledTitle')}</h1>
		<p class="text-body-sm text-secondary">{t('finance.disabledDesc')}</p>
		<a
			href="/app/settings/finance"
			class="inline-flex h-10 items-center gap-2 rounded-button bg-ink px-5 text-body-sm font-medium text-white hover:bg-ink/90"
		>
			<span class="material-symbols-outlined text-[17px]" aria-hidden="true">settings</span>
			<span>{t('finance.goToSettings')}</span>
		</a>
	</div>
{:else if data.forbidden}
	<div class="max-w-xl mx-auto my-12 rounded-2xl border border-error/25 bg-error-container p-6 text-center text-on-error-container">
		{t('common.forbidden') || 'Access denied'}
	</div>
{:else}
	<div class="space-y-lg pb-24">
		<div class="print:hidden">
			<PageHeader
				items={[{ label: t('common.console'), href: '/app' }, { label: t('finance.title') }]}
				title={t('finance.title')}
				subtitle={t('finance.subtitle')}
			>
				{#snippet actions()}
					<div class="flex flex-wrap items-center gap-2">
						{#if canWrite && data.features.enableStandaloneSales}
							<button
								type="button"
								onclick={openSaleModal}
								class="h-9 px-3.5 rounded-button bg-ink text-white hover:bg-ink/90 active:scale-[0.99] transition-all text-body-sm font-medium cursor-pointer inline-flex items-center gap-1.5"
							>
								<span class="material-symbols-outlined text-[17px]" aria-hidden="true">point_of_sale</span>
								<span>{t('finance.actions.recordSale')}</span>
							</button>
							<button
								type="button"
								onclick={openRefundModal}
								class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink cursor-pointer inline-flex items-center gap-1.5"
							>
								<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">assignment_return</span>
								<span>{t('finance.actions.saleRefund')}</span>
							</button>
						{/if}
						{#if canWrite}
							<button
								type="button"
								onclick={openPurchaseModal}
								class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink cursor-pointer inline-flex items-center gap-1.5"
							>
								<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">shopping_cart</span>
								<span>{t('finance.actions.recordPurchase')}</span>
							</button>
							<button
								type="button"
								onclick={openCostModal}
								class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink cursor-pointer inline-flex items-center gap-1.5"
							>
								<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">receipt_long</span>
								<span>{t('finance.actions.recordCost')}</span>
							</button>
							<button
								type="button"
								onclick={openTransferModal}
								class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink cursor-pointer inline-flex items-center gap-1.5"
							>
								<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">swap_horiz</span>
								<span>{t('finance.actions.transfer')}</span>
							</button>
						{/if}
						{#if canManage}
							<button
								type="button"
								onclick={() => {
									equityMode = 'draw';
									equityModalOpen = true;
								}}
								class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink cursor-pointer inline-flex items-center gap-1.5"
							>
								<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">account_balance</span>
								<span>{t('finance.actions.equity')}</span>
							</button>
						{/if}
					</div>
				{/snippet}
			</PageHeader>
		</div>

		<!-- Top KPI Strip -->
		<div class="grid gap-3 sm:grid-cols-2 xl:grid-cols-4 print:hidden">
			<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
				<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.summary.totalBalance')}</div>
				<div class="text-xl font-mono font-bold text-ink mt-1 tabular-nums">{fmt(data.balances?.totalBalance ?? 0)}</div>
				<div class="text-[11px] text-secondary mt-0.5">{t('finance.summary.allTime')}</div>
			</div>
			<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
				<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.summary.filteredInflows')}</div>
				<div class="text-xl font-mono font-bold text-success mt-1 tabular-nums">{fmt(data.transactionsPage?.totalIn ?? 0)}</div>
			</div>
			<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
				<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.summary.filteredOutflows')}</div>
				<div class="text-xl font-mono font-bold text-error mt-1 tabular-nums">{fmt(data.transactionsPage?.totalOut ?? 0)}</div>
			</div>
			<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
				<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.summary.netCashflow')}</div>
				<div class="text-xl font-mono font-bold mt-1 tabular-nums {netFilterAmount < 0 ? 'text-error' : 'text-ink'}">
					{fmt(netFilterAmount)}
				</div>
			</div>
		</div>

		<!-- Feature Tab Bar -->
		<div class="flex flex-wrap gap-1 border-b border-stone print:hidden">
			{#each [
				{ id: 'ledger', label: t('finance.tabs.ledger'), icon: 'menu_book', visible: true },
				{ id: 'pockets', label: t('finance.tabs.pockets'), icon: 'account_balance_wallet', visible: true },
				{ id: 'categories', label: t('finance.tabs.categories'), icon: 'category', visible: true },
				{ id: 'report', label: t('finance.tabs.report'), icon: 'summarize', visible: true },
				{ id: 'distribution', label: t('finance.tabs.distribution'), icon: 'pie_chart', visible: data.features.enableProfitDistribution }
			].filter((tab) => tab.visible) as tab}
				<button
					type="button"
					onclick={() => {
						activeTab = tab.id as typeof activeTab;
						navigateWithParams({ tab: tab.id });
					}}
					class="px-4 py-2.5 text-body-sm font-medium border-b-2 transition-colors cursor-pointer inline-flex items-center gap-1.5 {activeTab === tab.id
						? 'border-claytile text-ink font-semibold'
						: 'border-transparent text-secondary hover:text-ink'}"
				>
					<span class="material-symbols-outlined text-[17px]" aria-hidden="true">{tab.icon}</span>
					<span>{tab.label}</span>
				</button>
			{/each}
		</div>

		{#if activeTab === 'ledger'}
			<!-- Filters -->
			<div class="rounded-xl border border-stone bg-white p-md shadow-2xs space-y-3 print:hidden">
				<div class="grid gap-2.5 sm:grid-cols-2 lg:grid-cols-12 items-center">
					<div class="lg:col-span-4 relative">
						<span class="material-symbols-outlined text-[17px] text-overcast absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" aria-hidden="true">search</span>
						<input
							type="search"
							bind:value={filterSearch}
							placeholder={t('finance.filters.searchPlaceholder')}
							onkeydown={(e) => { if (e.key === 'Enter') navigateWithParams({ page: 1 }); }}
							class="w-full h-9 rounded-input border border-stone bg-white pl-9 pr-3 text-xs text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
						/>
					</div>
					<div class="lg:col-span-2">
						<Dropdown
							size="sm"
							bind:value={filterType}
							options={filterTypeOptions}
							onchange={() => navigateWithParams({ page: 1 })}
							buttonClass="!h-9"
						/>
					</div>
					<div class="lg:col-span-3">
						<Dropdown
							size="sm"
							bind:value={filterPocketId}
							options={filterPocketOptions}
							searchable={data.pockets.length > 5}
							searchPlaceholder={t('common.search')}
							noOptionsLabel={t('common.noOptions')}
							onchange={() => navigateWithParams({ page: 1 })}
							buttonClass="!h-9"
						/>
					</div>
					<div class="lg:col-span-2">
						<Dropdown
							size="sm"
							bind:value={filterDirection}
							options={filterDirectionOptions}
							onchange={() => navigateWithParams({ page: 1 })}
							buttonClass="!h-9"
						/>
					</div>
					<div class="lg:col-span-1 flex justify-end">
						<button
							type="button"
							onclick={() => navigateWithParams({ page: 1 })}
							class="h-9 w-full px-3 rounded-button bg-ink text-white hover:bg-ink/90 text-xs font-medium cursor-pointer"
						>
							{t('common.filter')}
						</button>
					</div>
				</div>

				<div class="flex flex-wrap items-center justify-between gap-3 pt-1 text-caption">
					<div class="flex flex-wrap items-center gap-3">
						<div class="flex items-center gap-1.5">
							<span class="text-secondary font-medium">{t('finance.filters.from')}:</span>
							<div class="w-40">
								<DatePicker
									size="sm"
									clearable={true}
									bind:value={filterFrom}
									locale={data.locale}
									onchange={() => navigateWithParams({ page: 1 })}
								/>
							</div>
						</div>
						<div class="flex items-center gap-1.5">
							<span class="text-secondary font-medium">{t('finance.filters.to')}:</span>
							<div class="w-40">
								<DatePicker
									size="sm"
									clearable={true}
									bind:value={filterTo}
									locale={data.locale}
									onchange={() => navigateWithParams({ page: 1 })}
								/>
							</div>
						</div>
						<label class="inline-flex items-center gap-1.5 cursor-pointer select-none text-ink">
							<input type="checkbox" bind:checked={filterIncludeVoided} onchange={() => navigateWithParams({ page: 1 })} class="rounded border-stone accent-ink" />
							<span>{t('finance.filters.showVoided')}</span>
						</label>
						{#if data.features.enableExternalReconciliation}
							<label class="inline-flex items-center gap-1.5 cursor-pointer select-none text-ink">
								<input type="checkbox" bind:checked={filterUnreconciledOnly} onchange={() => navigateWithParams({ page: 1 })} class="rounded border-stone accent-ink" />
								<span>{t('finance.filters.unreconciledOnly')}</span>
							</label>
						{/if}
						{#if hasActiveFilters}
							<button
								type="button"
								onclick={resetLedgerFilters}
								class="h-7 px-2.5 rounded-button border border-stone bg-ash/40 hover:bg-ash text-xs font-medium text-secondary hover:text-ink inline-flex items-center gap-1 cursor-pointer"
							>
								<span class="material-symbols-outlined text-[14px]" aria-hidden="true">restart_alt</span>
								<span>{t('finance.actions.resetFilters')}</span>
							</button>
						{/if}
					</div>

					{#if data.features.enableExternalReconciliation && canWrite && selectedTxIds.length > 0}
						<form method="POST" action="?/batchReconcile" use:enhance={() => handleFormDone(() => (selectedTxIds = []))}>
							<input type="hidden" name="idsJson" value={JSON.stringify(selectedTxIds)} />
							<input type="hidden" name="isReconciled" value="true" />
							<button type="submit" disabled={submitting} class="h-8 px-3 rounded-button bg-success text-white hover:bg-success/90 text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
								<span class="material-symbols-outlined text-[15px]" aria-hidden="true">check_circle</span>
								<span>{t('finance.actions.reconcileSelected')} ({selectedTxIds.length})</span>
							</button>
						</form>
					{/if}
				</div>
			</div>

			<!-- Ledger Table -->
			<div class="rounded-xl border border-stone bg-white shadow-2xs overflow-hidden">
				<div class="overflow-x-auto">
					<table class="w-full text-left text-body-sm">
						<thead class="bg-ash/50 border-b border-stone text-[11px] font-bold uppercase tracking-wider text-secondary">
							<tr>
								{#if data.features.enableExternalReconciliation && canWrite}
									<th class="px-3 py-2.5 w-8"></th>
								{/if}
								<th class="px-3 py-2.5">{t('finance.table.txNumber')}</th>
								<th class="px-3 py-2.5">{t('finance.table.date')}</th>
								<th class="px-3 py-2.5">{t('finance.table.type')}</th>
								<th class="px-3 py-2.5">{t('finance.table.account')}</th>
								<th class="px-3 py-2.5">{t('finance.table.counterparty')}</th>
								<th class="px-3 py-2.5 text-right">{t('finance.table.tax')}</th>
								<th class="px-3 py-2.5 text-right">{t('finance.table.amount')}</th>
								{#if data.transactionsPage?.runningBalanceAvailable}
									<th class="px-3 py-2.5 text-right">{t('finance.table.runningBalance')}</th>
								{/if}
								<th class="px-3 py-2.5 text-right">{t('finance.table.actions')}</th>
							</tr>
						</thead>
						<tbody class="divide-y divide-stone/60">
							{#if !data.transactionsPage?.items?.length}
								<tr>
									<td colspan="10" class="px-4 py-12 text-center text-secondary">
										<span class="material-symbols-outlined text-[28px] text-overcast block mx-auto mb-1.5" aria-hidden="true">receipt_long</span>
										<span>{t('finance.table.empty')}</span>
									</td>
								</tr>
							{:else}
								{#each data.transactionsPage.items as tx}
									<tr class="hover:bg-ash/20 transition-colors {tx.isVoided ? 'opacity-50 line-through' : ''}">
										{#if data.features.enableExternalReconciliation && canWrite}
											<td class="px-3 py-2.5">
												{#if !tx.isVoided}
													<input type="checkbox" checked={selectedTxIds.includes(tx.id)} onchange={() => toggleSelectTx(tx.id)} class="rounded border-stone accent-ink cursor-pointer" />
												{/if}
											</td>
										{/if}
										<td class="px-3 py-2.5 font-mono text-caption">
											<button type="button" onclick={() => openDetail(tx.id)} class="font-semibold text-claytile hover:text-ink hover:underline cursor-pointer">
												{tx.transactionNumber}
											</button>
										</td>
										<td class="px-3 py-2.5 text-caption text-secondary whitespace-nowrap tabular-nums">
											{formatDate(tx.transactionDate, data.locale, { dateStyle: 'short', timeStyle: 'short' })}
										</td>
										<td class="px-3 py-2.5">
											<span class="rounded border border-stone/70 bg-ash/60 px-2 py-0.5 text-[11px] font-medium text-ink">{typeBadgeLabel(tx.type)}</span>
										</td>
										<td class="px-3 py-2.5 text-ink">{tx.pocketName}</td>
										<td class="px-3 py-2.5">
											<div class="text-ink">{tx.customerName || tx.counterpartyName || tx.costCategoryName || '—'}</div>
											{#if tx.serviceTicketNumber}
												<div class="inline-flex items-center gap-1.5 flex-wrap">
													{#if tx.serviceTicketIsDeleted}
														<span class="text-[11px] font-mono text-secondary line-through">{tx.serviceTicketNumber}</span>
														<span class="rounded bg-rose-50 border border-rose-200 px-1 py-0 text-[9px] font-bold uppercase text-rose-700">{t('finance.badges.deletedTicket')}</span>
													{:else}
														<a href="/app/tickets/{tx.serviceTicketId}" class="text-[11px] font-mono text-claytile hover:underline">{tx.serviceTicketNumber}</a>
													{/if}
												</div>
											{:else if tx.referenceNumber}
												<span class="text-[11px] font-mono text-secondary">{tx.referenceNumber}</span>
											{/if}
										</td>
										<td class="px-3 py-2.5 text-right font-mono text-caption text-secondary tabular-nums">
											{(tx.taxAmount ?? 0) > 0 ? fmt(tx.taxAmount) : '—'}
										</td>
										<td class="px-3 py-2.5 text-right font-mono font-semibold tabular-nums {tx.direction === 'In' ? 'text-success' : 'text-error'}">
											{tx.direction === 'In' ? '+' : '-'}{fmt(tx.amount)}
										</td>
										{#if data.transactionsPage.runningBalanceAvailable}
											<td class="px-3 py-2.5 text-right font-mono tabular-nums text-ink">{fmt(tx.runningBalance ?? 0)}</td>
										{/if}
										<td class="px-3 py-2.5 text-right whitespace-nowrap">
											<div class="inline-flex items-center gap-2">
												{#if data.features.enableExternalReconciliation && tx.isReconciled}
													<span class="inline-flex items-center gap-0.5 rounded bg-emerald-50 border border-emerald-200 px-1.5 py-0.5 text-[10px] font-semibold text-emerald-700" title={t('finance.summary.reconciled')}>
														<span class="material-symbols-outlined text-[12px]" aria-hidden="true">check_circle</span>
													</span>
												{/if}
												{#if tx.type === 'StandaloneSale' || tx.type === 'SaleRefund'}
													<a href="/app/finance/{tx.id}/receipt" class="inline-flex items-center gap-1 text-caption font-medium text-ink hover:text-claytile hover:underline">
														<span class="material-symbols-outlined text-[14px]" aria-hidden="true">receipt</span>
														<span>{t('finance.actions.printReceipt')}</span>
													</a>
												{/if}
												{#if !tx.isVoided && canManage}
													<button
														type="button"
														onclick={() => {
															voidModalTxId = tx.id;
															voidModalIsTicketPayment = tx.type === 'TicketSale' || tx.type === 'TicketRefund';
															voidModalTicketNumber = tx.serviceTicketNumber ?? null;
															voidConfirmTicketSync = false;
															voidReason = '';
														}}
														class="text-caption font-medium text-error hover:underline cursor-pointer"
													>
														{t('finance.actions.voidTx')}
													</button>
												{/if}
											</div>
										</td>
									</tr>
								{/each}
							{/if}
						</tbody>
					</table>
				</div>

				{#if data.transactionsPage && data.transactionsPage.totalCount > data.transactionsPage.pageSize}
					<Pagination
						page={data.filters.page}
						pageSize={data.transactionsPage.pageSize}
						totalCount={data.transactionsPage.totalCount}
						hrefBuilder={(p) => buildFinanceHref({ page: p })}
						showingLabel={t('common.showing')}
						toLabel={t('common.to')}
						ofLabel={t('common.of')}
						itemsLabel={t('finance.tabs.ledger')}
						previousLabel={t('common.previous')}
						nextLabel={t('common.next')}
					/>
				{/if}
			</div>
		{:else if activeTab === 'pockets'}
			<div class="space-y-4">
				<div class="flex justify-between items-center">
					<h2 class="font-subheading text-subheading font-semibold text-ink">{t('finance.tabs.pockets')}</h2>
					{#if canManage}
						<button type="button" onclick={() => openPocketModal()} class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer">
							<span class="material-symbols-outlined text-[17px]" aria-hidden="true">add</span>
							<span>{t('finance.actions.newAccount')}</span>
						</button>
					{/if}
				</div>

				<div class="grid gap-3.5 sm:grid-cols-2 lg:grid-cols-3">
					{#each data.pockets as p}
						<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs space-y-3 flex flex-col justify-between {p.archivedAt ? 'opacity-65' : ''}">
							<div class="space-y-2.5">
								<div class="flex items-start justify-between gap-2">
									<div>
										<div class="font-semibold text-ink">{p.name}</div>
										<div class="text-caption text-secondary">
											{t(`finance.pocketTypes.${p.pocketType}`) || p.pocketType}
											{#if p.accountGroup}<span class="text-overcast"> · {p.accountGroup}</span>{/if}
										</div>
									</div>
									<span class="font-mono text-base font-bold tabular-nums {p.isNegative ? 'text-error' : 'text-ink'}">
										{fmt(p.currentBalance ?? p.openingBalance)}
									</span>
								</div>

								{#if p.allowForSalesPayments}
									<span class="inline-flex items-center gap-1 rounded border border-stone bg-surface px-2 py-0.5 text-[11px] font-medium text-secondary">
										<span class="material-symbols-outlined text-[13px] text-success" aria-hidden="true">point_of_sale</span>
										<span>{t('finance.pockets.salesEnabled')}</span>
									</span>
								{/if}

								{#if data.features.enableOperationalFloats && p.isOperationalFloat && p.targetFloatBalance}
									<div class="rounded-lg border border-stone/70 bg-ash/40 px-3 py-2 text-caption flex justify-between items-center font-mono tabular-nums">
										<span class="font-sans text-secondary">{t('finance.pockets.floatTarget')}: {fmt(p.targetFloatBalance)}</span>
										{#if (p.floatDeficit ?? 0) > 0}
											<span class="text-error font-semibold">-{fmt(p.floatDeficit)}</span>
										{:else if (p.floatSurplus ?? 0) > 0}
											<span class="text-success font-semibold">+{fmt(p.floatSurplus)}</span>
										{/if}
									</div>
								{/if}
							</div>

							{#if canManage}
								<div class="flex justify-end gap-3 pt-2.5 border-t border-stone/60 text-caption">
									{#if p.archivedAt}
										<form method="POST" action="?/restorePocket" use:enhance={() => handleFormDone()}>
											<input type="hidden" name="id" value={p.id} />
											<button type="submit" class="inline-flex items-center gap-1 font-medium text-claytile hover:underline cursor-pointer">
												<span class="material-symbols-outlined text-[14px]" aria-hidden="true">restore_from_trash</span>
												<span>{t('finance.actions.restore')}</span>
											</button>
										</form>
									{:else}
										<button type="button" onclick={() => openPocketModal(p)} class="inline-flex items-center gap-1 font-medium text-secondary hover:text-ink cursor-pointer">
											<span class="material-symbols-outlined text-[14px]" aria-hidden="true">edit</span>
											<span>{t('common.edit')}</span>
										</button>
										<form method="POST" action="?/archivePocket" use:enhance={() => handleFormDone()}>
											<input type="hidden" name="id" value={p.id} />
											<DeleteConfirmButton
												label={t('finance.actions.archive')}
												confirmTitle={t('finance.pockets.archiveConfirmTitle')}
												confirmMessage={t('finance.pockets.archiveConfirmMessage')}
												cancelLabel={t('common.cancel')}
												icon="archive"
												confirmIcon="archive"
												variant="warning"
												{submitting}
												class="inline-flex items-center gap-1 font-medium text-error hover:underline cursor-pointer"
											/>
										</form>
									{/if}
								</div>
							{/if}
						</div>
					{/each}
				</div>
			</div>
		{:else if activeTab === 'categories'}
			<div class="space-y-4">
				<div class="flex justify-between items-center">
					<h2 class="font-subheading text-subheading font-semibold text-ink">{t('finance.tabs.categories')}</h2>
					{#if canManage}
						<button type="button" onclick={() => openCategoryModal()} class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer">
							<span class="material-symbols-outlined text-[17px]" aria-hidden="true">add</span>
							<span>{t('finance.actions.newCategory')}</span>
						</button>
					{/if}
				</div>

				<div class="rounded-xl border border-stone bg-white shadow-2xs overflow-hidden">
					<table class="w-full text-left text-body-sm">
						<thead class="bg-ash/50 border-b border-stone text-[11px] font-bold uppercase tracking-wider text-secondary">
							<tr>
								<th class="px-4 py-2.5">{t('finance.fields.categoryName')}</th>
								<th class="px-4 py-2.5">{t('finance.fields.categoryCode')}</th>
								<th class="px-4 py-2.5">{t('finance.categories.type')}</th>
								<th class="px-4 py-2.5 text-right">{t('finance.table.actions')}</th>
							</tr>
						</thead>
						<tbody class="divide-y divide-stone/60">
							{#each data.costCategories as cat}
								<tr class="hover:bg-ash/20 transition-colors">
									<td class="px-4 py-2.5 font-medium text-ink">{cat.name}</td>
									<td class="px-4 py-2.5 font-mono text-caption text-secondary">{cat.code || '—'}</td>
									<td class="px-4 py-2.5 text-caption">
										<span class="rounded-full border px-2.5 py-0.5 text-[11px] font-medium {cat.isPostProfitAllocation
											? 'border-claytile/30 bg-tertiary-container text-on-tertiary-fixed-variant'
											: 'border-stone bg-ash text-secondary'}">
											{cat.isPostProfitAllocation ? t('finance.categories.postProfitAllocation') : t('finance.categories.operatingCost')}
										</span>
									</td>
									<td class="px-4 py-2.5 text-right">
										{#if canManage}
											<div class="inline-flex items-center gap-3">
												<button type="button" onclick={() => openCategoryModal(cat)} class="inline-flex items-center gap-1 text-caption font-medium text-secondary hover:text-ink cursor-pointer">
													<span class="material-symbols-outlined text-[14px]" aria-hidden="true">edit</span>
													<span>{t('common.edit')}</span>
												</button>
												<form method="POST" action="?/deleteCostCategory" use:enhance={() => handleFormDone()} class="inline">
													<input type="hidden" name="id" value={cat.id} />
													<DeleteConfirmButton
														label={t('common.delete')}
														confirmTitle={t('finance.categories.deleteConfirmTitle')}
														confirmMessage={t('finance.categories.deleteConfirmMessage')}
														cancelLabel={t('common.cancel')}
														icon="delete"
														{submitting}
														class="inline-flex items-center gap-1 text-caption font-medium text-error hover:underline cursor-pointer"
													/>
												</form>
											</div>
										{/if}
									</td>
								</tr>
							{/each}
						</tbody>
					</table>
				</div>
			</div>
		{:else if activeTab === 'report' && data.report}
			<div class="space-y-4">
				<div class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-stone bg-white p-md shadow-2xs print:hidden">
					<div class="flex items-center gap-2">
						<input
							type="number"
							min="2000"
							max="2100"
							aria-label="Year"
							bind:value={reportYear}
							class="h-8 w-24 rounded-input border border-stone bg-white px-2.5 text-xs font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
						/>
						<div class="w-44">
							<Dropdown size="sm" bind:value={reportMonth} options={monthOptions} />
						</div>
						<button type="button" onclick={() => navigateWithParams({ tab: 'report', year: reportYear, month: reportMonth })} class="h-8 px-3.5 rounded-button bg-ink text-white hover:bg-ink/90 text-xs font-medium cursor-pointer">
							{t('finance.actions.applyPeriod')}
						</button>
					</div>

					<div class="flex flex-wrap items-center gap-2">
						<a href="/app/finance/export?year={reportYear}&month={reportMonth}&format=xlsx&locale={data.locale}" class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink inline-flex items-center gap-1.5">
							<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">download</span>
							<span>{t('finance.actions.exportXlsx')}</span>
						</a>
						<a href="/app/finance/export?year={reportYear}&month={reportMonth}&format=csv&locale={data.locale}" class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink inline-flex items-center gap-1.5">
							<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">table_view</span>
							<span>{t('finance.actions.exportCsv')}</span>
						</a>
						<button type="button" onclick={() => window.print()} class="h-9 px-3 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink inline-flex items-center gap-1.5 cursor-pointer">
							<span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">print</span>
							<span>{t('finance.actions.printReport')}</span>
						</button>
						{#if data.features.enableMonthEndClose && canManage}
							{#if data.report.isClosed}
								<button type="button" onclick={() => (reopenMonthModalOpen = true)} class="h-9 px-3.5 rounded-button border border-amber-300 bg-amber-50 text-amber-800 hover:bg-amber-100 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer">
									<span class="material-symbols-outlined text-[16px]" aria-hidden="true">lock_open</span>
									<span>{t('finance.actions.reopenMonth')}</span>
								</button>
							{:else}
								<button type="button" onclick={() => (closeMonthModalOpen = true)} class="h-9 px-3.5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer">
									<span class="material-symbols-outlined text-[16px]" aria-hidden="true">lock</span>
									<span>{t('finance.actions.closeMonth')}</span>
								</button>
							{/if}
						{/if}
					</div>
				</div>

				<div class="rounded-xl border border-stone bg-white p-6 shadow-2xs print:border-0 print:p-0 print:shadow-none">
					<MonthlyFinancialReportPrint
						report={data.report}
						distribution={data.distribution}
						shopProfile={data.shopProfile}
						preparedByName={data.user.fullName}
						locale={data.locale}
						{currencyCode}
						printable={true}
					/>
				</div>
			</div>
		{:else if activeTab === 'distribution' && data.features.enableProfitDistribution && data.distribution}
			<ProfitDistributionPanel
				distribution={data.distribution}
				pockets={data.pockets}
				costCategories={data.costCategories}
				{canManage}
				locale={data.locale}
				{currencyCode}
				{submitting}
				{handleFormDone}
				onOpenSettings={() => (distSettingsModalOpen = true)}
				{t}
				fmtMoney={fmt}
			/>

			<DistributionSettingsModal
				bind:open={distSettingsModalOpen}
				config={data.distribution.config}
				rules={data.distribution.rules}
				owners={data.distribution.owners}
				pockets={data.pockets}
				costCategories={data.costCategories}
				shopUsers={data.shopUsers}
				locale={data.locale}
				{currencyCode}
				{submitting}
				{handleFormDone}
				{t}
				fmtMoney={fmt}
			/>
		{/if}
	</div>

	<EquityTransactionModal
		bind:open={equityModalOpen}
		bind:mode={equityMode}
		pockets={data.pockets}
		owners={data.distribution?.owners ?? []}
		locale={data.locale}
		{currencyCode}
		{submitting}
		{handleFormDone}
		{t}
		fmtMoney={fmt}
	/>

	<!-- Sale Modal -->
	{#if saleModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) saleModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="sale-modal-title"
				class="w-full max-w-3xl max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
					<div class="min-w-0">
						<h3 id="sale-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.saleTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.saleSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (saleModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<form
					method="POST"
					action="?/createSale"
					use:enhance={() => handleFormDone(() => (saleModalOpen = false))}
					class="flex-1 min-h-0 flex flex-col"
				>

				<div class="p-6 overflow-y-auto space-y-4 custom-scrollbar">
					<input type="hidden" name="itemsJson" value={saleItemsJson} />
					<div class="grid gap-3 sm:grid-cols-3">
						<div>
							<label for="sale-pocket" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.account')} *</label>
							<Dropdown id="sale-pocket" name="pocketId" bind:value={salePocketId} required={true} options={salesPockets.map((p) => ({ value: String(p.id), label: p.name }))} />
						</div>
						<div>
							<label for="sale-date" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.date')}</label>
							<DateTimePicker id="sale-date" name="transactionDate" bind:value={saleDate} locale={data.locale} />
						</div>
						<div>
							<label for="sale-cust-id" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.customer')}</label>
							<Dropdown
								id="sale-cust-id"
								name="customerId"
								bind:value={saleCustomerId}
								searchable={true}
								searchPlaceholder={t('common.search')}
								noOptionsLabel={t('common.noOptions')}
								options={[{ value: '', label: t('finance.fields.customerName') }, ...data.customers.map((c) => ({ value: String(c.id), label: c.name }))]}
							/>
						</div>
					</div>
					<div class="grid gap-3 sm:grid-cols-3">
						<div>
							<label for="sale-cust-name" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.customerName')}</label>
							<input id="sale-cust-name" name="customerName" bind:value={saleCustomerName} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
						<div>
							<label for="sale-ref" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.reference')}</label>
							<input id="sale-ref" name="referenceNumber" bind:value={saleReference} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
						<div>
							<label for="sale-discount" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.discount')}</label>
							<CurrencyInput id="sale-discount" name="discountAmount" bind:value={saleDiscount} locale={data.locale} currency={currencyCode} prefix={currencySymbol} />
						</div>
					</div>
					{#if data.shopProfile?.taxEnabled}
						<div class="grid gap-3 sm:grid-cols-2 rounded-xl bg-ash/30 p-3.5 border border-stone">
							<div>
								<label for="sale-tax-rate" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.taxRate')}</label>
								<Dropdown id="sale-tax-rate" name="taxRateId" size="sm" bind:value={saleTaxRateId} options={salesTaxOptions} buttonClass="!h-9" />
							</div>
							<div>
								<label for="sale-tax-mode" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.taxMode')}</label>
								<Dropdown id="sale-tax-mode" name="taxCalculationMode" size="sm" bind:value={saleTaxMode} options={taxModeOptions} buttonClass="!h-9" />
							</div>
						</div>
					{/if}
					<div class="space-y-2.5">
						<div class="flex justify-between items-center">
							<span class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.fields.lineItems')}</span>
							<div class="flex gap-3">
								<button type="button" onclick={() => (quickInvOpen = !quickInvOpen)} class="text-caption font-medium text-claytile hover:underline cursor-pointer inline-flex items-center gap-1">
									<span class="material-symbols-outlined text-[15px]" aria-hidden="true">add_box</span>
									<span>{t('finance.actions.quickInventory')}</span>
								</button>
								<button type="button" onclick={() => (saleLines = [...saleLines, { inventoryItemId: '', description: '', quantity: 1, unitPrice: 0, isTaxExempt: false }])} class="text-caption font-semibold text-ink hover:text-claytile hover:underline cursor-pointer inline-flex items-center gap-1">
									<span class="material-symbols-outlined text-[15px]" aria-hidden="true">add</span>
									<span>{t('finance.fields.addLine')}</span>
								</button>
							</div>
						</div>
						{#if quickInvOpen}
							<div class="grid gap-2.5 sm:grid-cols-4 rounded-xl border border-dashed border-stone p-3 bg-ash/20 items-end">
								<div>
									<label for="qi-name" class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('finance.quickInv.name')}</label>
									<input id="qi-name" bind:value={quickInvName} class="w-full h-8 rounded-input border border-stone bg-white px-2.5 text-xs text-ink focus:border-ink focus:outline-none" />
								</div>
								<div>
									<label for="qi-cost" class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('finance.quickInv.cost')}</label>
									<CurrencyInput id="qi-cost" bind:value={quickInvCost} locale={data.locale} currency={currencyCode} prefix={currencySymbol} inputClass="h-8" />
								</div>
								<div>
									<label for="qi-sale" class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('finance.quickInv.sale')}</label>
									<CurrencyInput id="qi-sale" bind:value={quickInvSale} locale={data.locale} currency={currencyCode} prefix={currencySymbol} inputClass="h-8" />
								</div>
								<button type="button" onclick={createQuickInventory} class="h-8 rounded-button bg-ink text-white hover:bg-ink/90 text-xs font-medium cursor-pointer">{t('common.add')}</button>
							</div>
						{/if}
						<div class="hidden sm:grid sm:grid-cols-12 gap-2 px-1 text-[10px] font-bold uppercase tracking-wider text-secondary">
							<span class="sm:col-span-4">{t('finance.fields.inventoryItem')}</span>
							<span class="sm:col-span-3">{t('finance.fields.description')}</span>
							<span class="sm:col-span-1 text-right">{t('finance.table.qty')}</span>
							<span class="sm:col-span-2 text-right">{t('finance.table.unitPrice')}</span>
							<span class="sm:col-span-2"></span>
						</div>
						{#each saleLines as line, idx}
							<div class="grid gap-2 sm:grid-cols-12 items-center">
								<div class="sm:col-span-4">
									<Dropdown
										size="sm"
										bind:value={line.inventoryItemId}
										searchable={true}
										searchPlaceholder={t('common.search')}
										noOptionsLabel={t('common.noOptions')}
										options={saleInventoryOptions}
										onchange={(val) => {
											const item = localInventory.find((i) => String(i.id) === val);
											if (item) {
												line.description = item.name;
												line.unitPrice = item.salePrice;
											}
										}}
										buttonClass="!h-9"
									/>
								</div>
								<input bind:value={line.description} placeholder={t('finance.fields.description')} class="h-9 rounded-input border border-stone bg-white px-2.5 text-xs text-ink sm:col-span-3 focus:border-ink focus:outline-none" />
								<input type="number" step="0.01" min="0.01" bind:value={line.quantity} class="h-9 rounded-input border border-stone bg-white px-2 text-xs font-mono tabular-nums text-right sm:col-span-1 focus:border-ink focus:outline-none" />
								<input type="number" step="0.01" min="0" bind:value={line.unitPrice} class="h-9 rounded-input border border-stone bg-white px-2 text-xs font-mono tabular-nums text-right sm:col-span-2 focus:border-ink focus:outline-none" />
								<label class="inline-flex items-center gap-1 text-[11px] sm:col-span-1 cursor-pointer select-none">
									<input type="checkbox" bind:checked={line.isTaxExempt} class="rounded border-stone accent-ink" />
									<span>{t('finance.fields.taxExemptLine')}</span>
								</label>
								<button type="button" onclick={() => (saleLines = saleLines.filter((_, i) => i !== idx))} aria-label={t('common.delete')} class="h-8 w-8 rounded-lg hover:bg-error-container text-error flex items-center justify-center sm:col-span-1 justify-self-end cursor-pointer">
									<span class="material-symbols-outlined text-[16px]" aria-hidden="true">delete</span>
								</button>
							</div>
						{/each}
					</div>
					<div>
						<label for="sale-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.notes')}</label>
						<textarea id="sale-notes" name="notes" bind:value={saleNotes} rows="2" class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"></textarea>
					</div>
					<div class="rounded-xl border border-stone bg-ash/40 p-3.5 flex flex-wrap justify-between items-center font-mono text-body-sm tabular-nums">
						<span>{t('finance.fields.netAmount')}: {fmt(saleSummary.netAmount)}</span>
						<span>{t('finance.fields.taxAmount')}: {fmt(saleSummary.taxAmount)}</span>
						<span class="font-bold text-ink">{t('finance.fields.grandTotal')}: {fmt(saleSummary.grandTotal)}</span>
					</div>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					<button type="button" disabled={submitting} onclick={() => (saleModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}
							<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>
							<span>{t('common.saving')}</span>
						{:else}
							<span class="material-symbols-outlined text-[17px]" aria-hidden="true">save</span>
							<span>{t('common.save')}</span>
						{/if}
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Sale Refund Modal -->
	{#if refundModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) refundModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="refund-modal-title"
				class="w-full max-w-lg max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
					<div class="min-w-0">
						<h3 id="refund-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.refundTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.refundSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (refundModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<form
					method="POST"
					action="?/createSaleRefund"
					use:enhance={() => handleFormDone(() => (refundModalOpen = false))}
					class="flex-1 min-h-0 flex flex-col"
				>
				<div class="p-6 overflow-y-auto space-y-3.5 custom-scrollbar">
					<div>
						<label for="ref-pocket" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.account')} *</label>
						<Dropdown id="ref-pocket" name="pocketId" bind:value={refundPocketId} required={true} options={salesPockets.map((p) => ({ value: String(p.id), label: p.name }))} />
					</div>
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="ref-cust-name" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.customerName')}</label>
							<input id="ref-cust-name" name="customerName" bind:value={refundCustomerName} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
						<div>
							<label for="ref-amount" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.table.amount')} *</label>
							<CurrencyInput id="ref-amount" name="amount" bind:value={refundAmount} locale={data.locale} currency={currencyCode} prefix={currencySymbol} required />
						</div>
					</div>
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="ref-date" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.date')}</label>
							<DateTimePicker id="ref-date" name="transactionDate" bind:value={refundDate} locale={data.locale} />
						</div>
						<div>
							<label for="ref-ref" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.reference')}</label>
							<input id="ref-ref" name="referenceNumber" bind:value={refundReference} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
					</div>
					<div>
						<label for="ref-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.notes')}</label>
						<textarea id="ref-notes" name="notes" bind:value={refundNotes} rows="2" class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"></textarea>
					</div>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					<button type="button" disabled={submitting} onclick={() => (refundModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-error text-white hover:bg-error/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('common.save')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Purchase Modal -->
	{#if purchaseModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) purchaseModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="purchase-modal-title"
				class="w-full max-w-3xl max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
					<div class="min-w-0">
						<h3 id="purchase-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.purchaseTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.purchaseSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (purchaseModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<form
					method="POST"
					action="?/createPurchase"
					use:enhance={() => handleFormDone(() => (purchaseModalOpen = false))}
					class="flex-1 min-h-0 flex flex-col"
				>
				<div class="p-6 overflow-y-auto space-y-4 custom-scrollbar">
					<input type="hidden" name="itemsJson" value={purchaseItemsJson} />
					<div class="grid gap-3 sm:grid-cols-3">
						<div>
							<label for="pur-pocket" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.account')} *</label>
							<Dropdown id="pur-pocket" name="pocketId" bind:value={purchasePocketId} required={true} options={activePockets.map((p) => ({ value: String(p.id), label: p.name }))} />
						</div>
						<div>
							<label for="pur-supplier" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.supplierName')}</label>
							<input id="pur-supplier" name="supplierName" bind:value={purchaseSupplier} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
						<div>
							<label for="pur-invoice" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.reference')}</label>
							<input id="pur-invoice" name="invoiceNumber" bind:value={purchaseInvoice} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
					</div>
					<div class="grid gap-3 sm:grid-cols-3">
						<div>
							<label for="pur-date" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.date')}</label>
							<DateTimePicker id="pur-date" name="transactionDate" bind:value={purchaseDate} locale={data.locale} />
						</div>
						<div>
							<label for="pur-discount" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.discount')}</label>
							<CurrencyInput id="pur-discount" name="discountAmount" bind:value={purchaseDiscount} locale={data.locale} currency={currencyCode} prefix={currencySymbol} />
						</div>
						<div>
							<label for="pur-shipping" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.shipping')}</label>
							<CurrencyInput id="pur-shipping" name="shippingAmount" bind:value={purchaseShipping} locale={data.locale} currency={currencyCode} prefix={currencySymbol} />
						</div>
					</div>
					{#if data.shopProfile?.taxEnabled}
						<div class="grid gap-3 sm:grid-cols-2 rounded-xl bg-ash/30 p-3.5 border border-stone">
							<div>
								<label for="pur-tax-rate" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.taxRate')}</label>
								<Dropdown id="pur-tax-rate" name="taxRateId" size="sm" bind:value={purchaseTaxRateId} options={purchaseTaxOptions} buttonClass="!h-9" />
							</div>
							<div>
								<label for="pur-tax-mode" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.taxMode')}</label>
								<Dropdown id="pur-tax-mode" name="taxCalculationMode" size="sm" bind:value={purchaseTaxMode} options={taxModeOptions} buttonClass="!h-9" />
							</div>
						</div>
					{/if}
					<div class="space-y-2.5">
						<div class="flex justify-between items-center">
							<span class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.fields.lineItems')}</span>
							<button type="button" onclick={() => (purchaseLines = [...purchaseLines, { inventoryItemId: '', description: '', quantity: 1, unitCost: 0, updateCostPrice: true, isTaxExempt: false }])} class="text-caption font-semibold text-ink hover:text-claytile hover:underline cursor-pointer inline-flex items-center gap-1">
								<span class="material-symbols-outlined text-[15px]" aria-hidden="true">add</span>
								<span>{t('finance.fields.addLine')}</span>
							</button>
						</div>
						<div class="hidden sm:grid sm:grid-cols-12 gap-2 px-1 text-[10px] font-bold uppercase tracking-wider text-secondary">
							<span class="sm:col-span-4">{t('finance.fields.inventoryItem')}</span>
							<span class="sm:col-span-3">{t('finance.fields.description')}</span>
							<span class="sm:col-span-1 text-right">{t('finance.table.qty')}</span>
							<span class="sm:col-span-2 text-right">{t('finance.table.unitCost')}</span>
							<span class="sm:col-span-2"></span>
						</div>
						{#each purchaseLines as line, idx}
							<div class="grid gap-2 sm:grid-cols-12 items-center">
								<div class="sm:col-span-4">
									<Dropdown
										size="sm"
										bind:value={line.inventoryItemId}
										searchable={true}
										searchPlaceholder={t('common.search')}
										noOptionsLabel={t('common.noOptions')}
										options={purchaseInventoryOptions}
										onchange={(val) => {
											const item = localInventory.find((i) => String(i.id) === val);
											if (item) {
												line.description = item.name;
												line.unitCost = item.costPrice;
											}
										}}
										buttonClass="!h-9"
									/>
								</div>
								<input bind:value={line.description} placeholder={t('finance.fields.description')} class="h-9 rounded-input border border-stone bg-white px-2.5 text-xs text-ink sm:col-span-3 focus:border-ink focus:outline-none" />
								<input type="number" step="0.01" min="0.01" bind:value={line.quantity} class="h-9 rounded-input border border-stone bg-white px-2 text-xs font-mono tabular-nums text-right sm:col-span-1 focus:border-ink focus:outline-none" />
								<input type="number" step="0.01" min="0" bind:value={line.unitCost} class="h-9 rounded-input border border-stone bg-white px-2 text-xs font-mono tabular-nums text-right sm:col-span-2 focus:border-ink focus:outline-none" />
								<label class="inline-flex items-center gap-1 text-[11px] sm:col-span-1 cursor-pointer select-none">
									<input type="checkbox" bind:checked={line.isTaxExempt} class="rounded border-stone accent-ink" />
									<span>{t('finance.fields.taxExemptLine')}</span>
								</label>
								<button type="button" onclick={() => (purchaseLines = purchaseLines.filter((_, i) => i !== idx))} aria-label={t('common.delete')} class="h-8 w-8 rounded-lg hover:bg-error-container text-error flex items-center justify-center sm:col-span-1 justify-self-end cursor-pointer">
									<span class="material-symbols-outlined text-[16px]" aria-hidden="true">delete</span>
								</button>
							</div>
						{/each}
					</div>
					<div>
						<label for="pur-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.notes')}</label>
						<textarea id="pur-notes" name="notes" bind:value={purchaseNotes} rows="2" class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"></textarea>
					</div>
					<div class="rounded-xl border border-stone bg-ash/40 p-3.5 flex flex-wrap justify-between items-center font-mono text-body-sm tabular-nums">
						<span>{t('finance.fields.netAmount')}: {fmt(purchaseSummary.netAmount)}</span>
						<span>{t('finance.fields.taxAmount')}: {fmt(purchaseSummary.taxAmount)}</span>
						<span class="font-bold text-ink">{t('finance.fields.grandTotal')}: {fmt(purchaseSummary.grandTotal)}</span>
					</div>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					<button type="button" disabled={submitting} onclick={() => (purchaseModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('common.save')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Expense Modal -->
	{#if costModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) costModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="cost-modal-title"
				class="w-full max-w-lg max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
					<div class="min-w-0">
						<h3 id="cost-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.costTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.costSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (costModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<form
					method="POST"
					action="?/createCost"
					use:enhance={() => handleFormDone(() => (costModalOpen = false))}
					class="flex-1 min-h-0 flex flex-col"
				>
				<div class="p-6 overflow-y-auto space-y-3.5 custom-scrollbar">
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="cost-pocket" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.account')} *</label>
							<Dropdown id="cost-pocket" name="pocketId" bind:value={costPocketId} required={true} options={activePockets.map((p) => ({ value: String(p.id), label: p.name }))} />
						</div>
						<div>
							<label for="cost-category" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.costCategory')} *</label>
							<Dropdown id="cost-category" name="costCategoryId" bind:value={costCategoryId} required={true} options={activeCategories.map((c) => ({ value: String(c.id), label: c.name }))} searchable={activeCategories.length > 5} />
						</div>
					</div>
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="cost-amount" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.table.amount')} *</label>
							<CurrencyInput id="cost-amount" name="amount" bind:value={costAmount} locale={data.locale} currency={currencyCode} prefix={currencySymbol} required />
						</div>
						<div>
							<label for="cost-date" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.date')}</label>
							<DateTimePicker id="cost-date" name="transactionDate" bind:value={costDate} locale={data.locale} />
						</div>
					</div>
					{#if data.shopProfile?.taxEnabled}
						<div class="grid grid-cols-1 sm:grid-cols-2 gap-3 rounded-xl bg-ash/30 p-3 border border-stone">
							<div>
								<label for="cost-tax-rate" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.taxRate')}</label>
								<Dropdown id="cost-tax-rate" name="taxRateId" size="sm" bind:value={costTaxRateId} options={purchaseTaxOptions} buttonClass="!h-9" />
							</div>
							<div>
								<label for="cost-tax-mode" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.taxMode')}</label>
								<Dropdown id="cost-tax-mode" name="taxCalculationMode" size="sm" bind:value={costTaxMode} options={taxModeOptions} buttonClass="!h-9" />
							</div>
						</div>
					{/if}
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="cost-counterparty" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.counterparty')}</label>
							<input id="cost-counterparty" name="counterpartyName" bind:value={costCounterparty} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
						<div>
							<label for="cost-ref" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.reference')}</label>
							<input id="cost-ref" name="referenceNumber" bind:value={costReference} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
					</div>
					<div>
						<label for="cost-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.notes')}</label>
						<textarea id="cost-notes" name="notes" bind:value={costNotes} rows="2" class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"></textarea>
					</div>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					<button type="button" disabled={submitting} onclick={() => (costModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('common.save')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Transfer Modal -->
	{#if transferModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) transferModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="transfer-modal-title"
				class="w-full max-w-lg max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
					<div class="min-w-0">
						<h3 id="transfer-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.transferTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.transferSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (transferModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<form
					method="POST"
					action="?/createTransfer"
					use:enhance={() => handleFormDone(() => (transferModalOpen = false))}
					class="flex-1 min-h-0 flex flex-col"
				>
				<div class="p-6 overflow-y-auto space-y-3.5 custom-scrollbar">
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="tr-from" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.fromAccount')} *</label>
							<Dropdown id="tr-from" name="fromPocketId" bind:value={fromPocketId} required={true} options={activePockets.map((p) => ({ value: String(p.id), label: p.name }))} />
						</div>
						<div>
							<label for="tr-to" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.toAccount')} *</label>
							<Dropdown id="tr-to" name="toPocketId" bind:value={toPocketId} required={true} options={activePockets.map((p) => ({ value: String(p.id), label: p.name }))} />
						</div>
					</div>
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="tr-amount" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.table.amount')} *</label>
							<CurrencyInput id="tr-amount" name="amount" bind:value={transferAmount} locale={data.locale} currency={currencyCode} prefix={currencySymbol} required />
						</div>
						<div>
							<label for="tr-fee" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.transferFee')}</label>
							<CurrencyInput id="tr-fee" name="transferFee" bind:value={transferFee} locale={data.locale} currency={currencyCode} prefix={currencySymbol} />
						</div>
					</div>
					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
						<div>
							<label for="tr-date" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.date')}</label>
							<DateTimePicker id="tr-date" name="transactionDate" bind:value={transferDate} locale={data.locale} />
						</div>
						<div>
							<label for="tr-ref" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.reference')}</label>
							<input id="tr-ref" name="referenceNumber" bind:value={transferReference} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
						</div>
					</div>
					<div>
						<label for="tr-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.notes')}</label>
						<textarea id="tr-notes" name="notes" bind:value={transferNotes} rows="2" class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"></textarea>
					</div>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					<button type="button" disabled={submitting} onclick={() => (transferModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('common.save')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Account (Pocket) Modal -->
	{#if pocketModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) pocketModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="pocket-modal-title"
				class="w-full max-w-md max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
					<div class="min-w-0">
						<h3 id="pocket-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.pocketTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.pocketSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (pocketModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<form
					method="POST"
					action="?/savePocket"
					use:enhance={() => handleFormDone(() => (pocketModalOpen = false))}
					class="flex-1 min-h-0 flex flex-col"
				>
				<input type="hidden" name="id" value={editingPocket?.id ?? ''} />
				<div class="p-6 overflow-y-auto space-y-3.5 custom-scrollbar">
					<div>
						<label for="pk-name" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.accountName')} *</label>
						<input id="pk-name" name="name" bind:value={pocketName} required class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
					</div>
					<div>
						<label for="pk-type" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.table.type')}</label>
						<Dropdown id="pk-type" name="pocketType" bind:value={pocketType} options={pocketTypeOptions} />
					</div>
					<div>
						<label for="pk-open" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.openingBalance')}</label>
						<CurrencyInput id="pk-open" name="openingBalance" bind:value={pocketOpening} locale={data.locale} currency={currencyCode} prefix={currencySymbol} />
					</div>
					<div>
						<label for="pk-group" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.accountGroup')}</label>
						<input id="pk-group" name="accountGroup" bind:value={pocketGroup} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
					</div>
					<label class="flex items-center gap-2.5 rounded-xl border border-stone bg-ash/30 px-3.5 py-2.5 text-body-sm text-ink cursor-pointer">
						<input type="checkbox" name="allowForSalesPayments" bind:checked={pocketAllowSales} class="h-4 w-4 rounded border-stone accent-ink" />
						<span>{t('finance.fields.allowSalesPayments')}</span>
					</label>
					{#if data.features.enableOperationalFloats}
						<label class="flex items-center gap-2.5 rounded-xl border border-stone bg-ash/30 px-3.5 py-2.5 text-body-sm text-ink cursor-pointer">
							<input type="checkbox" name="isOperationalFloat" bind:checked={pocketIsFloat} class="h-4 w-4 rounded border-stone accent-ink" />
							<span>{t('finance.fields.isFloat')}</span>
						</label>
						{#if pocketIsFloat}
							<div>
								<label for="pk-float-target" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.pockets.floatTarget')}</label>
								<CurrencyInput id="pk-float-target" name="targetFloatBalance" bind:value={pocketTargetFloat} locale={data.locale} currency={currencyCode} prefix={currencySymbol} />
							</div>
						{/if}
					{/if}
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					<button type="button" disabled={submitting} onclick={() => (pocketModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('common.save')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Cost Category Modal -->
	{#if categoryModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) categoryModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="cat-modal-title"
				class="w-full max-w-md rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
			<form
				method="POST"
				action="?/saveCostCategory"
				use:enhance={() => handleFormDone(() => (categoryModalOpen = false))}
			>
				<input type="hidden" name="id" value={editingCategoryId ?? ''} />
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3">
					<div class="min-w-0">
						<h3 id="cat-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.categoryTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.categorySubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (categoryModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<div class="p-6 space-y-3.5">
					<div>
						<label for="cat-name" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.categoryName')} *</label>
						<input id="cat-name" name="name" bind:value={catName} required class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
					</div>
					<div>
						<label for="cat-code" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">{t('finance.fields.categoryCode')}</label>
						<input id="cat-code" name="code" bind:value={catCode} class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
					</div>
					<label class="flex items-center gap-2.5 rounded-xl border border-stone bg-ash/30 px-3.5 py-2.5 text-body-sm text-ink cursor-pointer">
						<input type="checkbox" name="isPostProfitAllocation" bind:checked={catPostProfit} class="h-4 w-4 rounded border-stone accent-ink" />
						<span>{t('finance.fields.isPostProfitAllocation')}</span>
					</label>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5">
					<button type="button" disabled={submitting} onclick={() => (categoryModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('common.save')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Detail Modal -->
	{#if detailModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget) detailModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="detail-modal-title"
				class="w-full max-w-xl rounded-2xl bg-white border border-stone shadow-2xl max-h-[85vh] flex flex-col overflow-hidden my-auto"
			>
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex justify-between items-center gap-3 shrink-0">
					<h3 id="detail-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.detailTitle')}</h3>
					<button type="button" onclick={() => (detailModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<div class="p-6 overflow-y-auto space-y-4 custom-scrollbar">
					{#if detailLoading}
						<div class="space-y-3 animate-pulse">
							<div class="h-4 bg-ash rounded w-2/3"></div>
							<div class="h-4 bg-ash rounded w-1/2"></div>
							<div class="h-16 bg-ash/60 rounded-xl w-full"></div>
						</div>
					{:else if detailTx}
						<div class="space-y-2.5 text-body-sm">
							<div class="flex justify-between"><span class="text-secondary">{t('finance.table.txNumber')}</span><span class="font-mono font-bold text-ink">{detailTx.transactionNumber}</span></div>
							<div class="flex justify-between"><span class="text-secondary">{t('finance.table.type')}</span><span class="text-ink font-medium">{typeBadgeLabel(detailTx.type)}</span></div>
							<div class="flex justify-between"><span class="text-secondary">{t('finance.fields.account')}</span><span class="text-ink">{detailTx.pocketName}</span></div>
							<div class="flex justify-between"><span class="text-secondary">{t('finance.fields.netAmount')}</span><span class="font-mono tabular-nums">{fmt(detailTx.netAmount ?? detailTx.amount)}</span></div>
							{#if (detailTx.taxAmount ?? 0) > 0}
								<div class="flex justify-between"><span class="text-secondary">{detailTx.taxRateNameSnapshot || t('finance.fields.taxAmount')} ({detailTx.taxRatePercent}%)</span><span class="font-mono tabular-nums">{fmt(detailTx.taxAmount)}</span></div>
							{/if}
							<div class="flex justify-between font-bold border-t border-stone pt-2.5 text-ink"><span>{t('finance.table.amount')}</span><span class="font-mono tabular-nums">{fmt(detailTx.amount)}</span></div>
							{#if detailTx.items.length > 0}
								<div class="border-t border-stone pt-3 space-y-1.5">
									<div class="font-label-caps text-[10px] font-bold uppercase tracking-wider text-secondary">{t('finance.fields.lineItems')}</div>
									{#each detailTx.items as item}
										<div class="flex justify-between text-caption">
											<span class="text-ink">{item.description} ({item.quantity} × {fmt(item.unitPrice)})</span>
											<span class="font-mono tabular-nums text-ink">{fmt(item.lineTotal)}</span>
										</div>
									{/each}
								</div>
							{/if}
						</div>
					{/if}
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5 shrink-0">
					{#if detailTx && (detailTx.type === 'StandaloneSale' || detailTx.type === 'SaleRefund')}
						<a href="/app/finance/{detailTx.id}/receipt" class="h-9 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium inline-flex items-center gap-1.5">
							<span class="material-symbols-outlined text-[16px]" aria-hidden="true">receipt</span>
							<span>{t('finance.actions.printReceipt')}</span>
						</a>
					{/if}
					<button type="button" onclick={() => (detailModalOpen = false)} class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium cursor-pointer">{t('common.close')}</button>
				</div>
			</div>
		</div>
	{/if}

	<!-- Void Modal -->
	{#if voidModalTxId}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) voidModalTxId = null;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="void-tx-title"
				class="w-full max-w-md rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
			<form
				method="POST"
				action="?/voidTransaction"
				use:enhance={() => handleFormDone(() => (voidModalTxId = null))}
			>
				<input type="hidden" name="id" value={voidModalTxId} />
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3">
					<div class="min-w-0">
						<h3 id="void-tx-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.voidTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.voidSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (voidModalTxId = null)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<div class="p-6 space-y-3">
					{#if voidModalIsTicketPayment}
						<div class="rounded-xl border border-amber-200 bg-amber-50/80 p-3 text-xs text-amber-900 space-y-2">
							<p class="m-0 font-medium leading-relaxed">
								{t('finance.modals.voidTicketSyncWarning').replace('{ticketNumber}', voidModalTicketNumber ?? '')}
							</p>
							<label class="flex items-start gap-2 cursor-pointer select-none">
								<input
									type="checkbox"
									name="confirmTicketSync"
									bind:checked={voidConfirmTicketSync}
									required
									class="mt-0.5 rounded border-amber-400 accent-ink"
								/>
								<span class="font-semibold">{t('finance.modals.voidTicketSyncConfirm')}</span>
							</label>
						</div>
					{/if}
					<label for="void-tx-reason" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block leading-4">{t('finance.modals.voidReason')} *</label>
					<input id="void-tx-reason" name="reason" bind:value={voidReason} required class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5">
					<button type="button" disabled={submitting} onclick={() => (voidModalTxId = null)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting || (voidModalIsTicketPayment && !voidConfirmTicketSync)} class="h-10 px-4 rounded-button bg-error text-white hover:bg-error/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('finance.actions.voidTx')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	<!-- Close / Reopen Month Modals -->
	{#if closeMonthModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) closeMonthModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="close-month-title"
				class="w-full max-w-md rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
			<form
				method="POST"
				action="?/closeMonth"
				use:enhance={() => handleFormDone(() => (closeMonthModalOpen = false))}
			>
				<input type="hidden" name="year" value={reportYear} />
				<input type="hidden" name="month" value={reportMonth} />
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3">
					<div class="min-w-0">
						<h3 id="close-month-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.actions.closeMonth')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.closeSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (closeMonthModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<div class="p-6 space-y-3">
					<label for="close-month-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block leading-4">{t('finance.modals.closeNotes')}</label>
					<textarea id="close-month-notes" name="notes" bind:value={closeMonthNotes} rows="3" class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"></textarea>
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5">
					<button type="button" disabled={submitting} onclick={() => (closeMonthModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('finance.actions.closeMonth')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}

	{#if reopenMonthModalOpen}
		<div
			transition:fade={{ duration: 150 }}
			class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
			role="presentation"
			onclick={(e) => {
				if (e.target === e.currentTarget && !submitting) reopenMonthModalOpen = false;
			}}
		>
			<div
				role="dialog"
				aria-modal="true"
				aria-labelledby="reopen-month-title"
				class="w-full max-w-md rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
			>
			<form
				method="POST"
				action="?/reopenMonth"
				use:enhance={() => handleFormDone(() => (reopenMonthModalOpen = false))}
			>
				<input type="hidden" name="year" value={reportYear} />
				<input type="hidden" name="month" value={reportMonth} />
				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3">
					<div class="min-w-0">
						<h3 id="reopen-month-title" class="font-subheading text-[17px] font-bold text-ink truncate">{t('finance.modals.reopenTitle')}</h3>
						<p class="text-xs text-secondary mt-0.5">{t('finance.modals.reopenSubtitle')}</p>
					</div>
					<button type="button" disabled={submitting} onclick={() => (reopenMonthModalOpen = false)} aria-label={t('common.close')} class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>
				<div class="p-6 space-y-3">
					<label for="reopen-reason" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block leading-4">{t('finance.modals.reopenReason')} *</label>
					<input id="reopen-reason" name="reason" bind:value={reopenMonthReason} required class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
				</div>
				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5">
					<button type="button" disabled={submitting} onclick={() => (reopenMonthModalOpen = false)} class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer">{t('common.cancel')}</button>
					<button type="submit" disabled={submitting} class="h-10 px-4 rounded-button bg-warning text-white hover:bg-warning/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
						{#if submitting}<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>{/if}
						<span>{t('finance.actions.reopenMonth')}</span>
					</button>
				</div>
			</form>
			</div>
		</div>
	{/if}
{/if}
