<script lang="ts">
	import { untrack } from 'svelte';
	import SaleReceiptView from '$lib/components/finance/SaleReceiptView.svelte';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import { createTranslator } from '$lib/i18n';
	import type { PaperFormat } from '$lib/types/finance';
	import type { PageData } from './$types';

	let { data }: { data: PageData } = $props();
	const t = $derived(createTranslator(data.locale));
	let paperFormat = $state<PaperFormat | string>(untrack(() => data.receipt.defaultPaperFormat || 'Thermal80mm'));

	const paperOptions = [
		{ value: 'Thermal58mm', label: 'Thermal 58mm' },
		{ value: 'Thermal80mm', label: 'Thermal 80mm' },
		{ value: 'A5', label: 'A5' },
		{ value: 'A4', label: 'A4' }
	];
</script>

<div class="space-y-md pb-xl max-w-4xl mx-auto">
	<div class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-stone bg-white p-3.5 shadow-2xs print:hidden">
		<a
			href="/app/finance"
			class="h-9 px-3.5 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink inline-flex items-center gap-1.5 transition-colors"
		>
			<span class="material-symbols-outlined text-[17px]" aria-hidden="true">arrow_back</span>
			<span>{t('finance.receipt.backToFinance')}</span>
		</a>

		<div class="flex items-center gap-2.5">
			<span class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.receipt.paperFormat')}:</span>
			<div class="w-40">
				<Dropdown id="paper-fmt" size="sm" bind:value={paperFormat} options={paperOptions} />
			</div>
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

	<SaleReceiptView receipt={data.receipt} locale={data.locale} printable={true} {paperFormat} />
</div>
