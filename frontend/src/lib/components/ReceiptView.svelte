<script lang="ts">
	import { createTranslator, formatCurrency, formatDate, resolveFeatureConfig, resolveTerminology } from '$lib/i18n';
	import { apiAssetUrl } from '$lib/media';
	import PatternLock from '$lib/components/PatternLock.svelte';
	import { normalizeReceiptPaperFormat, type ReceiptPaperFormat } from '$lib/types/settings';
	import { formatDisplayPhoneNumber } from '$lib/utils/phone';
	import type { Locale } from '$lib/i18n';
	import type { TicketReceipt } from '$lib/types/service-tickets';

	let {
		receipt,
		publicTrackingUrl,
		locale,
		printable = false,
		paperFormat = 'a4_half',
		showPasscode = true,
		onHalfA4OverflowChange
	}: {
		receipt: TicketReceipt;
		publicTrackingUrl: string;
		locale: Locale;
		printable?: boolean;
		paperFormat?: ReceiptPaperFormat | 'a4' | string;
		showPasscode?: boolean;
		onHalfA4OverflowChange?: (exceeds: boolean) => void;
	} = $props();

	const t = $derived(createTranslator(locale));
	const terms = $derived(resolveTerminology(receipt.terminology, locale));
	const features = $derived(
		resolveFeatureConfig(
			receipt.featureConfig,
			receipt.isInternalWorkOrder ? 'InternalMaintenance' : undefined
		)
	);
	const normalizedFormat = $derived(normalizeReceiptPaperFormat(paperFormat || receipt.defaultPaperFormat));
	const isThermal = $derived(normalizedFormat === 'thermal' || normalizedFormat === 'thermal_58');
	const isThermal58 = $derived(normalizedFormat === 'thermal_58');
	const isDotMatrix = $derived(normalizedFormat === 'dotmatrix_full' || normalizedFormat === 'dotmatrix_prs');
	const isDotMatrixPrs = $derived(normalizedFormat === 'dotmatrix_prs');

	const qrUrl = $derived(`https://api.qrserver.com/v1/create-qr-code/?size=180x180&data=${encodeURIComponent(publicTrackingUrl)}`);
	const paymentQrUrl = $derived(
		receipt.activePaymentUrl
			? `https://api.qrserver.com/v1/create-qr-code/?size=180x180&data=${encodeURIComponent(receipt.activePaymentUrl)}`
			: ''
	);
	const canShowPaymentQr = $derived(
		Boolean(receipt.showPaymentQrCode && receipt.activePaymentUrl && !receipt.isInternalWorkOrder && features.showBillingAndPayments)
	);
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
	const workItems = $derived(receipt.workItems ?? []);
	const consumedParts = $derived(receipt.consumedParts ?? []);
	const billingItemCount = $derived(workItems.length + consumedParts.length);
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

	const printCustomFields = $derived((receipt.printCustomFields ?? []).filter((f) => f.value !== null && f.value !== ''));
	const printInspections = $derived((receipt.printInspections ?? []).filter((i) => i.status !== 'Unchecked'));
	const rawSubtotal = $derived((receipt.workItemsSubtotal ?? 0) + (receipt.consumedPartsSubtotal ?? 0));
	const baseCanShowSecurity = $derived(
		receipt.featureConfig ? features.showSecurityCredentials && features.securityCredentialMode !== 'None' : true
	);
	const showSecurityPasscode = $derived(showPasscode && baseCanShowSecurity && Boolean(receipt.securityPasscode?.trim()));
	const showSecurityPattern = $derived(
		showPasscode &&
			baseCanShowSecurity &&
			Boolean(receipt.securityPattern?.trim()) &&
			(!receipt.featureConfig || features.securityCredentialMode === 'PasscodeAndPattern')
	);
	const showSecurityBlock = $derived(showSecurityPasscode || showSecurityPattern);
	const hasFinancialSummary = $derived(
		receipt.showPaymentSummary &&
			!receipt.isInternalWorkOrder &&
			features.showBillingAndPayments &&
			(workItems.length > 0 ||
				consumedParts.length > 0 ||
				receipt.totalAmount != null ||
				(receipt.amountPaid ?? 0) > 0 ||
				(receipt.discountAmount ?? 0) > 0 ||
				receipt.paymentStatus === 'Waived')
	);
	const showTax = $derived(
		(receipt.showTaxBreakdown ?? true) && ((receipt.taxAmount ?? 0) > 0 || Boolean(receipt.taxRateName))
	);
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
		`<style id="ticket-receipt-dynamic-page">@media print { @page { size: ${pageSizeCss}; margin: ${isThermal ? '2mm' : '0'}; } }</style>`
	);

	function locationLabel(locationType: string | null | undefined) {
		if (locationType === 'OnSite') return t('fieldService.onSite');
		if (locationType === 'PickupDelivery') return t('fieldService.pickupDelivery');
		return t('fieldService.inShop');
	}

	function inspectionStatusLabel(status: string) {
		if (status === 'Pass') return t('tickets.inspection.pass');
		if (status === 'Issue') return t('tickets.inspection.fail');
		if (status === 'NotApplicable') return t('tickets.inspection.na');
		return t('tickets.inspection.untested');
	}

	function localizedPaymentStatus(status: string) {
		const key = `tickets.paymentStatus.${status}`;
		const translated = t(key);
		return translated === key ? status : translated;
	}

	function localizedWorkItemType(itemType: string) {
		const key = `tickets.workItems.itemType.${itemType}`;
		const translated = t(key);
		return translated === key ? itemType : translated;
	}
</script>

<svelte:head>
	{#if printable}
		{@html dynamicPrintPageStyle}
	{/if}
</svelte:head>

{#if isThermal}
	<!-- Thermal 80mm / 58mm POS Receipt Layout -->
	<section class="receipt-print receipt-thermal {isThermal58 ? 'receipt-thermal-58 max-w-[250px] p-3.5 text-[11px]' : 'max-w-[360px] p-5 text-[12px]'} mx-auto w-full bg-white border border-stone/80 rounded-xl shadow-md print:border-0 print:p-0 print:max-w-none print:shadow-none leading-relaxed text-primary">
		<!-- Header -->
		<div class="text-center space-y-1 pb-3 border-b border-dashed border-stone">
			{#if logoUrl}
				<img class="receipt-logo h-12 w-12 mx-auto object-contain mb-1" src={logoUrl} alt={receipt.shopName} />
			{/if}
			<h1 class="font-headline-sm {isThermal58 ? 'text-[14px]' : 'text-[16px]'} font-bold text-primary m-0">{receipt.shopName}</h1>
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

		<!-- Ticket & Date -->
		<div class="text-center py-2.5 border-b border-dashed border-stone space-y-0.5">
			<span class="text-[10px] font-label-caps uppercase tracking-widest text-secondary font-bold">
				{receipt.isInternalWorkOrder ? t('receipt.workOrder') : t('receipt.serviceReceipt')}
			</span>
			<div class="font-mono {isThermal58 ? 'text-[15px]' : 'text-[18px]'} font-bold tracking-wider text-primary">{receipt.ticketNumber}</div>
			<div class="text-[11px] text-secondary">{formatDate(receipt.createdAt, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
			{#if receipt.isInternalWorkOrder}
				<div class="text-[10px] font-medium text-secondary">{t('receipt.internalNoPayment')}</div>
			{/if}
		</div>

		<!-- Customer & Device Metadata -->
		<div class="py-2.5 border-b border-dashed border-stone space-y-1 text-[11px]">
			<div class="flex justify-between items-baseline gap-2">
				<span class="text-secondary font-medium">{terms.requesterSingular}:</span>
				<span class="font-semibold text-primary text-right">{receipt.customerName}</span>
			</div>
			{#if displayCustomerPhone}
				<div class="flex justify-between items-baseline gap-2 font-mono text-secondary">
					<span>{t('receipt.phoneLabel')}:</span>
					<span>{displayCustomerPhone}</span>
				</div>
			{/if}
			<div class="flex justify-between items-baseline gap-2 pt-0.5">
				<span class="text-secondary font-medium">{terms.assetSingular}:</span>
				<span class="font-semibold text-primary text-right">{receipt.device}</span>
			</div>
			<div class="flex justify-between items-baseline gap-2 text-secondary">
				<span>{t('receipt.statusLabel')}:</span>
				<span>{receipt.status} ({receipt.priority})</span>
			</div>
			{#if receipt.serviceLocationType && receipt.serviceLocationType !== 'InShop'}
				<div class="flex justify-between items-baseline gap-2 text-secondary">
					<span>{t('fieldService.locationType')}:</span>
					<span class="text-right font-medium text-primary">{locationLabel(receipt.serviceLocationType)}</span>
				</div>
			{/if}
			{#if receipt.siteAddressSnapshot}
				<div class="text-[10px] text-secondary">
					<span class="font-medium">{t('receipt.siteLocation')}:</span> {receipt.siteAddressSnapshot}
				</div>
			{/if}
			{#if receipt.scheduledVisitStart}
				<div class="flex justify-between items-baseline gap-2 text-secondary">
					<span>{t('receipt.scheduledVisit')}:</span>
					<span>{formatDate(receipt.scheduledVisitStart, locale, { dateStyle: 'short', timeStyle: 'short' })}</span>
				</div>
			{/if}
		</div>

		<!-- Problem & Diagnostic Details -->
		<div class="py-2.5 border-b border-dashed border-stone space-y-2 text-[11px]">
			<div>
				<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('tickets.detail.complaint')}</span>
				<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.complaint}</p>
			</div>

			{#if receipt.initialDiagnosis}
				<div>
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('tickets.detail.initialDiagnosis')}</span>
					<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.initialDiagnosis}</p>
				</div>
			{/if}

			{#if receipt.showPhysicalCondition && receipt.physicalConditionNotes}
				<div>
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('tickets.detail.physicalConditionNotes')}</span>
					<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.physicalConditionNotes}</p>
				</div>
			{/if}

			{#if receipt.showAccessories && receipt.accessorySummary}
				<div>
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('tickets.detail.accessorySummary')}</span>
					<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.accessorySummary}</p>
				</div>
			{/if}

			{#if receipt.showPhotoNotes && receipt.photoNotes}
				<div>
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('tickets.detail.photoNotes')}</span>
					<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.photoNotes}</p>
				</div>
			{/if}

			{#if printCustomFields.length > 0}
				<div class="space-y-1">
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('fieldService.customFieldsSection')}</span>
					{#each printCustomFields as field}
						<div class="flex justify-between gap-2 text-[11px]">
							<span class="text-secondary">{locale === 'id' ? field.labelId || field.labelEn : field.labelEn || field.labelId}:</span>
							<span class="font-medium text-primary text-right">{field.value}</span>
						</div>
					{/each}
				</div>
			{/if}

			{#if features.showPreRepairChecklist && printInspections.length > 0}
				<div class="space-y-1">
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('receipt.inspectionChecklist')}</span>
					{#each printInspections as check}
						<div class="flex justify-between gap-2 text-[10px]">
							<span class="text-primary">{check.label}{check.notes ? ` (${check.notes})` : ''}</span>
							<span class="font-semibold shrink-0">{inspectionStatusLabel(check.status)}</span>
						</div>
					{/each}
				</div>
			{/if}

			{#if showSecurityBlock}
				<div class="rounded border border-stone bg-ash/40 p-2 space-y-1">
					<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('tickets.security.title')}</span>
					{#if showSecurityPasscode}
						<p class="font-mono m-0">{t('receipt.passcodeShort')}: <strong class="font-bold text-primary">{receipt.securityPasscode}</strong></p>
					{/if}
					{#if showSecurityPattern}
						<div class="flex items-center gap-2 pt-1">
							<PatternLock value={receipt.securityPattern!} readonly={true} size={70} />
							<span class="font-mono text-[10px] text-secondary">{receipt.securityPattern}</span>
						</div>
					{/if}
				</div>
			{/if}
		</div>

		<!-- Billing & Financial Summary -->
		{#if hasFinancialSummary}
			<div class="py-2.5 border-b border-dashed border-stone space-y-2 text-[11px]">
				<span class="font-bold text-secondary uppercase text-[10px] tracking-wider block">{t('receipt.billingSummary')}</span>

				{#if workItems.length > 0}
					<div class="space-y-1">
						<span class="text-[10px] font-semibold text-secondary uppercase tracking-wider block">{t('receipt.workItems')}</span>
						{#each workItems as item}
							<div class="flex items-start justify-between gap-2">
								<div class="min-w-0">
									<div class="font-medium text-primary leading-tight">{item.title}</div>
									<div class="text-[10px] text-secondary font-mono">
										{item.quantity} × {formatCurrency(item.unitPrice, locale, currencyCode)}
									</div>
								</div>
								<span class="font-mono font-medium text-primary shrink-0 tabular-nums">{formatCurrency(item.lineTotal, locale, currencyCode)}</span>
							</div>
						{/each}
					</div>
				{/if}

				{#if consumedParts.length > 0}
					<div class="space-y-1 pt-1">
						<span class="text-[10px] font-semibold text-secondary uppercase tracking-wider block">{t('receipt.consumedParts')}</span>
						{#each consumedParts as part}
							<div class="flex items-start justify-between gap-2">
								<div class="min-w-0">
									<div class="font-medium text-primary leading-tight">{part.itemName}</div>
									<div class="text-[10px] text-secondary font-mono">
										{part.netQuantity} {part.unit} × {formatCurrency(part.unitPrice, locale, currencyCode)}
									</div>
								</div>
								<span class="font-mono font-medium text-primary shrink-0 tabular-nums">{formatCurrency(part.lineTotal, locale, currencyCode)}</span>
							</div>
						{/each}
					</div>
				{/if}

				<div class="border-t border-dashed border-stone pt-1.5 space-y-0.5 font-mono">
					{#if rawSubtotal > 0}
						<div class="flex justify-between gap-2 text-secondary">
							<span>{t('receipt.subtotal')}</span>
							<span class="tabular-nums">{formatCurrency(rawSubtotal, locale, currencyCode)}</span>
						</div>
					{/if}
					{#if (receipt.discountAmount ?? 0) > 0}
						<div class="flex justify-between gap-2 text-secondary">
							<span>{t('receipt.discount')}</span>
							<span class="tabular-nums">-{formatCurrency(receipt.discountAmount, locale, currencyCode)}</span>
						</div>
					{/if}
					{#if showTax}
						<div class="flex justify-between gap-2 text-secondary">
							<span>{t('tickets.billing.netAmount')}</span>
							<span class="tabular-nums">{formatCurrency(receipt.netAmount ?? receipt.totalAmount ?? 0, locale, currencyCode)}</span>
						</div>
						<div class="flex justify-between gap-2 text-secondary">
							<span>{receipt.taxRateName || t('tickets.billing.taxAmount')} ({receipt.taxRatePercent ?? 0}%)</span>
							<span class="tabular-nums">{formatCurrency(receipt.taxAmount ?? 0, locale, currencyCode)}</span>
						</div>
					{/if}
					<div class="flex justify-between gap-2 font-bold text-primary pt-0.5">
						<span>{t('receipt.totalBill')}</span>
						<span class="tabular-nums">{receipt.totalAmount != null ? formatCurrency(receipt.totalAmount, locale, currencyCode) : '—'}</span>
					</div>
					<div class="flex justify-between gap-2 text-secondary">
						<span>{t('receipt.amountPaid')}</span>
						<span class="tabular-nums">{formatCurrency(receipt.amountPaid ?? 0, locale, currencyCode)}</span>
					</div>
					{#if (receipt.overpaidAmount ?? 0) > 0}
						<div class="flex justify-between gap-2 font-semibold text-amber-800">
							<span>{t('receipt.refundDue')}</span>
							<span class="tabular-nums">{formatCurrency(receipt.overpaidAmount, locale, currencyCode)}</span>
						</div>
					{:else if receipt.paymentStatus !== 'Waived'}
						<div class="flex justify-between gap-2 font-semibold text-primary">
							<span>{t('receipt.remainingBalance')}</span>
							<span class="tabular-nums">{formatCurrency(receipt.remainingBalance ?? 0, locale, currencyCode)}</span>
						</div>
					{/if}
					<div class="flex justify-between gap-2 pt-0.5 text-[10px]">
						<span class="text-secondary font-sans">{t('receipt.paymentStatus')}</span>
						<span class="font-bold text-primary uppercase font-sans">{localizedPaymentStatus(receipt.paymentStatus)}</span>
					</div>
				</div>
			</div>
		{/if}

		<!-- QR Code Tracking -->
		{#if receipt.showQrCode && !receipt.isInternalWorkOrder}
			<div class="py-3 text-center border-b border-dashed border-stone space-y-1">
				<img class="receipt-qr mx-auto h-[116px] w-[116px]" src={qrUrl} alt={t('receipt.qrAlt')} />
				<span class="text-[10px] text-secondary font-medium block">{t('receipt.scanToTrack')}</span>
				<span class="text-[9px] text-secondary font-mono break-all block">{publicTrackingUrl}</span>
			</div>
		{/if}

		<!-- Online Payment QR Code -->
		{#if canShowPaymentQr}
			<div class="py-3 text-center border-b border-dashed border-stone space-y-1">
				<img class="receipt-qr mx-auto h-[116px] w-[116px]" src={paymentQrUrl} alt={t('receipt.scanToPay')} />
				<span class="text-[10px] text-primary font-semibold block">{t('receipt.scanToPay')}</span>
				<span class="text-[9px] text-secondary font-mono break-all block">{receipt.activePaymentUrl}</span>
			</div>
		{/if}

		<!-- Footer Terms -->
		<div class="pt-3 text-[10px] text-secondary text-center space-y-1.5 whitespace-pre-line leading-normal">
			{#if receipt.receiptFooter}
				<p class="font-medium text-primary m-0">{receipt.receiptFooter}</p>
			{/if}
			{#if receipt.termsAndConditions}
				<p class="text-secondary/80 text-[9px] m-0">{receipt.termsAndConditions}</p>
			{/if}
		</div>
	</section>
{:else if isDotMatrix}
	<!-- Dot Matrix Continuous Form (Full 9.5×11" or PRS 9.5×5.5") -->
	<section
		class="receipt-print receipt-dotmatrix {isDotMatrixPrs ? 'receipt-dotmatrix-prs' : 'receipt-dotmatrix-full'} mx-auto w-full max-w-[860px] bg-white border border-black p-5 print:border-0 print:max-w-none print:shadow-none font-mono text-black {isCompactPrs ? 'text-[11px] leading-[1.3]' : isDotMatrixPrs ? 'text-[12px] leading-[1.35]' : 'text-[13px] leading-[1.4]'}"
	>
		<!-- Header -->
		<div class="flex items-start justify-between gap-4 border-b-[1.5px] border-black pb-2">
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
				<div class="font-bold uppercase border border-black px-2 py-0.5 inline-block">
					{receipt.isInternalWorkOrder ? t('receipt.workOrder') : t('receipt.serviceReceipt')}
				</div>
				<div class="font-bold {isDotMatrixPrs ? 'text-[15px]' : 'text-[17px]'}">{receipt.ticketNumber}</div>
				<div>{formatDate(receipt.createdAt, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
			</div>
		</div>

		<!-- Meta -->
		<div class="grid grid-cols-2 gap-3 border-b border-black py-2">
			<div>
				<div><span class="font-bold">{terms.requesterSingular}:</span> {receipt.customerName}</div>
				{#if displayCustomerPhone}
					<div><span class="font-bold">{t('receipt.phoneLabel')}:</span> {displayCustomerPhone}</div>
				{/if}
				{#if receipt.siteAddressSnapshot}
					<div><span class="font-bold">{t('receipt.siteLocation')}:</span> {receipt.siteAddressSnapshot}</div>
				{/if}
			</div>
			<div>
				<div><span class="font-bold">{terms.assetSingular}:</span> {receipt.device}</div>
				<div><span class="font-bold">{t('receipt.statusLabel')}:</span> {receipt.status} ({receipt.priority})</div>
				{#if receipt.serviceLocationType && receipt.serviceLocationType !== 'InShop'}
					<div><span class="font-bold">{t('fieldService.locationType')}:</span> {locationLabel(receipt.serviceLocationType)}</div>
				{/if}
			</div>
		</div>

		<!-- Details + QR -->
		<div class="grid grid-cols-1 {receipt.showQrCode && !receipt.isInternalWorkOrder ? 'md:grid-cols-[1fr_140px]' : ''} gap-3 py-2">
			<div class="space-y-1.5">
				<div><span class="font-bold uppercase">{t('tickets.detail.complaint')}:</span> {receipt.complaint}</div>
				{#if receipt.initialDiagnosis}
					<div><span class="font-bold uppercase">{t('tickets.detail.initialDiagnosis')}:</span> {receipt.initialDiagnosis}</div>
				{/if}
				{#if receipt.showPhysicalCondition && receipt.physicalConditionNotes}
					<div><span class="font-bold uppercase">{t('tickets.detail.physicalConditionNotes')}:</span> {receipt.physicalConditionNotes}</div>
				{/if}
				{#if receipt.showAccessories && receipt.accessorySummary}
					<div><span class="font-bold uppercase">{t('tickets.detail.accessorySummary')}:</span> {receipt.accessorySummary}</div>
				{/if}
				{#if receipt.showPhotoNotes && receipt.photoNotes}
					<div><span class="font-bold uppercase">{t('tickets.detail.photoNotes')}:</span> {receipt.photoNotes}</div>
				{/if}
				{#if printCustomFields.length > 0}
					<div class="flex flex-wrap gap-x-4 gap-y-0.5">
						{#each printCustomFields as field}
							<span><span class="font-bold">{locale === 'id' ? field.labelId || field.labelEn : field.labelEn || field.labelId}:</span> {field.value}</span>
						{/each}
					</div>
				{/if}
				{#if features.showPreRepairChecklist && printInspections.length > 0}
					<div class="flex flex-wrap gap-x-3 gap-y-0.5">
						<span class="font-bold uppercase">{t('receipt.inspectionChecklist')}:</span>
						{#each printInspections as check}
							<span>[{inspectionStatusLabel(check.status)}] {check.label}</span>
						{/each}
					</div>
				{/if}
				{#if showSecurityBlock}
					<div class="border border-black px-2 py-1 flex flex-wrap items-center gap-3">
						<span class="uppercase font-bold">{t('tickets.security.title')}:</span>
						{#if showSecurityPasscode}
							<span>{t('receipt.passcodeShort')}: <strong>{receipt.securityPasscode}</strong></span>
						{/if}
						{#if showSecurityPattern}
							<span class="inline-flex items-center gap-1.5">
								<PatternLock value={receipt.securityPattern!} readonly={true} size={isDotMatrixPrs ? 54 : 68} />
								<span>{receipt.securityPattern}</span>
							</span>
						{/if}
					</div>
				{/if}
			</div>

			{#if (receipt.showQrCode && !receipt.isInternalWorkOrder) || canShowPaymentQr}
				<div class="flex flex-col items-center gap-2 shrink-0">
					{#if receipt.showQrCode && !receipt.isInternalWorkOrder}
						<div class="text-center">
							<img class="receipt-qr mx-auto {isDotMatrixPrs ? 'h-[82px] w-[82px]' : 'h-[98px] w-[98px]'}" src={qrUrl} alt={t('receipt.qrAlt')} />
							<span class="text-[9px] block">{t('receipt.scanToTrack')}</span>
						</div>
					{/if}
					{#if canShowPaymentQr}
						<div class="text-center">
							<img class="receipt-qr mx-auto {isDotMatrixPrs ? 'h-[72px] w-[72px]' : 'h-[84px] w-[84px]'}" src={paymentQrUrl} alt={t('receipt.scanToPay')} />
							<span class="text-[9px] block">{t('receipt.scanToPay')}</span>
						</div>
					{/if}
				</div>
			{/if}
		</div>

		{#if hasFinancialSummary}
			<table class="w-full border-collapse border-[1.5px] border-black mt-1">
				<thead>
					<tr class="border-b border-black text-left">
						<th class="border-r border-black {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'} font-bold">{t('receipt.itemDescription')}</th>
						<th class="border-r border-black {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'} font-bold text-right w-14">{t('receipt.qty')}</th>
						<th class="border-r border-black {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'} font-bold text-right">{t('receipt.unitPrice')}</th>
						<th class="{isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'} font-bold text-right">{t('receipt.totalBill')}</th>
					</tr>
				</thead>
				<tbody>
					{#each workItems as item}
						<tr class="border-b border-black">
							<td class="border-r border-black {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{item.title}</td>
							<td class="border-r border-black text-right tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{item.quantity}</td>
							<td class="border-r border-black text-right tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{formatCurrency(item.unitPrice, locale, currencyCode)}</td>
							<td class="text-right font-bold tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{formatCurrency(item.lineTotal, locale, currencyCode)}</td>
						</tr>
					{/each}
					{#each consumedParts as part}
						<tr class="border-b border-black">
							<td class="border-r border-black {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{part.itemName} ({part.sku})</td>
							<td class="border-r border-black text-right tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{part.netQuantity}</td>
							<td class="border-r border-black text-right tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{formatCurrency(part.unitPrice, locale, currencyCode)}</td>
							<td class="text-right font-bold tabular-nums {isCompactPrs ? 'px-2 py-0.5' : 'px-2.5 py-1'}">{formatCurrency(part.lineTotal, locale, currencyCode)}</td>
						</tr>
					{/each}
				</tbody>
			</table>

			<div class="mt-2 flex justify-end">
				<div class="w-full max-w-xs space-y-0.5 tabular-nums">
					{#if rawSubtotal > 0}
						<div class="flex justify-between"><span>{t('receipt.subtotal')}</span><span>{formatCurrency(rawSubtotal, locale, currencyCode)}</span></div>
					{/if}
					{#if (receipt.discountAmount ?? 0) > 0}
						<div class="flex justify-between"><span>{t('receipt.discount')}</span><span>-{formatCurrency(receipt.discountAmount, locale, currencyCode)}</span></div>
					{/if}
					{#if showTax}
						<div class="flex justify-between"><span>{t('tickets.billing.netAmount')}</span><span>{formatCurrency(receipt.netAmount ?? receipt.totalAmount ?? 0, locale, currencyCode)}</span></div>
						<div class="flex justify-between"><span>{receipt.taxRateName || t('tickets.billing.taxAmount')} ({receipt.taxRatePercent ?? 0}%)</span><span>{formatCurrency(receipt.taxAmount ?? 0, locale, currencyCode)}</span></div>
					{/if}
					<div class="flex justify-between border-t-[1.5px] border-black pt-0.5 font-bold">
						<span>{t('receipt.totalBill')}</span>
						<span>{receipt.totalAmount != null ? formatCurrency(receipt.totalAmount, locale, currencyCode) : '—'}</span>
					</div>
					<div class="flex justify-between"><span>{t('receipt.amountPaid')}</span><span>{formatCurrency(receipt.amountPaid ?? 0, locale, currencyCode)}</span></div>
					<div class="flex justify-between font-bold">
						<span>{t('receipt.remainingBalance')}</span>
						<span>{formatCurrency(receipt.remainingBalance ?? 0, locale, currencyCode)}</span>
					</div>
				</div>
			</div>
		{/if}

		{#if receipt.receiptFooter || receipt.termsAndConditions}
			<div class="mt-2 border-t border-black pt-1.5 text-[10px] space-y-0.5 whitespace-pre-line">
				{#if receipt.receiptFooter}<div class="text-center font-bold">{receipt.receiptFooter}</div>{/if}
				{#if receipt.termsAndConditions}<div>{receipt.termsAndConditions}</div>{/if}
			</div>
		{/if}
	</section>
{:else}
	<!-- Half A4 Sheet Document Layout (expands automatically to full A4 when content overflows 148mm) -->
	<section
		bind:this={halfA4SectionEl}
		class="receipt-print receipt-a4 mx-auto w-full max-w-[820px] bg-white border border-stone/80 rounded-xl {isCompactHalfA4 ? 'p-4 sm:p-6 text-[12px] leading-snug' : 'p-6 sm:p-9 text-body-sm leading-relaxed'} shadow-md print:border-0 print:rounded-none print:max-w-none print:shadow-none text-primary {exceedsHalfA4 ? 'receipt-a4-expanded' : ''}"
	>
		<!-- Document Header -->
		<div class="receipt-header flex flex-col sm:flex-row items-start justify-between gap-md border-b border-stone {isCompactHalfA4 ? 'pb-3' : 'pb-5'}">
			<div class="flex min-w-0 items-start gap-4">
				{#if logoUrl}
					<img class="receipt-logo {isCompactHalfA4 ? 'h-12 w-12' : 'h-16 w-16'} shrink-0 object-contain rounded border border-stone/40 p-1" src={logoUrl} alt={receipt.shopName} />
				{/if}
				<div class="min-w-0">
					<h1 class="font-headline-sm {isCompactHalfA4 ? 'text-lg' : 'text-headline-sm'} text-primary font-bold m-0">{receipt.shopName}</h1>
					{#if receipt.address}
						<p class="text-caption text-secondary whitespace-pre-line mt-0.5 m-0">{receipt.address}</p>
					{/if}
					<p class="text-caption text-secondary mt-1 font-mono m-0">
						{#if receipt.showPhoneNumber && displayShopPhone}{displayShopPhone}{/if}
						{#if receipt.showPhoneNumber && displayShopPhone && displayShopWhatsApp} · {/if}
						{#if displayShopWhatsApp}{t('receipt.whatsApp')}: {displayShopWhatsApp}{/if}
					</p>
					{#if (receipt.showTaxRegistrationNumber ?? true) && receipt.taxRegistrationNumber}
						<p class="text-[11px] font-mono text-secondary mt-0.5 m-0">{t('settings.tax.taxRegNumber')}: {receipt.taxRegistrationNumber}</p>
					{/if}
				</div>
			</div>
			<div class="text-left sm:text-right shrink-0 pt-2 sm:pt-0">
				<span class="text-[11px] font-label-caps uppercase tracking-widest text-secondary font-bold block">
					{receipt.isInternalWorkOrder ? t('receipt.workOrder') : t('receipt.serviceReceipt')}
				</span>
				<div class="font-mono {isCompactHalfA4 ? 'text-[18px]' : 'text-[22px]'} font-bold text-primary mt-0.5 tracking-wider">{receipt.ticketNumber}</div>
				<div class="text-caption text-secondary font-mono mt-0.5">{formatDate(receipt.createdAt, locale, { dateStyle: 'medium', timeStyle: 'short' })}</div>
				{#if receipt.isInternalWorkOrder}
					<div class="mt-1 inline-block rounded-full border border-stone bg-ash px-2.5 py-0.5 text-[10px] font-semibold text-secondary">
						{t('receipt.internalNoPayment')}
					</div>
				{/if}
			</div>
		</div>

		<!-- Customer & Device Metadata Grid -->
		<div class="receipt-meta grid grid-cols-1 sm:grid-cols-2 gap-4 {isCompactHalfA4 ? 'py-3' : 'py-4'} border-b border-stone">
			<div class="rounded-lg border border-stone/60 bg-ash/30 {isCompactHalfA4 ? 'p-2.5' : 'p-3'} space-y-0.5">
				<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{terms.requesterSingular}</span>
				<p class="font-semibold text-primary text-body m-0">{receipt.customerName}</p>
				{#if displayCustomerPhone}
					<p class="text-caption font-mono text-secondary m-0">{displayCustomerPhone}</p>
				{/if}
				{#if receipt.siteAddressSnapshot}
					<p class="text-caption text-secondary pt-0.5 m-0">{t('receipt.siteLocation')}: {receipt.siteAddressSnapshot}</p>
				{/if}
			</div>
			<div class="rounded-lg border border-stone/60 bg-ash/30 {isCompactHalfA4 ? 'p-2.5' : 'p-3'} space-y-0.5">
				<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{terms.assetSingular}</span>
				<p class="font-semibold text-primary text-body m-0">{receipt.device}</p>
				<p class="text-caption text-secondary font-medium m-0">
					{t('receipt.statusLabel')}: <span class="text-primary font-semibold">{receipt.status}</span> · {t('tickets.detail.priority')}: <span class="text-primary font-semibold">{receipt.priority}</span>
				</p>
				{#if receipt.serviceLocationType && receipt.serviceLocationType !== 'InShop'}
					<p class="text-caption text-secondary m-0">
						{t('fieldService.locationType')}: <span class="font-semibold text-primary">{locationLabel(receipt.serviceLocationType)}</span>
						{#if receipt.scheduledVisitStart}
							· {formatDate(receipt.scheduledVisitStart, locale, { dateStyle: 'medium', timeStyle: 'short' })}
						{/if}
					</p>
				{/if}
			</div>
		</div>

		<!-- Body & QR Code -->
		<div class="receipt-body grid grid-cols-1 {(receipt.showQrCode && !receipt.isInternalWorkOrder) || canShowPaymentQr ? 'md:grid-cols-[1fr_190px]' : ''} {isCompactHalfA4 ? 'gap-5 py-3' : 'gap-7 py-5'}">
			<div class="{isCompactHalfA4 ? 'space-y-2.5' : 'space-y-3.5'}">
				<div>
					<span class="text-[10.5px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('tickets.detail.complaint')}</span>
					<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.complaint}</p>
				</div>

				{#if receipt.initialDiagnosis}
					<div>
						<span class="text-[10.5px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('tickets.detail.initialDiagnosis')}</span>
						<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.initialDiagnosis}</p>
					</div>
				{/if}

				{#if receipt.showPhysicalCondition && receipt.physicalConditionNotes}
					<div>
						<span class="text-[10.5px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('tickets.detail.physicalConditionNotes')}</span>
						<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.physicalConditionNotes}</p>
					</div>
				{/if}

				{#if receipt.showAccessories && receipt.accessorySummary}
					<div>
						<span class="text-[10.5px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('tickets.detail.accessorySummary')}</span>
						<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.accessorySummary}</p>
					</div>
				{/if}

				{#if receipt.showPhotoNotes && receipt.photoNotes}
					<div>
						<span class="text-[10.5px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('tickets.detail.photoNotes')}</span>
						<p class="text-primary whitespace-pre-line mt-0.5 m-0">{receipt.photoNotes}</p>
					</div>
				{/if}

				{#if printCustomFields.length > 0}
					<div class="border border-stone/70 rounded-xl p-3 bg-ash/20">
						<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block mb-1.5">{t('fieldService.customFieldsSection')}</span>
						<div class="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-caption">
							{#each printCustomFields as field}
								<div>
									<span class="text-secondary">{locale === 'id' ? field.labelId || field.labelEn : field.labelEn || field.labelId}:</span>
									<span class="font-semibold text-primary ml-1">{field.value}</span>
								</div>
							{/each}
						</div>
					</div>
				{/if}

				{#if features.showPreRepairChecklist && printInspections.length > 0}
					<div class="border border-stone/70 rounded-xl p-3 bg-ash/20">
						<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block mb-1.5">{t('receipt.inspectionChecklist')}</span>
						<div class="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-caption">
							{#each printInspections as check}
								<div class="flex items-center justify-between gap-2 rounded border border-stone/40 bg-white px-2.5 py-1">
									<span class="text-primary">{check.label}{check.notes ? ` — ${check.notes}` : ''}</span>
									<span class="font-semibold text-xs shrink-0">{inspectionStatusLabel(check.status)}</span>
								</div>
							{/each}
						</div>
					</div>
				{/if}

				{#if showSecurityBlock}
					<div class="border border-stone rounded-lg px-3 py-2 bg-ash/25 flex flex-wrap items-center gap-4">
						<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold">{t('tickets.security.title')}</span>
						{#if showSecurityPasscode}
							<div class="text-[12px]">
								<span class="text-secondary">{t('tickets.security.passcode')}:</span>
								<span class="font-mono font-bold text-primary ml-1">{receipt.securityPasscode}</span>
							</div>
						{/if}
						{#if showSecurityPattern}
							<div class="flex items-center gap-2">
								<PatternLock value={receipt.securityPattern!} readonly={true} size={64} />
								<span class="font-mono text-[10.5px] text-secondary">{receipt.securityPattern}</span>
							</div>
						{/if}
					</div>
				{/if}

				{#if hasFinancialSummary}
					<div class="border border-stone rounded-xl {isCompactHalfA4 ? 'p-3 space-y-2' : 'p-4 space-y-3'} bg-white">
						<div class="flex flex-wrap items-center justify-between gap-2 border-b border-stone/70 pb-1.5">
							<span class="text-[11px] font-label-caps uppercase tracking-wider text-secondary font-bold">{t('receipt.billingSummary')}</span>
							<span class="inline-flex items-center rounded-full border border-stone bg-ash/60 px-2.5 py-0.5 text-[11px] font-semibold text-primary">
								{t('receipt.paymentStatus')}: {localizedPaymentStatus(receipt.paymentStatus)}
							</span>
						</div>

						{#if workItems.length > 0}
							<div class="space-y-1">
								<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('receipt.workItems')}</span>
								<div class="divide-y divide-stone/50 border border-stone/60 rounded-lg overflow-hidden">
									{#each workItems as item}
										<div class="flex items-start justify-between gap-4 {isCompactHalfA4 ? 'px-2.5 py-1.5 text-[12px]' : 'px-3 py-2 text-body-sm'} bg-white">
											<div class="min-w-0">
												<div class="font-medium text-primary">{item.title}</div>
												{#if item.description}
													<div class="text-caption text-secondary">{item.description}</div>
												{/if}
												<div class="text-caption font-mono text-secondary">
													{localizedWorkItemType(item.itemType)} · {item.quantity} × {formatCurrency(item.unitPrice, locale, currencyCode)}
												</div>
											</div>
											<span class="font-mono font-semibold text-primary shrink-0 tabular-nums">{formatCurrency(item.lineTotal, locale, currencyCode)}</span>
										</div>
									{/each}
								</div>
							</div>
						{/if}

						{#if consumedParts.length > 0}
							<div class="space-y-1">
								<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block">{t('receipt.consumedParts')}</span>
								<div class="divide-y divide-stone/50 border border-stone/60 rounded-lg overflow-hidden">
									{#each consumedParts as part}
										<div class="flex items-start justify-between gap-4 {isCompactHalfA4 ? 'px-2.5 py-1.5 text-[12px]' : 'px-3 py-2 text-body-sm'} bg-white">
											<div class="min-w-0">
												<div class="font-medium text-primary">{part.itemName}</div>
												<div class="text-caption font-mono text-secondary">
													{part.sku} · {part.netQuantity} {part.unit} × {formatCurrency(part.unitPrice, locale, currencyCode)}
												</div>
											</div>
											<span class="font-mono font-semibold text-primary shrink-0 tabular-nums">{formatCurrency(part.lineTotal, locale, currencyCode)}</span>
										</div>
									{/each}
								</div>
							</div>
						{/if}

						<div class="rounded-lg bg-ash/40 border border-stone/60 {isCompactHalfA4 ? 'p-2.5 space-y-1 text-[12px]' : 'p-3 space-y-1.5 text-body-sm'}">
							{#if rawSubtotal > 0}
								<div class="flex justify-between gap-4 text-secondary">
									<span>{t('receipt.subtotal')}</span>
									<span class="font-mono tabular-nums">{formatCurrency(rawSubtotal, locale, currencyCode)}</span>
								</div>
							{/if}
							{#if (receipt.discountAmount ?? 0) > 0}
								<div class="flex justify-between gap-4 text-secondary">
									<span>{t('receipt.discount')}</span>
									<span class="font-mono tabular-nums">-{formatCurrency(receipt.discountAmount, locale, currencyCode)}</span>
								</div>
							{/if}
							{#if showTax}
								<div class="flex justify-between gap-4 text-secondary">
									<span>{t('tickets.billing.netAmount')}</span>
									<span class="font-mono tabular-nums">{formatCurrency(receipt.netAmount ?? receipt.totalAmount ?? 0, locale, currencyCode)}</span>
								</div>
								<div class="flex justify-between gap-4 text-secondary">
									<span>{receipt.taxRateName || t('tickets.billing.taxAmount')} ({receipt.taxRatePercent ?? 0}%)</span>
									<span class="font-mono tabular-nums">{formatCurrency(receipt.taxAmount ?? 0, locale, currencyCode)}</span>
								</div>
							{/if}
							<div class="flex justify-between gap-4 font-bold text-primary border-t border-stone/60 pt-1">
								<span>{t('receipt.totalBill')}</span>
								<span class="font-mono tabular-nums">{receipt.totalAmount != null ? formatCurrency(receipt.totalAmount, locale, currencyCode) : '—'}</span>
							</div>
							<div class="flex justify-between gap-4 text-secondary">
								<span>{t('receipt.amountPaid')}</span>
								<span class="font-mono tabular-nums">{formatCurrency(receipt.amountPaid ?? 0, locale, currencyCode)}</span>
							</div>
							{#if (receipt.overpaidAmount ?? 0) > 0}
								<div class="flex justify-between gap-4 font-semibold text-amber-800">
									<span>{t('receipt.refundDue')}</span>
									<span class="font-mono tabular-nums">{formatCurrency(receipt.overpaidAmount, locale, currencyCode)}</span>
								</div>
							{:else if receipt.paymentStatus !== 'Waived'}
								<div class="flex justify-between gap-4 font-semibold text-primary">
									<span>{t('receipt.remainingBalance')}</span>
									<span class="font-mono tabular-nums">{formatCurrency(receipt.remainingBalance ?? 0, locale, currencyCode)}</span>
								</div>
							{/if}
						</div>
					</div>
				{/if}

				{#if receipt.receiptFooter}
					<p class="text-caption text-secondary whitespace-pre-line pt-1 m-0">{receipt.receiptFooter}</p>
				{/if}

				{#if receipt.termsAndConditions}
					<div class="border-t border-stone pt-2">
						<span class="text-[10px] font-label-caps uppercase tracking-wider text-secondary font-bold block mb-0.5">{t('settings.termsAndConditions')}</span>
						<p class="text-secondary/80 whitespace-pre-line leading-relaxed font-mono text-[10.5px] m-0">{receipt.termsAndConditions}</p>
					</div>
				{/if}
			</div>

			<!-- QR Code Block -->
			{#if (receipt.showQrCode && !receipt.isInternalWorkOrder) || canShowPaymentQr}
				<div class="space-y-3 h-fit self-start">
					{#if receipt.showQrCode && !receipt.isInternalWorkOrder}
						<div class="border border-stone rounded-xl p-3 text-center bg-ash/30 flex flex-col items-center space-y-1.5">
							<img class="receipt-qr mx-auto {isCompactHalfA4 ? 'h-[120px] w-[120px]' : 'h-[148px] w-[148px]'} rounded bg-white p-1 border border-stone/40" src={qrUrl} alt={t('receipt.qrAlt')} />
							<span class="text-caption font-semibold text-primary block">{t('receipt.scanForLiveStatus')}</span>
							<p class="text-[9.5px] font-mono text-secondary break-all m-0">{publicTrackingUrl}</p>
						</div>
					{/if}
					{#if canShowPaymentQr}
						<div class="border border-claytile/40 rounded-xl p-3 text-center bg-tertiary-container/30 flex flex-col items-center space-y-1.5">
							<img class="receipt-qr mx-auto {isCompactHalfA4 ? 'h-[120px] w-[120px]' : 'h-[148px] w-[148px]'} rounded bg-white p-1 border border-stone/40" src={paymentQrUrl} alt={t('receipt.scanToPay')} />
							<span class="text-caption font-semibold text-primary block">{t('receipt.scanToPay')}</span>
							<p class="text-[9.5px] font-mono text-secondary break-all m-0">{receipt.activePaymentUrl}</p>
						</div>
					{/if}
				</div>
			{/if}
		</div>
	</section>
{/if}

{#if printable}
	<style>
		@media print {
			:global(body) {
				background: #ffffff !important;
			}

			:global(body *) {
				visibility: hidden !important;
			}

			.receipt-print,
			.receipt-print * {
				visibility: visible !important;
			}

			:global(main) {
				margin: 0 !important;
				min-height: auto !important;
			}

			:global(main > div) {
				padding: 0 !important;
				background: #ffffff !important;
				overflow: visible !important;
			}

			:global(.receipt-page) {
				padding: 0 !important;
				margin: 0 !important;
				background: #ffffff !important;
			}

			.receipt-print.receipt-a4 {
				position: absolute;
				top: 0;
				left: 0;
				width: 210mm;
				min-height: 148mm;
				margin: 0 auto !important;
				padding: 8mm 10mm !important;
				box-shadow: none !important;
				border: none !important;
				font-size: 12px;
				line-height: 1.38;
				break-inside: avoid;
			}

			.receipt-print.receipt-dotmatrix {
				position: absolute;
				top: 0;
				left: 0;
				width: 241mm;
				margin: 0 !important;
				padding: 6mm 8mm !important;
				box-shadow: none !important;
				border: none !important;
			}

			.receipt-print.receipt-thermal {
				position: absolute;
				top: 0;
				left: 0;
				width: 76mm !important;
				max-width: 76mm !important;
				margin: 0 !important;
				padding: 2.5mm !important;
				box-shadow: none !important;
				border: none !important;
				font-size: 11px !important;
				line-height: 1.28 !important;
			}

			.receipt-print.receipt-thermal-58 {
				width: 54mm !important;
				max-width: 54mm !important;
				font-size: 10px !important;
			}

			.receipt-qr {
				width: 34mm !important;
				height: 34mm !important;
			}

			.receipt-logo {
				width: 14mm !important;
				height: 14mm !important;
			}
		}
	</style>
{/if}
