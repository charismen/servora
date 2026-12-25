<script lang="ts">
	import { createTranslator, formatCurrency, formatDate, type Locale } from '$lib/i18n';
	import { apiAssetUrl } from '$lib/media';
	import { normalizeReceiptPaperFormat, type ReceiptPaperFormat } from '$lib/types/settings';
	import { formatDisplayPhoneNumber } from '$lib/utils/phone';
	import type { PaperFormat, SaleReceipt } from '$lib/types/finance';

	let {
		receipt,
		locale,
		printable = false,
		paperFormat = 'a4_half',
		onHalfA4OverflowChange
	}: {
		receipt: SaleReceipt;
		locale: Locale;
		printable?: boolean;
		paperFormat?: ReceiptPaperFormat | PaperFormat | string;
		onHalfA4OverflowChange?: (exceeds: boolean) => void;
	} = $props();

	const t = $derived(createTranslator(locale));
	const normalizedFormat = $derived(normalizeReceiptPaperFormat(paperFormat || receipt.defaultPaperFormat));
	const isThermal = $derived(normalizedFormat === 'thermal' || normalizedFormat === 'thermal_58');
	const isThermal58 = $derived(normalizedFormat === 'thermal_58');
	const isDotMatrix = $derived(normalizedFormat === 'dotmatrix_full' || normalizedFormat === 'dotmatrix_prs');
	const isDotMatrixPrs = $derived(normalizedFormat === 'dotmatrix_prs');
	const billingItemCount = $derived(receipt.items.length);
	const isCompactHalfA4 = $derived(normalizedFormat === 'a4_half' && billingItemCount > 4);
	const isCompactPrs = $derived(isDotMatrixPrs && billingItemCount > 4);

	let halfA4SectionEl = $state<HTMLElement | null>(null);
	let exceedsHalfA4 = $state(false);

	$effect(() => {
		const el = halfA4SectionEl;
		if (normalizedFormat !== 'a4_half' || !el) {
			exceedsHalfA4 = false;
			onHalfA4OverflowChange?.(false);
			return;
		}

		const measure = () => {
			const rect = el.getBoundingClientRect();
			const exceeds = rect.width >= 680 && rect.height > 568;
			exceedsHalfA4 = exceeds;
			onHalfA4OverflowChange?.(exceeds);
		};

		measure();
		const observer = new ResizeObserver(measure);
		observer.observe(el);

		return () => {
			observer.disconnect();
		};
	});

	const logoUrl = $derived(apiAssetUrl(receipt.logoUrl));
	const displayShopPhone = $derived(
		formatDisplayPhoneNumber(receipt.phoneNumber, receipt.maskPhoneCountryCode ?? false, receipt.countryCode)
	);
	const displayShopWhatsApp = $derived(
		formatDisplayPhoneNumber(receipt.whatsAppNumber, receipt.maskWhatsAppCountryCode ?? false, receipt.countryCode)
	);
	const displayCustomerPhone = $derived(
		formatDisplayPhoneNumber(receipt.customerPhone, receipt.maskPhoneCountryCode ?? false, receipt.countryCode)
	);
	const currencyCode = $derived(receipt.currencyCode || 'IDR');
	const isRefund = $derived(receipt.type === 'SaleRefund' || receipt.type === 'TicketRefund');
	const docTitle = $derived(isRefund ? t('finance.receipt.refundTitle') : t('finance.receipt.title'));
	const customerDisplay = $derived(receipt.customerName?.trim() || t('finance.fields.customerName'));

	const pageSizeCss = $derived.by(() => {
		switch (normalizedFormat) {
			case 'dotmatrix_full':
				return '241mm 279mm';
			case 'dotmatrix_prs':
				return '241mm 140mm';
			case 'thermal_58':
				return '58mm auto';
			case 'thermal':
				return '80mm auto';
			case 'a4_half':
			default:
				return 'A4 portrait';
		}
	});

	const dynamicPrintPageStyle = $derived(
		`<style id="sale-receipt-dynamic-page">@media print { @page { size: ${pageSizeCss}; margin: ${isThermal ? '2mm' : '0'}; } }</style>`
	);

	const showTax = $derived(
		(receipt.showTaxBreakdown ?? true) && ((receipt.taxAmount ?? 0) > 0 || Boolean(receipt.taxRateName))
	);
</script>

<svelte:head>
	{#if printable}
		{@html dynamicPrintPageStyle}
	{/if}
</svelte:head>

{#if isThermal}
	<section
		class="sale-receipt-print receipt-thermal {isThermal58 ? 'receipt-thermal-58 max-w-[250px] p-3.5 text-[11px]' : 'max-w-[360px] p-5 text-[12px]'} mx-auto w-full bg-white border border-stone/80 rounded-xl shadow-md print:border-0 print:p-0 print:max-w-none print:shadow-none leading-relaxed text-primary"
	>
		<div class="text-center space-y-1 pb-3 border-b border-dashed border-stone">
			{#if logoUrl}
				<img class="h-11 w-11 mx-auto object-contain mb-1" src={logoUrl} alt={receipt.shopName} />
			{/if}
			<h1 class="{isThermal58 ? 'text-[14px]' : 'text-[16px]'} font-bold text-primary m-0">{receipt.shopName}</h1>
			{#if receipt.address}
				<p class="text-[11px] text-secondary whitespace-pre-line leading-tight m-0">{receipt.address}</p>
			{/if}
			<p class="text-[11px] text-secondary font-mono m-0">
				{#if receipt.showPhoneNumber && displayShopPhone}{displayShopPhone}{/if}
				{#if receipt.showPhoneNumber && displayShopPhone && displayShopWhatsApp} · {/if}
				{#if displayShopWhatsApp}WA: {displayShopWhatsApp}{/if}
			</p>
			{#if (receipt.showTaxRegistrationNumber ?? true) && receipt.taxRegistrationNumber}
				<p class="text-[10.5px] font-mono text-secondary m-0">{t('settings.tax.taxRegNumber')}: {receipt.taxRegistrationNumber}</p>
			{/if}
		</div>

		<div class="text-center py-2.5 border-b border-dashed border-stone space-y-0.5">
			<span class="text-[10px] uppercase tracking-widest text-secondary font-bold block">{docTitle}</span>
			<div class="font-mono {isThermal58 ? 'text-[14px]' : 'text-[17px]'} font-bold tracking-wider text-primary">{receipt.transactionNumber}</div>
			<div class="text-[11px] text-secondary tabular-nums">{formatDate(receipt.transactionDate, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
		</div>

		{#if receipt.isVoided}
			<div class="my-2 border border-rose-300 bg-rose-50 px-2.5 py-1.5 text-center text-[11px] font-bold uppercase text-rose-800 print:border-black print:bg-white print:text-black">
				VOID
				{#if receipt.voidReason}
					<div class="font-normal normal-case text-[10px] mt-0.5">{receipt.voidReason}</div>
				{/if}
			</div>
		{/if}

		<div class="py-2 border-b border-dashed border-stone space-y-1 text-[11px]">
			<div class="flex justify-between gap-2">
				<span class="text-secondary">{t('finance.fields.customer')}:</span>
				<span class="font-semibold text-primary text-right">{customerDisplay}</span>
			</div>
			{#if receipt.showPhoneNumber && displayCustomerPhone}
				<div class="flex justify-between gap-2">
					<span class="text-secondary">{t('receipt.phone')}:</span>
					<span class="font-mono text-primary text-right">{displayCustomerPhone}</span>
				</div>
			{/if}
			<div class="flex justify-between gap-2">
				<span class="text-secondary">{t('finance.fields.account')}:</span>
				<span class="font-medium text-primary text-right">{receipt.pocketName}</span>
			</div>
			<div class="flex justify-between gap-2">
				<span class="text-secondary">{t('finance.types.' + receipt.type)}:</span>
				<span class="font-mono text-primary text-right">{receipt.cashierName}</span>
			</div>
			{#if receipt.referenceNumber}
				<div class="flex justify-between gap-2">
					<span class="text-secondary">{t('finance.fields.reference')}:</span>
					<span class="font-mono text-primary text-right">{receipt.referenceNumber}</span>
				</div>
			{/if}
		</div>

		{#if receipt.items.length > 0}
			<div class="py-2.5 border-b border-dashed border-stone space-y-1.5 text-[11px]">
				{#each receipt.items as item}
					<div class="space-y-0.5">
						<div class="font-medium text-primary flex justify-between gap-2">
							<span>{item.description}</span>
							{#if item.isTaxExempt}
								<span class="text-[9.5px] font-mono uppercase text-secondary">[{t('finance.fields.taxExemptLine')}]</span>
							{/if}
						</div>
						<div class="flex justify-between text-secondary font-mono tabular-nums">
							<span>{item.quantity} × {formatCurrency(item.unitPrice, locale, currencyCode)}</span>
							<span class="text-primary font-semibold">{formatCurrency(item.lineTotal, locale, currencyCode)}</span>
						</div>
					</div>
				{/each}
			</div>
		{/if}

		<div class="py-2.5 space-y-1 text-[11px] font-mono tabular-nums">
			<div class="flex justify-between">
				<span class="text-secondary">{t('finance.fields.subtotal')}</span>
				<span>{formatCurrency(receipt.subtotalAmount, locale, currencyCode)}</span>
			</div>
			{#if receipt.discountAmount > 0}
				<div class="flex justify-between text-rose-700">
					<span>{t('finance.fields.discount')}</span>
					<span>-{formatCurrency(receipt.discountAmount, locale, currencyCode)}</span>
				</div>
			{/if}
			{#if receipt.shippingAmount > 0}
				<div class="flex justify-between">
					<span>{t('finance.fields.shipping')}</span>
					<span>{formatCurrency(receipt.shippingAmount, locale, currencyCode)}</span>
				</div>
			{/if}
			{#if showTax}
				<div class="flex justify-between">
					<span class="text-secondary">{t('finance.fields.netAmount')}</span>
					<span>{formatCurrency(receipt.netAmount ?? receipt.totalAmount, locale, currencyCode)}</span>
				</div>
				<div class="flex justify-between">
					<span class="text-secondary">
						{receipt.taxRateName || t('finance.fields.taxAmount')} ({receipt.taxRatePercent ?? 0}%{receipt.taxCalculationMode === 'Inclusive' ? ' incl.' : ''})
					</span>
					<span>{formatCurrency(receipt.taxAmount ?? 0, locale, currencyCode)}</span>
				</div>
			{/if}
			<div class="flex justify-between border-t border-dashed border-stone pt-1.5 text-[13px] font-bold text-primary">
				<span>{t('finance.fields.grandTotal')}</span>
				<span>{formatCurrency(receipt.totalAmount, locale, currencyCode)}</span>
			</div>
		</div>

		{#if receipt.notes}
			<div class="pt-2 border-t border-dashed border-stone text-[10.5px] text-secondary whitespace-pre-line">{receipt.notes}</div>
		{/if}
		{#if receipt.receiptFooter}
			<div class="pt-3 mt-2 border-t border-dashed border-stone text-center text-[10.5px] text-secondary whitespace-pre-line">{receipt.receiptFooter}</div>
		{/if}
	</section>
{:else if isDotMatrix}
	<!-- Continuous Form Dot Matrix (Full 9.5×11" or PRS 9.5×5.5") -->
	<section
		class="sale-receipt-print receipt-dotmatrix {isDotMatrixPrs ? 'receipt-dotmatrix-prs' : 'receipt-dotmatrix-full'} mx-auto w-full max-w-[860px] bg-white border border-black p-5 print:border-0 print:max-w-none print:shadow-none font-mono text-black {isCompactPrs ? 'text-[11px] leading-[1.3]' : isDotMatrixPrs ? 'text-[12px] leading-[1.35]' : 'text-[13px] leading-[1.4]'}"
	>
		<header class="flex items-start justify-between gap-4 border-b-[1.5px] border-black pb-2.5">
			<div class="min-w-0 space-y-0.5">
				<h1 class="{isDotMatrixPrs ? 'text-[16px]' : 'text-[18px]'} font-bold uppercase m-0">{receipt.shopName}</h1>
				{#if receipt.address}
					<p class="m-0 whitespace-pre-line">{receipt.address}</p>
				{/if}
				<p class="m-0">
					{#if receipt.showPhoneNumber && displayShopPhone}{t('receipt.phone')}: {displayShopPhone}{/if}
					{#if receipt.showPhoneNumber && displayShopPhone && displayShopWhatsApp} | {/if}
					{#if displayShopWhatsApp}WA: {displayShopWhatsApp}{/if}
				</p>
				{#if (receipt.showTaxRegistrationNumber ?? true) && receipt.taxRegistrationNumber}
					<p class="m-0">{t('settings.tax.taxRegNumber')}: {receipt.taxRegistrationNumber}</p>
				{/if}
			</div>
			<div class="text-right shrink-0 space-y-0.5">
				<div class="font-bold uppercase border border-black px-2 py-0.5 inline-block">{docTitle}</div>
				<div class="font-bold {isDotMatrixPrs ? 'text-[15px]' : 'text-[17px]'}">{receipt.transactionNumber}</div>
				<div>{formatDate(receipt.transactionDate, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
			</div>
		</header>

		{#if receipt.isVoided}
			<div class="my-2 border-[1.5px] border-black px-2.5 py-1 text-center font-bold uppercase">
				VOID {receipt.voidReason ? `— ${receipt.voidReason}` : ''}
			</div>
		{/if}

		<div class="grid grid-cols-2 sm:grid-cols-4 gap-2 border-b border-black py-2">
			<div><span class="font-bold">{t('finance.fields.customer')}:</span> {customerDisplay}</div>
			<div><span class="font-bold">{t('finance.fields.account')}:</span> {receipt.pocketName}</div>
			<div><span class="font-bold">{t('finance.fields.reference')}:</span> {receipt.referenceNumber || '—'}</div>
			<div><span class="font-bold">{t('receipt.phone')}:</span> {displayCustomerPhone || '—'}</div>
		</div>

		{#if receipt.items.length > 0}
			<div class="mt-2.5">
				<table class="w-full border-collapse border-[1.5px] border-black">
					<thead>
						<tr class="border-b border-black text-left">
							<th class="border-r border-black {isCompactPrs ? 'px-2 py-0.5 text-[11px]' : isDotMatrixPrs ? 'px-2 py-1 text-[12px]' : 'px-2.5 py-1.5 text-[13px]'} font-bold">{t('finance.fields.description')}</th>
							<th class="border-r border-black {isCompactPrs ? 'px-2 py-0.5 text-[11px]' : isDotMatrixPrs ? 'px-2 py-1 text-[12px]' : 'px-2.5 py-1.5 text-[13px]'} font-bold text-right w-14 whitespace-nowrap">{t('finance.fields.quantity')}</th>
							<th class="border-r border-black {isCompactPrs ? 'px-2 py-0.5 text-[11px]' : isDotMatrixPrs ? 'px-2 py-1 text-[12px]' : 'px-2.5 py-1.5 text-[13px]'} font-bold text-right whitespace-nowrap">{t('finance.fields.unitPrice')}</th>
							<th class="{isCompactPrs ? 'px-2 py-0.5 text-[11px]' : isDotMatrixPrs ? 'px-2 py-1 text-[12px]' : 'px-2.5 py-1.5 text-[13px]'} font-bold text-right whitespace-nowrap">{t('finance.fields.grandTotal')}</th>
						</tr>
					</thead>
					<tbody>
						{#each receipt.items as item}
							<tr class="border-b border-black">
								<td class="border-r border-black {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">
									{item.description}
									{#if item.inventorySku} ({item.inventorySku}){/if}
									{#if item.isTaxExempt} [{t('finance.fields.taxExemptLine')}]{/if}
								</td>
								<td class="border-r border-black text-right tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{item.quantity}</td>
								<td class="border-r border-black text-right tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{formatCurrency(item.unitPrice, locale, currencyCode)}</td>
								<td class="text-right font-bold tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{formatCurrency(item.lineTotal, locale, currencyCode)}</td>
							</tr>
						{/each}
					</tbody>
				</table>
			</div>
		{/if}

		<div class="mt-2.5 flex justify-end">
			<div class="w-full max-w-xs space-y-0.5 tabular-nums">
				<div class="flex justify-between"><span>{t('finance.fields.subtotal')}</span><span>{formatCurrency(receipt.subtotalAmount, locale, currencyCode)}</span></div>
				{#if receipt.discountAmount > 0}
					<div class="flex justify-between"><span>{t('finance.fields.discount')}</span><span>-{formatCurrency(receipt.discountAmount, locale, currencyCode)}</span></div>
				{/if}
				{#if receipt.shippingAmount > 0}
					<div class="flex justify-between"><span>{t('finance.fields.shipping')}</span><span>{formatCurrency(receipt.shippingAmount, locale, currencyCode)}</span></div>
				{/if}
				{#if showTax}
					<div class="flex justify-between"><span>{t('finance.fields.netAmount')}</span><span>{formatCurrency(receipt.netAmount ?? receipt.totalAmount, locale, currencyCode)}</span></div>
					<div class="flex justify-between"><span>{receipt.taxRateName || t('finance.fields.taxAmount')} ({receipt.taxRatePercent ?? 0}%)</span><span>{formatCurrency(receipt.taxAmount ?? 0, locale, currencyCode)}</span></div>
				{/if}
				<div class="flex justify-between border-t-[1.5px] border-black pt-1 font-bold text-[14px]">
					<span>{t('finance.fields.grandTotal')}</span>
					<span>{formatCurrency(receipt.totalAmount, locale, currencyCode)}</span>
				</div>
			</div>
		</div>

		{#if receipt.notes || receipt.receiptFooter}
			<footer class="mt-2.5 border-t border-black pt-2 space-y-0.5 whitespace-pre-line">
				{#if receipt.notes}<div>{receipt.notes}</div>{/if}
				{#if receipt.receiptFooter}<div class="text-center">{receipt.receiptFooter}</div>{/if}
			</footer>
		{/if}
	</section>
{:else}
	<!-- Half A4 Sheet Receipt (expands automatically to full A4 when content overflows 148mm) -->
	<section
		bind:this={halfA4SectionEl}
		class="sale-receipt-print receipt-a4 mx-auto w-full max-w-[820px] bg-white border border-stone rounded-2xl {isCompactHalfA4 ? 'p-4 sm:p-5 space-y-3 text-[12px]' : 'p-6 sm:p-8 space-y-5 text-body-sm'} shadow-sm print:border-0 print:rounded-none print:max-w-none print:shadow-none text-primary {exceedsHalfA4 ? 'receipt-a4-expanded' : ''}"
	>
		<header class="flex items-start justify-between gap-6 border-b-2 border-ink {isCompactHalfA4 ? 'pb-2.5' : 'pb-4'}">
			<div class="flex items-start gap-3">
				{#if logoUrl}
					<img class="{isCompactHalfA4 ? 'h-11 w-11' : 'h-14 w-14'} object-contain rounded border border-stone/70 p-0.5 bg-white" src={logoUrl} alt={receipt.shopName} />
				{/if}
				<div class="space-y-0.5">
					<h1 class="{isCompactHalfA4 ? 'text-base' : 'text-lg'} font-bold text-ink uppercase m-0">{receipt.shopName}</h1>
					{#if receipt.address}
						<p class="text-caption text-secondary whitespace-pre-line max-w-sm m-0">{receipt.address}</p>
					{/if}
					<p class="text-caption font-mono text-secondary m-0">
						{#if receipt.showPhoneNumber && displayShopPhone}{displayShopPhone}{/if}
						{#if receipt.showPhoneNumber && displayShopPhone && displayShopWhatsApp} · {/if}
						{#if displayShopWhatsApp}WA: {displayShopWhatsApp}{/if}
					</p>
					{#if (receipt.showTaxRegistrationNumber ?? true) && receipt.taxRegistrationNumber}
						<p class="text-caption font-mono text-secondary m-0">{t('settings.tax.taxRegNumber')}: {receipt.taxRegistrationNumber}</p>
					{/if}
				</div>
			</div>

			<div class="text-right space-y-1 shrink-0">
				<span class="inline-block rounded bg-ash px-2.5 py-0.5 text-[11px] font-bold uppercase tracking-wider text-ink">{docTitle}</span>
				<div class="font-mono {isCompactHalfA4 ? 'text-base' : 'text-lg'} font-bold text-ink">{receipt.transactionNumber}</div>
				<div class="text-caption text-secondary">{formatDate(receipt.transactionDate, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
			</div>
		</header>

		{#if receipt.isVoided}
			<div class="rounded-lg border border-rose-300 bg-rose-50 px-4 py-2 text-center font-bold uppercase text-rose-800">
				VOID {receipt.voidReason ? `— ${receipt.voidReason}` : ''}
			</div>
		{/if}

		<div class="grid grid-cols-2 sm:grid-cols-4 gap-3 rounded-xl border border-stone bg-ash/30 {isCompactHalfA4 ? 'p-2.5' : 'p-3.5'} text-caption">
			<div>
				<div class="text-secondary uppercase text-[10px] font-semibold">{t('finance.fields.customer')}</div>
				<div class="font-semibold text-ink mt-0.5">{customerDisplay}</div>
			</div>
			<div>
				<div class="text-secondary uppercase text-[10px] font-semibold">{t('finance.fields.account')}</div>
				<div class="font-semibold text-ink mt-0.5">{receipt.pocketName}</div>
			</div>
			<div>
				<div class="text-secondary uppercase text-[10px] font-semibold">{t('finance.fields.reference')}</div>
				<div class="font-mono text-ink mt-0.5">{receipt.referenceNumber || '—'}</div>
			</div>
			<div>
				<div class="text-secondary uppercase text-[10px] font-semibold">{t('finance.types.' + receipt.type)}</div>
				<div class="text-ink mt-0.5">{receipt.cashierName}</div>
			</div>
		</div>

		{#if receipt.items.length > 0}
			<table class="w-full text-left border border-stone rounded-lg overflow-hidden">
				<thead class="bg-ash/50 text-caption uppercase text-secondary border-b border-stone">
					<tr>
						<th class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'}">{t('finance.fields.description')}</th>
						<th class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'} text-right">{t('finance.fields.quantity')}</th>
						<th class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'} text-right">{t('finance.fields.unitPrice')}</th>
						<th class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'} text-right">{t('finance.fields.grandTotal')}</th>
					</tr>
				</thead>
				<tbody class="divide-y divide-stone/60">
					{#each receipt.items as item}
						<tr>
							<td class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'}">
								<span class="font-medium text-ink">{item.description}</span>
								{#if item.inventorySku}
									<span class="ml-1.5 text-caption font-mono text-secondary">({item.inventorySku})</span>
								{/if}
								{#if item.isTaxExempt}
									<span class="ml-1.5 rounded bg-ash px-1.5 py-0.5 text-[10px] text-secondary">{t('finance.fields.taxExemptLine')}</span>
								{/if}
							</td>
							<td class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'} text-right font-mono tabular-nums">{item.quantity}</td>
							<td class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'} text-right font-mono tabular-nums">{formatCurrency(item.unitPrice, locale, currencyCode)}</td>
							<td class="{isCompactHalfA4 ? 'px-2.5 py-1.5' : 'px-3 py-2'} text-right font-mono font-semibold tabular-nums">{formatCurrency(item.lineTotal, locale, currencyCode)}</td>
						</tr>
					{/each}
				</tbody>
			</table>
		{/if}

		<div class="flex justify-end">
			<div class="w-full max-w-xs space-y-1 font-mono {isCompactHalfA4 ? 'text-[12px]' : 'text-body-sm'} tabular-nums">
				<div class="flex justify-between text-secondary">
					<span>{t('finance.fields.subtotal')}</span>
					<span>{formatCurrency(receipt.subtotalAmount, locale, currencyCode)}</span>
				</div>
				{#if receipt.discountAmount > 0}
					<div class="flex justify-between text-rose-700">
						<span>{t('finance.fields.discount')}</span>
						<span>-{formatCurrency(receipt.discountAmount, locale, currencyCode)}</span>
					</div>
				{/if}
				{#if receipt.shippingAmount > 0}
					<div class="flex justify-between text-secondary">
						<span>{t('finance.fields.shipping')}</span>
						<span>{formatCurrency(receipt.shippingAmount, locale, currencyCode)}</span>
					</div>
				{/if}
				{#if showTax}
					<div class="flex justify-between text-secondary">
						<span>{t('finance.fields.netAmount')}</span>
						<span>{formatCurrency(receipt.netAmount ?? receipt.totalAmount, locale, currencyCode)}</span>
					</div>
					<div class="flex justify-between text-secondary">
						<span>{receipt.taxRateName || t('finance.fields.taxAmount')} ({receipt.taxRatePercent ?? 0}%)</span>
						<span>{formatCurrency(receipt.taxAmount ?? 0, locale, currencyCode)}</span>
					</div>
				{/if}
				<div class="flex justify-between border-t-2 border-ink pt-1.5 text-base font-bold text-ink">
					<span>{t('finance.fields.grandTotal')}</span>
					<span>{formatCurrency(receipt.totalAmount, locale, currencyCode)}</span>
				</div>
			</div>
		</div>

		{#if receipt.notes || receipt.receiptFooter}
			<footer class="border-t border-stone pt-2.5 text-caption text-secondary space-y-1 whitespace-pre-line">
				{#if receipt.notes}<div>{receipt.notes}</div>{/if}
				{#if receipt.receiptFooter}<div class="text-center pt-1">{receipt.receiptFooter}</div>{/if}
			</footer>
		{/if}
	</section>
{/if}

{#if printable}
	<style>
		@media print {
			:global(body) {
				background: #ffffff !important;
			}
			.sale-receipt-print.receipt-a4 {
				width: 210mm;
				padding: 8mm 10mm !important;
				box-shadow: none !important;
				border: none !important;
			}
			.sale-receipt-print.receipt-dotmatrix {
				width: 241mm;
				padding: 6mm 8mm !important;
				box-shadow: none !important;
				border: none !important;
			}
			.sale-receipt-print.receipt-thermal {
				width: 76mm !important;
				max-width: 76mm !important;
				padding: 2mm !important;
			}
			.sale-receipt-print.receipt-thermal-58 {
				width: 54mm !important;
				max-width: 54mm !important;
			}
		}
	</style>
{/if}
