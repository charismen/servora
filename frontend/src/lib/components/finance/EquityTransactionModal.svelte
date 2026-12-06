<script lang="ts">
	import { enhance } from '$app/forms';
	import { fade } from 'svelte/transition';
	import CurrencyInput from '$lib/components/CurrencyInput.svelte';
	import { DateTimePicker } from '$lib/components/ui/date-picker';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import type { Locale } from '$lib/i18n';
	import type { DistributionOwner, FinancialPocketLookup } from '$lib/types/finance';
	import { getCurrencySymbol } from '$lib/utils/currency';

	let {
		open = $bindable(false),
		mode = $bindable<'draw' | 'injection'>('draw'),
		pockets = [],
		owners = [],
		locale,
		currencyCode,
		submitting = false,
		handleFormDone,
		t,
		fmtMoney
	}: {
		open: boolean;
		mode: 'draw' | 'injection';
		pockets: FinancialPocketLookup[];
		owners: DistributionOwner[];
		locale: Locale;
		currencyCode: string;
		submitting: boolean;
		handleFormDone: (closeFn?: (() => void)) => (opts: {
			result: { type: string; data?: Record<string, unknown> };
			update: () => Promise<void>;
		}) => Promise<void>;
		t: (key: string, params?: Record<string, string | number>) => string;
		fmtMoney: (value: number | null | undefined) => string;
	} = $props();

	let pocketId = $state('');
	let distributionOwnerId = $state('');
	let ownerName = $state('');
	let amount = $state<number | string>(0);
	let transactionDate = $state('');
	let referenceNumber = $state('');
	let notes = $state('');

	function todayLocalDateTime(): string {
		const now = new Date();
		const offsetMs = now.getTimezoneOffset() * 60000;
		return new Date(now.getTime() - offsetMs).toISOString().slice(0, 16);
	}

	$effect(() => {
		if (open) {
			const defaultPocket = pockets.find((p) => p.isActive && !p.archivedAt && p.pocketType !== 'Savings') ?? pockets[0];
			pocketId = defaultPocket ? String(defaultPocket.id) : '';
			distributionOwnerId = '';
			ownerName = '';
			amount = 0;
			transactionDate = todayLocalDateTime();
			referenceNumber = '';
			notes = '';
		}
	});

	const activePockets = $derived(pockets.filter((p) => p.isActive && !p.archivedAt));
	const activeOwners = $derived(owners.filter((o) => o.isActive));
	const pocketOptions = $derived(
		activePockets.map((p) => ({
			value: String(p.id),
			label: `${p.name} (${p.currentBalance != null ? fmtMoney(p.currentBalance) : p.pocketType})`
		}))
	);
	const ownerOptions = $derived([
		{ value: '', label: t('finance.fields.counterparty') },
		...activeOwners.map((o) => ({ value: String(o.id), label: `${o.displayName} (${o.sharePercent}%)` }))
	]);

	function onOwnerChange(val: string) {
		distributionOwnerId = val;
		const owner = activeOwners.find((o) => String(o.id) === val);
		if (owner) {
			ownerName = owner.displayName;
			if (mode === 'draw' && owner.defaultSourcePocketId) {
				const target = activePockets.find((p) => p.id === owner.defaultSourcePocketId);
				if (target) pocketId = String(target.id);
			}
		}
	}

	function handleKeydown(event: KeyboardEvent) {
		if (open && event.key === 'Escape' && !submitting) {
			open = false;
		}
	}
</script>

<svelte:window onkeydown={handleKeydown} />

{#if open}
	<div
		transition:fade={{ duration: 150 }}
		class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
		role="presentation"
		onclick={(e) => {
			if (e.target === e.currentTarget && !submitting) open = false;
		}}
	>
		<div
			role="dialog"
			aria-modal="true"
			aria-labelledby="equity-modal-title"
			class="w-full max-w-lg max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
		>
			<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
				<div class="min-w-0">
					<h3 id="equity-modal-title" class="font-subheading text-[17px] font-bold text-ink truncate">
						{mode === 'draw' ? t('finance.types.OwnerDraw') : t('finance.types.CapitalInjection')}
					</h3>
					<p class="text-xs text-secondary mt-0.5">{t('finance.modals.equitySubtitle')}</p>
				</div>
				<button
					type="button"
					disabled={submitting}
					onclick={() => (open = false)}
					aria-label={t('common.close')}
					class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors shrink-0"
				>
					<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
				</button>
			</div>

			<form
				method="POST"
				action={mode === 'draw' ? '?/createOwnerDraw' : '?/createCapitalInjection'}
				use:enhance={() => handleFormDone(() => (open = false))}
				class="flex-1 overflow-y-auto flex flex-col"
			>
				<div class="p-6 space-y-4 overflow-y-auto custom-scrollbar">
					<!-- Mode Switcher -->
					<div class="grid grid-cols-2 gap-1.5 rounded-xl border border-stone bg-ash/40 p-1">
						<button
							type="button"
							onclick={() => (mode = 'draw')}
							class="h-8 rounded-lg text-xs font-semibold transition-all cursor-pointer inline-flex items-center justify-center gap-1.5 {mode === 'draw'
								? 'bg-ink text-white shadow-2xs'
								: 'text-secondary hover:text-ink'}"
						>
							<span class="material-symbols-outlined text-[15px]" aria-hidden="true">north_east</span>
							<span>{t('finance.types.OwnerDraw')}</span>
						</button>
						<button
							type="button"
							onclick={() => (mode = 'injection')}
							class="h-8 rounded-lg text-xs font-semibold transition-all cursor-pointer inline-flex items-center justify-center gap-1.5 {mode === 'injection'
								? 'bg-ink text-white shadow-2xs'
								: 'text-secondary hover:text-ink'}"
						>
							<span class="material-symbols-outlined text-[15px]" aria-hidden="true">south_west</span>
							<span>{t('finance.types.CapitalInjection')}</span>
						</button>
					</div>

					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
						<div>
							<label for="eq-pocket" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('finance.fields.account')} *
							</label>
							<Dropdown
								id="eq-pocket"
								name="pocketId"
								bind:value={pocketId}
								options={pocketOptions}
								required={true}
								searchable={pocketOptions.length > 5}
								searchPlaceholder={t('common.search')}
								noOptionsLabel={t('common.noOptions')}
							/>
						</div>
						<div>
							<label for="eq-date" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('finance.fields.date')}
							</label>
							<DateTimePicker id="eq-date" name="transactionDate" bind:value={transactionDate} {locale} />
						</div>
					</div>

					{#if activeOwners.length > 0}
						<div>
							<label for="eq-owner-select" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('finance.distribution.ownersTab')}
							</label>
							<Dropdown
								id="eq-owner-select"
								name="distributionOwnerId"
								value={distributionOwnerId}
								options={ownerOptions}
								onchange={onOwnerChange}
							/>
						</div>
					{:else}
						<input type="hidden" name="distributionOwnerId" value="" />
					{/if}

					<div class="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
						<div>
							<label for="eq-owner-name" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('finance.fields.counterparty')} *
							</label>
							<input
								id="eq-owner-name"
								name="ownerName"
								bind:value={ownerName}
								required
								class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
							/>
						</div>
						<div>
							<label for="eq-amount" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('finance.table.amount')} *
							</label>
							<CurrencyInput
								id="eq-amount"
								name="amount"
								bind:value={amount}
								{locale}
								currency={currencyCode}
								prefix={getCurrencySymbol(currencyCode)}
								required
							/>
						</div>
					</div>

					<div>
						<label for="eq-ref" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('finance.fields.reference')}
						</label>
						<input
							id="eq-ref"
							name="referenceNumber"
							bind:value={referenceNumber}
							class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
						/>
					</div>

					<div>
						<label for="eq-notes" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('finance.fields.notes')}
						</label>
						<textarea
							id="eq-notes"
							name="notes"
							bind:value={notes}
							rows="2"
							class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
						></textarea>
					</div>
				</div>

				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex items-center justify-end gap-2.5 shrink-0">
					<button
						type="button"
						disabled={submitting}
						onclick={() => (open = false)}
						class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer disabled:opacity-50"
					>
						{t('common.cancel')}
					</button>
					<button
						type="submit"
						disabled={submitting}
						class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
					>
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
