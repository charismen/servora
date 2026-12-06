<script lang="ts">
	import { createTranslator, formatCurrency, type Locale } from '$lib/i18n';
	import { apiAssetUrl } from '$lib/media';
	import type { MonthlyDistributionData, MonthlyFinancialReport } from '$lib/types/finance';
	import type { ShopProfileSettings } from '$lib/types/settings';

	let {
		report,
		distribution = null,
		shopProfile = null,
		preparedByName = '',
		locale,
		currencyCode,
		printable = false
	}: {
		report: MonthlyFinancialReport;
		distribution?: MonthlyDistributionData | null;
		shopProfile?: ShopProfileSettings | null;
		preparedByName: string;
		locale: Locale;
		currencyCode: string;
		printable?: boolean;
	} = $props();

	const t = $derived(createTranslator(locale));
	const shopName = $derived(shopProfile?.shopName?.trim() || t('brand.name'));
	const logoUrl = $derived(apiAssetUrl(shopProfile?.logoUrl));
	const distLines = $derived(distribution?.currentRun?.lines ?? distribution?.preview?.lines ?? []);
	const distBase = $derived(distribution?.currentRun?.distributableBaseAmount ?? distribution?.preview?.distributableBaseAmount ?? 0);
	const distOwnerPool = $derived(distribution?.currentRun?.ownerPoolAmount ?? distribution?.preview?.ownerPoolAmount ?? 0);
	const fmt = (val: number | null | undefined) => formatCurrency(val ?? 0, locale, currencyCode);

	const todayFormatted = $derived(
		new Intl.DateTimeFormat(locale === 'id' ? 'id-ID' : 'en-US', {
			year: 'numeric',
			month: 'short',
			day: 'numeric'
		}).format(new Date())
	);
</script>

<svelte:head>
	{#if printable}
		{@html '<style id="monthly-report-print-page">@media print { @page { size: A4 landscape; margin: 10mm 12mm; } }</style>'}
	{/if}
</svelte:head>

<article class="monthly-report-doc bg-white text-ink space-y-5 text-[11px] leading-snug">
	<header class="flex items-start justify-between gap-6 border-b-2 border-ink pb-4">
		<div class="flex items-start gap-3 min-w-0">
			{#if logoUrl}
				<img src={logoUrl} alt={shopName} class="h-12 w-12 shrink-0 object-contain rounded border border-stone/70 p-0.5 bg-white" />
			{/if}
			<div class="space-y-0.5 min-w-0">
				<h1 class="text-xl font-bold tracking-tight text-ink uppercase m-0">{shopName}</h1>
				{#if shopProfile?.address}
					<p class="text-[10.5px] text-secondary whitespace-pre-line m-0 max-w-md">{shopProfile.address}</p>
				{/if}
				<p class="text-[10.5px] font-mono text-secondary m-0">
					{#if shopProfile?.phoneNumber}Tel: {shopProfile.phoneNumber}{/if}
					{#if shopProfile?.email} · {shopProfile.email}{/if}
					{#if shopProfile?.taxEnabled && shopProfile?.taxRegistrationNumber} · {shopProfile.taxLabel || 'Tax'} ID: {shopProfile.taxRegistrationNumber}{/if}
				</p>
			</div>
		</div>

		<div class="text-right space-y-1 shrink-0">
			<div class="inline-block rounded border border-stone bg-ash/70 px-2.5 py-0.5 text-[10px] font-bold uppercase tracking-wider text-ink">
				{t('finance.tabs.report')}
			</div>
			<div class="text-sm font-mono font-bold text-ink tabular-nums">
				{t('finance.report.periodLabel')}: {report.monthLabel}
			</div>
			<div class="text-[10px] text-secondary font-mono space-x-1.5">
				<span>{report.isClosed ? t('finance.report.periodClosed') : t('finance.report.periodOpen')}</span>
				<span>·</span>
				<span>{report.ledgerBalanced ? t('finance.report.ledgerBalanced') : t('finance.report.ledgerOutOfBalance')}</span>
				<span>·</span>
				<span>{currencyCode}</span>
			</div>
			<div class="text-[10px] text-secondary">
				{todayFormatted} · {preparedByName}
			</div>
		</div>
	</header>

	<section class="grid grid-cols-5 gap-2">
		<div class="rounded border border-stone p-2.5 bg-ash/20">
			<div class="text-[9.5px] uppercase text-secondary font-semibold">{t('finance.types.TicketSale')} + {t('finance.types.StandaloneSale')}</div>
			<div class="text-sm font-mono font-bold text-emerald-700 mt-0.5">{fmt(report.pnl.netRevenue)}</div>
		</div>
		<div class="rounded border border-stone p-2.5 bg-ash/20">
			<div class="text-[9.5px] uppercase text-secondary font-semibold">{t('organization.monthOutflows')}</div>
			<div class="text-sm font-mono font-bold text-rose-700 mt-0.5">{fmt(report.pnl.totalOperatingOutflows)}</div>
		</div>
		<div class="rounded border border-stone p-2.5 bg-ash/20">
			<div class="text-[9.5px] uppercase text-secondary font-semibold">{t('organization.monthNetCashflow')}</div>
			<div class="text-sm font-mono font-bold mt-0.5 {report.pnl.netCashflow < 0 ? 'text-rose-700' : 'text-emerald-700'}">{fmt(report.pnl.netCashflow)}</div>
		</div>
		<div class="rounded border border-stone p-2.5 bg-ash/20">
			<div class="text-[9.5px] uppercase text-secondary font-semibold">{t('finance.summary.totalBalance')}</div>
			<div class="text-sm font-mono font-bold text-ink mt-0.5">{fmt(report.closingTotalBalance)}</div>
		</div>
		<div class="rounded border border-stone p-2.5 bg-ash/20">
			<div class="text-[9.5px] uppercase text-secondary font-semibold">{t('finance.report.netTaxPayable')}</div>
			<div class="text-sm font-mono font-bold text-ink mt-0.5">{fmt(report.taxSummary?.netTaxPayable ?? 0)}</div>
		</div>
	</section>

	<section class="grid grid-cols-2 gap-4">
		<div class="border border-stone rounded p-3 space-y-1.5">
			<h2 class="text-xs font-bold uppercase tracking-wider text-ink border-b border-stone pb-1 m-0">{t('finance.report.pnlTitle')}</h2>
			<div class="space-y-1 font-mono tabular-nums text-[10.5px]">
				<div class="flex justify-between"><span>{t('finance.types.TicketSale')}</span><span>{fmt(report.pnl.ticketSalesRevenue)}</span></div>
				<div class="flex justify-between"><span>{t('finance.types.StandaloneSale')}</span><span>{fmt(report.pnl.standaloneSalesRevenue)}</span></div>
				<div class="flex justify-between text-rose-700"><span>{t('finance.types.SaleRefund')}</span><span>-{fmt(report.pnl.refundsTotal)}</span></div>
				<div class="flex justify-between font-bold border-t border-stone pt-1"><span>{t('organization.monthNetRevenue')}</span><span>{fmt(report.pnl.netRevenue)}</span></div>
				<div class="flex justify-between"><span>{t('finance.types.Purchase')}</span><span>-{fmt(report.pnl.purchasesTotal)}</span></div>
				<div class="flex justify-between"><span>{t('finance.types.Cost')}</span><span>-{fmt(report.pnl.costsTotal)}</span></div>
				<div class="flex justify-between"><span>{t('finance.types.Payroll')}</span><span>-{fmt(report.pnl.payrollPaidTotal)}</span></div>
				<div class="flex justify-between font-bold border-t border-stone pt-1"><span>{t('organization.monthNetCashflow')}</span><span>{fmt(report.pnl.netCashflow)}</span></div>
				<div class="flex justify-between"><span>{t('finance.report.cogsAccrual')}</span><span>-{fmt(report.pnl.totalCogs ?? 0)}</span></div>
				<div class="flex justify-between font-bold"><span>{t('finance.report.accrualOperatingProfit')}</span><span>{fmt(report.pnl.accrualOperatingProfit ?? 0)}</span></div>
			</div>
		</div>

		<div class="space-y-4">
			{#if report.taxSummary}
				<div class="border border-stone rounded p-3 space-y-1.5">
					<h2 class="text-xs font-bold uppercase tracking-wider text-ink border-b border-stone pb-1 m-0">{t('finance.report.taxSummaryTitle')}</h2>
					<div class="space-y-1 font-mono tabular-nums text-[10.5px]">
						<div class="flex justify-between"><span>{t('finance.report.outputTaxCollected')}</span><span>{fmt(report.taxSummary.outputTaxCollected)}</span></div>
						<div class="flex justify-between text-rose-700"><span>{t('finance.report.outputTaxRefunded')}</span><span>-{fmt(report.taxSummary.outputTaxRefunded)}</span></div>
						<div class="flex justify-between"><span>{t('finance.report.netOutputTax')}</span><span>{fmt(report.taxSummary.netOutputTax)}</span></div>
						<div class="flex justify-between"><span>{t('finance.report.inputTaxPaid')}</span><span>{fmt(report.taxSummary.inputTaxPaid)}</span></div>
						<div class="flex justify-between font-bold border-t border-stone pt-1"><span>{t('finance.report.netTaxPayable')}</span><span>{fmt(report.taxSummary.netTaxPayable)}</span></div>
					</div>
				</div>
			{/if}

			<div class="border border-stone rounded p-3 space-y-1.5">
				<h2 class="text-xs font-bold uppercase tracking-wider text-ink border-b border-stone pb-1 m-0">{t('finance.report.costsByCategory')}</h2>
				{#each report.costsByCategory as cat}
					<div class="flex justify-between font-mono text-[10.5px] tabular-nums">
						<span>{cat.categoryName} ({cat.transactionCount})</span>
						<span>{fmt(cat.totalAmount)}</span>
					</div>
				{/each}
			</div>
		</div>
	</section>

	<section class="border border-stone rounded p-3 space-y-2">
		<h2 class="text-xs font-bold uppercase tracking-wider text-ink border-b border-stone pb-1 m-0">{t('finance.report.pocketReconciliation')}</h2>
		<table class="w-full text-left font-mono text-[10px] tabular-nums">
			<thead class="border-b border-stone text-secondary uppercase">
				<tr>
					<th class="py-1">{t('finance.fields.accountName')}</th>
					<th class="py-1 text-right">{t('finance.fields.openingBalance')}</th>
					<th class="py-1 text-right">{t('finance.report.inflowsShort')}</th>
					<th class="py-1 text-right">{t('finance.report.outflowsShort')}</th>
					<th class="py-1 text-right">{t('finance.report.closingShort')}</th>
				</tr>
			</thead>
			<tbody class="divide-y divide-stone/50">
				{#each report.pocketRows as row}
					<tr>
						<td class="py-1 font-sans font-medium text-ink">{row.pocketName}</td>
						<td class="py-1 text-right">{fmt(row.openingBalance)}</td>
						<td class="py-1 text-right text-emerald-700">{fmt(row.totalInflows)}</td>
						<td class="py-1 text-right text-rose-700">{fmt(row.totalOutflows)}</td>
						<td class="py-1 text-right font-bold">{fmt(row.closingBalance)}</td>
					</tr>
				{/each}
			</tbody>
		</table>
	</section>

	{#if distLines.length > 0}
		<section class="border border-stone rounded p-3 space-y-1.5">
			<div class="flex justify-between items-center border-b border-stone pb-1">
				<h2 class="text-xs font-bold uppercase tracking-wider text-ink m-0">{t('finance.distribution.title')}</h2>
				<span class="font-mono text-[10px]">{t('finance.distribution.ownerPool')}: {fmt(distOwnerPool)} · Base: {fmt(distBase)}</span>
			</div>
			{#each distLines as line}
				<div class="flex justify-between font-mono text-[10.5px] tabular-nums">
					<span class="font-sans">{line.label} ({line.lineKind})</span>
					<span>{fmt(line.finalAmount)}</span>
				</div>
			{/each}
		</section>
	{/if}
</article>
