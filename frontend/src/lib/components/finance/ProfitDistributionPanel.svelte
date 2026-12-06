<script lang="ts">
	import { enhance } from '$app/forms';
	import { fade } from 'svelte/transition';
	import CurrencyInput from '$lib/components/CurrencyInput.svelte';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import type { Locale } from '$lib/i18n';
	import type { CostCategoryItem, FinancialPocketLookup, MonthlyDistributionData } from '$lib/types/finance';
	import { getCurrencySymbol } from '$lib/utils/currency';

	let {
		distribution,
		pockets = [],
		costCategories = [],
		canManage = false,
		locale,
		currencyCode,
		submitting = false,
		handleFormDone,
		onOpenSettings,
		t,
		fmtMoney
	}: {
		distribution: MonthlyDistributionData;
		pockets: FinancialPocketLookup[];
		costCategories: CostCategoryItem[];
		canManage: boolean;
		locale: Locale;
		currencyCode: string;
		submitting: boolean;
		handleFormDone: (closeFn?: (() => void)) => (opts: {
			result: { type: string; data?: Record<string, unknown> };
			update: () => Promise<void>;
		}) => Promise<void>;
		onOpenSettings: () => void;
		t: (key: string, params?: Record<string, string | number>) => string;
		fmtMoney: (value: number | null | undefined) => string;
	} = $props();

	interface LineDraft {
		key: string;
		label: string;
		lineKind: string;
		computedAmount: number;
		finalAmount: number;
		isSkipped: boolean;
		sourcePocketId: string;
		targetPocketId: string;
		costCategoryId: string;
		notes: string;
	}

	let baseMode = $state('CashBasis');
	let manualDistributableBaseAmount = $state<number | string>(0);
	let remainderTargetPocketId = $state('');
	let notes = $state('');
	let lines = $state<LineDraft[]>([]);
	let voidReason = $state('');
	let showVoidModal = $state(false);

	const run = $derived(distribution.currentRun ?? null);
	const isExecuted = $derived(run?.status === 'Executed');
	const isReadOnly = $derived(isExecuted || distribution.isMonthClosed || !canManage);
	const activePockets = $derived(pockets.filter((p) => p.isActive && !p.archivedAt));
	const activeCategories = $derived(costCategories.filter((c) => c.isActive));

	const baseModeOptions = $derived([
		{ value: 'CashBasis', label: t('finance.distribution.baseMode.CashBasis') },
		{ value: 'AccrualOperatingProfit', label: t('finance.distribution.baseMode.AccrualOperatingProfit') },
		{ value: 'ManualBase', label: t('finance.distribution.baseMode.ManualBase') }
	]);

	const pocketOptions = $derived([
		{ value: '', label: '—' },
		...activePockets.map((p) => ({ value: String(p.id), label: p.name }))
	]);

	const categoryOptions = $derived([
		{ value: '', label: '—' },
		...activeCategories.map((c) => ({ value: String(c.id), label: c.name }))
	]);

	$effect(() => {
		baseMode = distribution.baseMode || distribution.config.baseMode || 'CashBasis';
		manualDistributableBaseAmount = distribution.manualDistributableBaseAmount ?? distribution.cashDistributableBaseReference;
		remainderTargetPocketId = String(run?.remainderTargetPocketId ?? distribution.config.remainderTargetPocketId ?? '');
		notes = run?.notes ?? '';

		const sourceLines = run?.lines?.length
			? run.lines.map((l) => ({
					key: l.key,
					label: l.label,
					lineKind: l.lineKind,
					computedAmount: l.computedAmount,
					finalAmount: l.finalAmount,
					isSkipped: l.isSkipped,
					sourcePocketId: l.sourcePocketId ? String(l.sourcePocketId) : '',
					targetPocketId: l.targetPocketId ? String(l.targetPocketId) : '',
					costCategoryId: l.costCategoryId ? String(l.costCategoryId) : '',
					notes: l.notes ?? ''
			  }))
			: distribution.preview.lines.map((l) => ({
					key: l.key,
					label: l.label,
					lineKind: l.lineKind,
					computedAmount: l.computedAmount,
					finalAmount: l.finalAmount,
					isSkipped: l.isSkipped,
					sourcePocketId: l.sourcePocketId ? String(l.sourcePocketId) : '',
					targetPocketId: l.targetPocketId ? String(l.targetPocketId) : '',
					costCategoryId: l.costCategoryId ? String(l.costCategoryId) : '',
					notes: l.notes ?? ''
			  }));
		lines = sourceLines;
	});

	const overridesPayload = $derived(
		JSON.stringify(
			lines.map((l) => ({
				key: l.key,
				finalAmount: Number(l.finalAmount || 0),
				isSkipped: l.isSkipped,
				sourcePocketId: l.sourcePocketId ? Number(l.sourcePocketId) : null,
				targetPocketId: l.targetPocketId ? Number(l.targetPocketId) : null,
				costCategoryId: l.costCategoryId ? Number(l.costCategoryId) : null,
				notes: l.notes || null
			}))
		)
	);

	function lineKindLabel(kind: string): string {
		const key = `finance.distribution.lineKinds.${kind}`;
		const translated = t(key);
		return translated === key ? kind : translated;
	}

	function handleKeydown(event: KeyboardEvent) {
		if (showVoidModal && event.key === 'Escape' && !submitting) {
			showVoidModal = false;
		}
	}
</script>

<svelte:window onkeydown={handleKeydown} />

<div class="space-y-lg">
	<!-- Header & Settings Trigger -->
	<div class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-stone bg-white p-md shadow-2xs">
		<div>
			<div class="flex items-center gap-2">
				<h2 class="font-subheading text-subheading font-semibold text-primary">{t('finance.distribution.title')}</h2>
				<span class="rounded-full border px-2.5 py-0.5 text-[11px] font-semibold {isExecuted ? 'border-emerald-200 bg-emerald-50 text-emerald-700' : 'border-stone bg-ash text-secondary'}">
					{run?.status || t('finance.distribution.previewStatus')}
				</span>
			</div>
			<p class="text-caption font-mono text-secondary mt-0.5">{distribution.monthLabel}</p>
		</div>

		<div class="flex flex-wrap items-center gap-2">
			{#if canManage}
				<button
					type="button"
					onclick={onOpenSettings}
					class="h-9 px-3.5 rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-ink cursor-pointer inline-flex items-center gap-1.5"
				>
					<span class="material-symbols-outlined text-[17px]" aria-hidden="true">tune</span>
					<span>{t('finance.distribution.configureBtn')}</span>
				</button>
			{/if}
			{#if isExecuted && run && canManage}
				<button
					type="button"
					onclick={() => {
						voidReason = '';
						showVoidModal = true;
					}}
					class="h-9 px-3.5 rounded-button border border-error/30 bg-error-container text-on-error-container hover:bg-error/15 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer"
				>
					<span class="material-symbols-outlined text-[17px]" aria-hidden="true">block</span>
					<span>{t('finance.distribution.voidRun')}</span>
				</button>
			{/if}
		</div>
	</div>

	{#if distribution.warnCashExceedsAccrual}
		<div class="rounded-xl border border-amber-300 bg-amber-50 p-3.5 text-body-sm text-amber-900 flex items-start gap-2.5">
			<span class="material-symbols-outlined text-[18px] mt-0.5 shrink-0" aria-hidden="true">warning</span>
			<span>{t('finance.report.cashWarning', { delta: fmtMoney(distribution.cashVsAccrualDelta) })}</span>
		</div>
	{/if}

	<!-- KPI Row -->
	<div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.distribution.baseMode.CashBasis')}</div>
			<div class="text-lg font-mono font-bold tabular-nums text-ink mt-1">{fmtMoney(distribution.cashDistributableBaseReference)}</div>
		</div>
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.distribution.baseMode.AccrualOperatingProfit')}</div>
			<div class="text-lg font-mono font-bold tabular-nums text-ink mt-1">{fmtMoney(distribution.accrualOperatingProfitReference)}</div>
		</div>
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.distribution.ownerPool')}</div>
			<div class="text-lg font-mono font-bold tabular-nums text-success mt-1">{fmtMoney(run?.ownerPoolAmount ?? distribution.preview.ownerPoolAmount)}</div>
		</div>
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">{t('finance.distribution.unallocated')}</div>
			<div class="text-lg font-mono font-bold tabular-nums text-secondary mt-1">{fmtMoney(run?.unallocatedFinalBalance ?? distribution.preview.unallocatedFinalBalance)}</div>
		</div>
	</div>

	<!-- Base Mode + Remainder Target Controls -->
	<div class="rounded-xl border border-stone bg-white p-md shadow-2xs grid gap-3.5 sm:grid-cols-3">
		<div>
			<label for="dist-base-mode" class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1.5 leading-4">
				{t('finance.distribution.baseModeLabel')}
			</label>
			<Dropdown
				id="dist-base-mode"
				bind:value={baseMode}
				options={baseModeOptions}
				disabled={isReadOnly}
			/>
		</div>

		{#if baseMode === 'ManualBase'}
			<div>
				<label for="dist-manual-base" class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1.5 leading-4">
					{t('finance.distribution.manualBaseAmount')}
				</label>
				<CurrencyInput
					id="dist-manual-base"
					bind:value={manualDistributableBaseAmount}
					{locale}
					currency={currencyCode}
					prefix={getCurrencySymbol(currencyCode)}
					disabled={isReadOnly}
				/>
			</div>
		{/if}

		<div>
			<label for="dist-remainder-pocket" class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1.5 leading-4">
				{t('finance.fields.toAccount')}
			</label>
			<Dropdown
				id="dist-remainder-pocket"
				bind:value={remainderTargetPocketId}
				options={pocketOptions}
				disabled={isReadOnly}
				searchable={activePockets.length > 5}
			/>
		</div>
	</div>

	<!-- Waterfall Lines Table -->
	<div class="rounded-xl border border-stone bg-white shadow-2xs overflow-x-auto">
		<table class="w-full text-left text-body-sm">
			<thead class="bg-ash/50 border-b border-stone text-[11px] font-bold uppercase tracking-wider text-secondary">
				<tr>
					<th class="px-3.5 py-2.5">{t('finance.fields.description')}</th>
					<th class="px-3.5 py-2.5">{t('finance.table.type')}</th>
					<th class="px-3.5 py-2.5">{t('finance.fields.fromAccount')}</th>
					<th class="px-3.5 py-2.5">{t('finance.fields.toAccount')} / {t('finance.fields.costCategory')}</th>
					<th class="px-3.5 py-2.5 text-right">{t('finance.table.amount')}</th>
					<th class="px-3.5 py-2.5 text-center">{t('finance.distribution.skip')}</th>
				</tr>
			</thead>
			<tbody class="divide-y divide-stone/60">
				{#each lines as line}
					<tr class={line.isSkipped ? 'opacity-50 bg-ash/20' : 'hover:bg-ash/15'}>
						<td class="px-3.5 py-2.5 font-medium text-ink">{line.label}</td>
						<td class="px-3.5 py-2.5 text-caption text-secondary">{lineKindLabel(line.lineKind)}</td>
						<td class="px-3.5 py-2.5 min-w-[150px]">
							<Dropdown size="sm" bind:value={line.sourcePocketId} options={pocketOptions} disabled={isReadOnly} />
						</td>
						<td class="px-3.5 py-2.5 min-w-[150px]">
							{#if line.costCategoryId || line.lineKind === 'PercentageAllocation'}
								<Dropdown size="sm" bind:value={line.costCategoryId} options={categoryOptions} disabled={isReadOnly} />
							{:else if line.lineKind !== 'OwnerShare' && line.lineKind !== 'PayrollDeduction' && line.lineKind !== 'CapitalReinvestment'}
								<Dropdown size="sm" bind:value={line.targetPocketId} options={pocketOptions} disabled={isReadOnly} />
							{:else}
								<span class="text-caption text-secondary">—</span>
							{/if}
						</td>
						<td class="px-3.5 py-2.5 text-right font-mono">
							{#if isReadOnly}
								<span class="font-semibold tabular-nums">{fmtMoney(line.finalAmount)}</span>
							{:else}
								<input
									type="number"
									step="0.01"
									min="0"
									bind:value={line.finalAmount}
									class="h-8 w-32 rounded-input border border-stone bg-white px-2.5 text-right text-xs font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
								/>
							{/if}
						</td>
						<td class="px-3.5 py-2.5 text-center">
							<input type="checkbox" bind:checked={line.isSkipped} disabled={isReadOnly} class="h-4 w-4 rounded border-stone accent-ink cursor-pointer" />
						</td>
					</tr>
				{/each}
			</tbody>
		</table>
	</div>

	{#if !isReadOnly}
		<div class="flex flex-wrap items-end justify-between gap-3 rounded-xl border border-stone bg-white p-md shadow-2xs">
			<div class="flex-1 min-w-[220px]">
				<label for="dist-notes" class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1.5 leading-4">
					{t('finance.fields.notes')}
				</label>
				<input
					id="dist-notes"
					type="text"
					bind:value={notes}
					class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
				/>
			</div>
			<div class="flex items-center gap-2">
				<form method="POST" action="?/saveDistributionDraft" use:enhance={() => handleFormDone()}>
					<input type="hidden" name="year" value={distribution.year} />
					<input type="hidden" name="month" value={distribution.month} />
					<input type="hidden" name="baseMode" value={baseMode} />
					<input type="hidden" name="manualDistributableBaseAmount" value={baseMode === 'ManualBase' ? String(manualDistributableBaseAmount) : ''} />
					<input type="hidden" name="remainderTargetPocketId" value={remainderTargetPocketId} />
					<input type="hidden" name="notes" value={notes} />
					<input type="hidden" name="overridesJson" value={overridesPayload} />
					<button
						type="submit"
						disabled={submitting}
						class="h-10 px-4 rounded-button border border-stone bg-white hover:bg-ash text-ink text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
					>
						<span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit_note</span>
						<span>{t('finance.distribution.saveDraft')}</span>
					</button>
				</form>

				<form method="POST" action="?/executeDistribution" use:enhance={() => handleFormDone()}>
					<input type="hidden" name="year" value={distribution.year} />
					<input type="hidden" name="month" value={distribution.month} />
					<input type="hidden" name="baseMode" value={baseMode} />
					<input type="hidden" name="manualDistributableBaseAmount" value={baseMode === 'ManualBase' ? String(manualDistributableBaseAmount) : ''} />
					<input type="hidden" name="remainderTargetPocketId" value={remainderTargetPocketId} />
					<input type="hidden" name="notes" value={notes} />
					<input type="hidden" name="overridesJson" value={overridesPayload} />
					<button
						type="submit"
						disabled={submitting}
						class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
					>
						{#if submitting}
							<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>
						{:else}
							<span class="material-symbols-outlined text-[17px]" aria-hidden="true">check_circle</span>
						{/if}
						<span>{t('finance.distribution.executeBtn')}</span>
					</button>
				</form>
			</div>
		</div>
	{/if}
</div>

{#if showVoidModal && run}
	<div
		transition:fade={{ duration: 150 }}
		class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 overflow-y-auto print:hidden"
		role="presentation"
		onclick={(e) => {
			if (e.target === e.currentTarget && !submitting) showVoidModal = false;
		}}
	>
		<div
			role="dialog"
			aria-modal="true"
			aria-labelledby="void-dist-title"
			class="w-full max-w-md rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
		>
			<form
				method="POST"
				action="?/voidDistributionRun"
				use:enhance={() => handleFormDone(() => (showVoidModal = false))}
			>
				<input type="hidden" name="runId" value={run.id} />

				<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3">
					<h3 id="void-dist-title" class="font-subheading text-[17px] font-bold text-ink truncate">
						{t('finance.distribution.voidRun')}
					</h3>
					<button
						type="button"
						disabled={submitting}
						onclick={() => (showVoidModal = false)}
						aria-label={t('common.close')}
						class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors"
					>
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
					</button>
				</div>

				<div class="p-6 space-y-3">
					<label for="void-dist-reason" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block leading-4">
						{t('finance.modals.voidReason')} *
					</label>
					<input
						id="void-dist-reason"
						name="reason"
						bind:value={voidReason}
						required
						class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
					/>
				</div>

				<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex justify-end gap-2.5">
					<button
						type="button"
						disabled={submitting}
						onclick={() => (showVoidModal = false)}
						class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer"
					>
						{t('common.cancel')}
					</button>
					<button
						type="submit"
						disabled={submitting}
						class="h-10 px-4 rounded-button bg-error text-white hover:bg-error/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
					>
						{#if submitting}
							<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>
						{:else}
							<span class="material-symbols-outlined text-[17px]" aria-hidden="true">block</span>
						{/if}
						<span>{t('finance.distribution.voidRun')}</span>
					</button>
				</div>
			</form>
		</div>
	</div>
{/if}
