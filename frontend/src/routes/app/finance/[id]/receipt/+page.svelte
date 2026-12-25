<script lang="ts">
	import { untrack } from 'svelte';
	import SaleReceiptView from '$lib/components/finance/SaleReceiptView.svelte';
	import { createTranslator } from '$lib/i18n';
	import {
		RECEIPT_PAPER_FORMAT_META,
		normalizeReceiptPaperFormat,
		type ReceiptPaperFormat
	} from '$lib/types/settings';
	import type { PageData } from './$types';

	let { data }: { data: PageData } = $props();
	const t = $derived(createTranslator(data.locale));
	let paperFormat = $state<ReceiptPaperFormat>(
		untrack(() => normalizeReceiptPaperFormat(data.receipt.defaultPaperFormat))
	);
	let halfA4Exceeds = $state(false);
	const activeMeta = $derived(
		RECEIPT_PAPER_FORMAT_META.find((m) => m.id === paperFormat) ?? RECEIPT_PAPER_FORMAT_META[0]
	);
</script>

<div class="space-y-md pb-xl max-w-5xl mx-auto">
	<div class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-stone bg-white p-3.5 shadow-2xs print:hidden">
		<a
			href="/app/finance"
			class="h-9 px-3.5 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink inline-flex items-center gap-1.5 transition-colors"
		>
			<span class="material-symbols-outlined text-[17px]" aria-hidden="true">arrow_back</span>
			<span>{t('finance.receipt.backToFinance')}</span>
		</a>

		<div class="flex flex-wrap items-center gap-2.5">
			<div class="inline-flex flex-wrap items-center p-0.5 rounded-lg border border-stone bg-ash/60 gap-0.5">
				{#each RECEIPT_PAPER_FORMAT_META as meta (meta.id)}
					<button
						type="button"
						onclick={() => (paperFormat = meta.id)}
						class="px-2.5 py-1 rounded-md text-caption font-medium transition-all cursor-pointer inline-flex items-center gap-1 {paperFormat === meta.id ? 'bg-white text-primary font-semibold shadow-2xs' : 'text-secondary hover:text-primary'}"
					>
						<span class="material-symbols-outlined text-[14px]" aria-hidden="true">{meta.icon}</span>
						<span>{t(meta.labelKey)}</span>
					</button>
				{/each}
			</div>
			<span class="inline-flex items-center gap-1.5 text-caption font-medium text-secondary bg-ash/60 px-2.5 py-1 rounded-full border border-stone/60">
				<span class="w-1.5 h-1.5 rounded-full {paperFormat === 'a4_half' && halfA4Exceeds ? 'bg-amber-500' : 'bg-emerald-500'}"></span>
				<span>
					{paperFormat === 'a4_half' && halfA4Exceeds
						? t('settings.receiptPaperDimA4Expanded')
						: t(activeMeta.dimKey)}
				</span>
			</span>
			<button
				type="button"
				onclick={() => window.print()}
				class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer"
			>
				<span class="material-symbols-outlined text-[17px]" aria-hidden="true">print</span>
				<span>{t('finance.receipt.printNow')}</span>
			</button>
		</div>
	</div>

	<SaleReceiptView
		receipt={data.receipt}
		locale={data.locale}
		printable={true}
		{paperFormat}
		onHalfA4OverflowChange={(exceeds) => (halfA4Exceeds = exceeds)}
	/>
</div>
