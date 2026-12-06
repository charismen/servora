<script lang="ts">
	import { createTranslator, formatCurrency, formatDate, type Locale } from '$lib/i18n';
	import { apiAssetUrl } from '$lib/media';
	import type { PaperFormat, SaleReceipt } from '$lib/types/finance';

	let {
		receipt,
		locale,
		printable = false,
		paperFormat = 'Thermal80mm'
	}: {
		receipt: SaleReceipt;
		locale: Locale;
		printable?: boolean;
		paperFormat?: PaperFormat | string;
	} = $props();

	const t = $derived(createTranslator(locale));
	const fmt = $derived(paperFormat || receipt.defaultPaperFormat || 'Thermal80mm');
	const isThermal = $derived(fmt === 'Thermal58mm' || fmt === 'Thermal80mm');
	const logoUrl = $derived(apiAssetUrl(receipt.logoUrl));
	const currencyCode = $derived(receipt.currencyCode || 'IDR');
	const isRefund = $derived(receipt.type === 'SaleRefund' || receipt.type === 'TicketRefund');
	const docTitle = $derived(isRefund ? t('finance.receipt.refundTitle') : t('finance.receipt.title'));
	const customerDisplay = $derived(receipt.customerName?.trim() || t('finance.fields.customerName'));

	const pageSizeCss = $derived.by(() => {
		switch (fmt) {
			case 'Thermal58mm':
				return '58mm auto';
			case 'Thermal80mm':
				return '80mm auto';
			case 'A5':
				return 'A5 portrait';
			case 'A4':
			default:
				return 'A4 portrait';
		}
	});

	const dynamicPrintPageStyle = $derived(
		`<style id="sale-receipt-dynamic-page">@media print { @page { size: ${pageSizeCss}; margin: ${isThermal ? '2mm' : '10mm'}; } }</style>`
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
		class="sale-receipt-print mx-auto w-full {fmt === 'Thermal58mm' ? 'max-w-[240px]' : 'max-w-[340px]'} bg-white border border-stone/80 rounded-xl p-4 shadow-md print:border-0 print:p-0 print:max-w-none print:shadow-none text-[12px] leading-relaxed text-primary"
	>
		<div class="text-center space-y-1 pb-3 border-b border-dashed border-stone">
			{#if logoUrl}
				<img class="h-11 w-11 mx-auto object-contain mb-1" src={logoUrl} alt={receipt.shopName} />
			{/if}
			<h1 class="text-body font-bold text-primary m-0">{receipt.shopName}</h1>
			{#if receipt.address}
				<p class="text-[11px] text-secondary whitespace-pre-line leading-tight m-0">{receipt.address}</p>
			{/if}
			<p class="text-[11px] text-secondary font-mono m-0">
				{#if receipt.showPhoneNumber && receipt.phoneNumber}{receipt.phoneNumber}{/if}
				{#if receipt.showPhoneNumber && receipt.phoneNumber && receipt.whatsAppNumber} · {/if}
				{#if receipt.whatsAppNumber}WA: {receipt.whatsAppNumber}{/if}
			</p>
			{#if (receipt.showTaxRegistrationNumber ?? true) && receipt.taxRegistrationNumber}
				<p class="text-[10.5px] font-mono text-secondary m-0">{t('settings.tax.taxRegNumber')}: {receipt.taxRegistrationNumber}</p>
			{/if}
		</div>

		<div class="text-center py-2.5 border-b border-dashed border-stone space-y-0.5">
			<span class="text-[10px] uppercase tracking-widest text-secondary font-bold block">{docTitle}</span>
			<div class="font-mono text-[16px] font-bold tracking-wider text-primary">{receipt.transactionNumber}</div>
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
			{#if receipt.showPhoneNumber && receipt.customerPhone}
				<div class="flex justify-between gap-2">
					<span class="text-secondary">Tel:</span>
					<span class="font-mono text-primary text-right">{receipt.customerPhone}</span>
				</div>
			{/if}
			<div class="flex justify-between gap-2">
				<span class="text-secondary">{t('finance.fields.account')}:</span>
				<span class="font-medium text-primary text-right">{receipt.pocketName}</span>
			</div>
			<div class="flex justify-between gap-2">
				<span class="text-secondary">{t('finance.table.txNumber')}:</span>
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
{:else}
	<!-- A5 / A4 Sheet Receipt -->
	<section
		class="sale-receipt-print mx-auto w-full {fmt === 'A5' ? 'max-w-[620px]' : 'max-w-[820px]'} bg-white border border-stone rounded-2xl p-6 sm:p-8 shadow-sm print:border-0 print:p-0 print:max-w-none print:shadow-none text-body-sm text-primary space-y-5"
	>
		<header class="flex items-start justify-between gap-6 border-b-2 border-ink pb-4">
			<div class="flex items-start gap-3">
				{#if logoUrl}
					<img class="h-14 w-14 object-contain rounded border border-stone/70 p-0.5 bg-white" src={logoUrl} alt={receipt.shopName} />
				{/if}
				<div class="space-y-0.5">
					<h1 class="text-lg font-bold text-ink uppercase m-0">{receipt.shopName}</h1>
					{#if receipt.address}
						<p class="text-caption text-secondary whitespace-pre-line max-w-sm m-0">{receipt.address}</p>
					{/if}
					<p class="text-caption font-mono text-secondary m-0">
						{#if receipt.showPhoneNumber && receipt.phoneNumber}{receipt.phoneNumber}{/if}
						{#if receipt.showPhoneNumber && receipt.phoneNumber && receipt.whatsAppNumber} · {/if}
						{#if receipt.whatsAppNumber}WA: {receipt.whatsAppNumber}{/if}
					</p>
					{#if (receipt.showTaxRegistrationNumber ?? true) && receipt.taxRegistrationNumber}
						<p class="text-caption font-mono text-secondary m-0">{t('settings.tax.taxRegNumber')}: {receipt.taxRegistrationNumber}</p>
					{/if}
				</div>
			</div>

			<div class="text-right space-y-1">
				<span class="inline-block rounded bg-ash px-2.5 py-0.5 text-[11px] font-bold uppercase tracking-wider text-ink">{docTitle}</span>
				<div class="font-mono text-lg font-bold text-ink">{receipt.transactionNumber}</div>
				<div class="text-caption text-secondary">{formatDate(receipt.transactionDate, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
			</div>
		</header>

		{#if receipt.isVoided}
			<div class="rounded-lg border border-rose-300 bg-rose-50 px-4 py-2 text-center font-bold uppercase text-rose-800">
				VOID {receipt.voidReason ? `— ${receipt.voidReason}` : ''}
			</div>
		{/if}

		<div class="grid grid-cols-2 sm:grid-cols-4 gap-3 rounded-xl border border-stone bg-ash/30 p-3.5 text-caption">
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
						<th class="px-3 py-2">{t('finance.fields.description')}</th>
						<th class="px-3 py-2 text-right">{t('finance.fields.quantity')}</th>
						<th class="px-3 py-2 text-right">{t('finance.fields.unitPrice')}</th>
						<th class="px-3 py-2 text-right">{t('finance.fields.grandTotal')}</th>
					</tr>
				</thead>
				<tbody class="divide-y divide-stone/60">
					{#each receipt.items as item}
						<tr>
							<td class="px-3 py-2">
								<span class="font-medium text-ink">{item.description}</span>
								{#if item.inventorySku}
									<span class="ml-1.5 text-caption font-mono text-secondary">({item.inventorySku})</span>
								{/if}
								{#if item.isTaxExempt}
									<span class="ml-1.5 rounded bg-ash px-1.5 py-0.5 text-[10px] text-secondary">{t('finance.fields.taxExemptLine')}</span>
								{/if}
							</td>
							<td class="px-3 py-2 text-right font-mono tabular-nums">{item.quantity}</td>
							<td class="px-3 py-2 text-right font-mono tabular-nums">{formatCurrency(item.unitPrice, locale, currencyCode)}</td>
							<td class="px-3 py-2 text-right font-mono font-semibold tabular-nums">{formatCurrency(item.lineTotal, locale, currencyCode)}</td>
						</tr>
					{/each}
				</tbody>
			</table>
		{/if}

		<div class="flex justify-end">
			<div class="w-full max-w-xs space-y-1.5 font-mono text-body-sm tabular-nums">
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
				<div class="flex justify-between border-t-2 border-ink pt-2 text-base font-bold text-ink">
					<span>{t('finance.fields.grandTotal')}</span>
					<span>{formatCurrency(receipt.totalAmount, locale, currencyCode)}</span>
				</div>
			</div>
		</div>

		{#if receipt.notes || receipt.receiptFooter}
			<footer class="border-t border-stone pt-3 text-caption text-secondary space-y-1 whitespace-pre-line">
				{#if receipt.notes}<div>{receipt.notes}</div>{/if}
				{#if receipt.receiptFooter}<div class="text-center pt-1">{receipt.receiptFooter}</div>{/if}
			</footer>
		{/if}
	</section>
{/if}
