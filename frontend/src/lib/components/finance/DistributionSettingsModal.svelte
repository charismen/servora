<script lang="ts">
	import { enhance } from '$app/forms';
	import { fade } from 'svelte/transition';
	import CurrencyInput from '$lib/components/CurrencyInput.svelte';
	import DeleteConfirmButton from '$lib/components/DeleteConfirmButton.svelte';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import type { Locale } from '$lib/i18n';
	import type {
		CostCategoryItem,
		DistributionConfig,
		DistributionOwner,
		DistributionRule,
		FinancialPocketLookup
	} from '$lib/types/finance';
	import { getCurrencySymbol, getDefaultRoundingIncrement } from '$lib/utils/currency';

	let {
		open = $bindable(false),
		config,
		rules = [],
		owners = [],
		pockets = [],
		costCategories = [],
		shopUsers = [],
		locale,
		currencyCode,
		submitting = false,
		handleFormDone,
		t,
		fmtMoney
	}: {
		open: boolean;
		config: DistributionConfig;
		rules: DistributionRule[];
		owners: DistributionOwner[];
		pockets: FinancialPocketLookup[];
		costCategories: CostCategoryItem[];
		shopUsers?: { id: number; fullName: string }[];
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

	let activeSection = $state<'config' | 'rules' | 'owners'>('config');

	let cfgBaseMode = $state('CashBasis');
	let cfgSourcePocketId = $state('');
	let cfgRemainderPocketId = $state('');
	let cfgRoundingMode = $state('RoundDown');
	let cfgRoundingUnit = $state<number | string>(1000);
	let cfgIncludePendingPayroll = $state(true);
	let cfgWarnCashExceedsAccrual = $state(true);

	let ruleName = $state('');
	let ruleType = $state('PercentageOfBase');
	let ruleActionType = $state('TransferToPocket');
	let rulePercentage = $state<number | string>(10);
	let ruleFixedAmount = $state<number | string>(0);
	let ruleTargetPocketId = $state('');
	let ruleCostCategoryId = $state('');

	let ownerName = $state('');
	let ownerShopUserId = $state('');
	let ownerSharePercent = $state<number | string>(50);
	let ownerSourcePocketId = $state('');

	const activePockets = $derived(pockets.filter((p) => p.isActive && !p.archivedAt));
	const activeCategories = $derived(costCategories.filter((c) => c.isActive));
	const currencySymbol = $derived(getCurrencySymbol(currencyCode));

	const baseModeOptions = $derived([
		{ value: 'CashBasis', label: t('finance.distribution.baseMode.CashBasis') },
		{ value: 'AccrualOperatingProfit', label: t('finance.distribution.baseMode.AccrualOperatingProfit') },
		{ value: 'ManualBase', label: t('finance.distribution.baseMode.ManualBase') }
	]);

	const pocketNullableOptions = $derived([
		{ value: '', label: '—' },
		...activePockets.map((p) => ({ value: String(p.id), label: p.name }))
	]);

	const categoryNullableOptions = $derived([
		{ value: '', label: '—' },
		...activeCategories.map((c) => ({ value: String(c.id), label: c.name }))
	]);

	const roundingModeOptions = $derived([
		{ value: 'None', label: t('finance.distribution.roundingModes.None') },
		{ value: 'RoundDown', label: t('finance.distribution.roundingModes.RoundDown') },
		{ value: 'RoundUp', label: t('finance.distribution.roundingModes.RoundUp') },
		{ value: 'RoundNearest', label: t('finance.distribution.roundingModes.RoundNearest') }
	]);

	const ruleTypeOptions = $derived([
		{ value: 'PercentageOfBase', label: t('finance.distribution.ruleTypes.PercentageOfBase') },
		{ value: 'FixedAmount', label: t('finance.distribution.ruleTypes.FixedAmount') },
		{ value: 'PerHeadcount', label: t('finance.distribution.ruleTypes.PerHeadcount') },
		{ value: 'OperationalFloatReplenishment', label: t('finance.distribution.ruleTypes.OperationalFloatReplenishment') }
	]);

	const actionTypeOptions = $derived([
		{ value: 'TransferToPocket', label: t('finance.distribution.actionTypes.TransferToPocket') },
		{ value: 'AllocationExpense', label: t('finance.distribution.actionTypes.AllocationExpense') }
	]);

	const staffLinkOptions = $derived([
		{ value: '', label: t('finance.distribution.staffLinkOptional') },
		...shopUsers.map((su) => ({ value: String(su.id), label: su.fullName }))
	]);

	$effect(() => {
		if (open && config) {
			cfgBaseMode = config.baseMode || 'CashBasis';
			cfgSourcePocketId = config.defaultSourcePocketId ? String(config.defaultSourcePocketId) : '';
			cfgRemainderPocketId = config.remainderTargetPocketId ? String(config.remainderTargetPocketId) : '';
			cfgRoundingMode = config.defaultOwnerRoundingMode || 'RoundDown';
			cfgRoundingUnit = config.defaultOwnerRoundingUnit ?? getDefaultRoundingIncrement(currencyCode);
			cfgIncludePendingPayroll = config.includePendingPayroll;
			cfgWarnCashExceedsAccrual = config.warnCashExceedsAccrual;
		}
	});

	function handleKeydown(event: KeyboardEvent) {
		if (open && event.key === 'Escape' && !submitting) {
			open = false;
		}
	}

	function ruleLabel(key: string, prefix: string): string {
		const fullKey = `finance.distribution.${prefix}.${key}`;
		const translated = t(fullKey);
		return translated === fullKey ? key : translated;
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
			aria-labelledby="dist-settings-title"
			class="w-full max-w-3xl max-h-[88vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
		>
			<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
				<div class="min-w-0">
					<h3 id="dist-settings-title" class="font-subheading text-[17px] font-bold text-ink truncate">
						{t('finance.distribution.configureBtn')}
					</h3>
					<p class="text-xs text-secondary mt-0.5">{t('finance.distribution.title')}</p>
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

			<div class="flex gap-1 px-6 border-b border-stone bg-surface">
				{#each [
					{ id: 'config', label: t('finance.distribution.configTab'), icon: 'tune' },
					{ id: 'rules', label: t('finance.distribution.rulesTab'), icon: 'rule' },
					{ id: 'owners', label: t('finance.distribution.ownersTab'), icon: 'group' }
				] as tab}
					<button
						type="button"
						onclick={() => (activeSection = tab.id as typeof activeSection)}
						class="px-3.5 py-2.5 text-body-sm font-medium border-b-2 transition-colors cursor-pointer inline-flex items-center gap-1.5 {activeSection === tab.id
							? 'border-claytile text-ink font-semibold'
							: 'border-transparent text-secondary hover:text-ink'}"
					>
						<span class="material-symbols-outlined text-[16px]" aria-hidden="true">{tab.icon}</span>
						<span>{tab.label}</span>
					</button>
				{/each}
			</div>

			<div class="p-6 overflow-y-auto space-y-5 custom-scrollbar">
				{#if activeSection === 'config'}
					<form method="POST" action="?/updateDistributionConfig" use:enhance={() => handleFormDone()} class="space-y-4">
						<div class="grid gap-4 sm:grid-cols-2">
							<div>
								<label for="cfg-base-mode" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
									{t('finance.distribution.baseModeLabel')}
								</label>
								<Dropdown id="cfg-base-mode" name="baseMode" bind:value={cfgBaseMode} options={baseModeOptions} />
							</div>
							<div>
								<label for="cfg-src" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
									{t('finance.fields.fromAccount')}
								</label>
								<Dropdown id="cfg-src" name="defaultSourcePocketId" bind:value={cfgSourcePocketId} options={pocketNullableOptions} searchable={activePockets.length > 5} />
							</div>
							<div>
								<label for="cfg-rem" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
									{t('finance.fields.toAccount')}
								</label>
								<Dropdown id="cfg-rem" name="remainderTargetPocketId" bind:value={cfgRemainderPocketId} options={pocketNullableOptions} searchable={activePockets.length > 5} />
							</div>
							<div class="grid grid-cols-2 gap-2.5">
								<div>
									<label for="cfg-rmode" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
										{t('finance.distribution.roundingMode')}
									</label>
									<Dropdown id="cfg-rmode" name="defaultOwnerRoundingMode" bind:value={cfgRoundingMode} options={roundingModeOptions} />
								</div>
								<div>
									<label for="cfg-runit" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
										{t('finance.distribution.roundingUnit')}
									</label>
									<CurrencyInput
										id="cfg-runit"
										name="defaultOwnerRoundingUnit"
										bind:value={cfgRoundingUnit}
										{locale}
										currency={currencyCode}
										prefix={currencySymbol}
									/>
								</div>
							</div>
						</div>

						<div class="space-y-2 pt-1">
							<label class="flex items-center gap-2.5 rounded-xl border border-stone bg-ash/30 px-3.5 py-2.5 text-body-sm text-ink cursor-pointer hover:bg-ash/50 transition-colors">
								<input type="checkbox" name="includePendingPayroll" bind:checked={cfgIncludePendingPayroll} class="h-4 w-4 rounded border-stone accent-ink" />
								<span>{t('finance.distribution.includePendingPayroll')}</span>
							</label>
							<label class="flex items-center gap-2.5 rounded-xl border border-stone bg-ash/30 px-3.5 py-2.5 text-body-sm text-ink cursor-pointer hover:bg-ash/50 transition-colors">
								<input type="checkbox" name="warnCashExceedsAccrual" bind:checked={cfgWarnCashExceedsAccrual} class="h-4 w-4 rounded border-stone accent-ink" />
								<span>{t('finance.distribution.warnCashExceedsAccrual')}</span>
							</label>
						</div>

						<div class="flex justify-end pt-3 border-t border-stone">
							<button
								type="submit"
								disabled={submitting}
								class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
							>
								{#if submitting}
									<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>
								{:else}
									<span class="material-symbols-outlined text-[17px]" aria-hidden="true">save</span>
								{/if}
								<span>{t('common.save')}</span>
							</button>
						</div>
					</form>
				{:else if activeSection === 'rules'}
					<div class="space-y-4">
						{#if rules.length > 0}
							<div class="space-y-2">
								{#each rules as rule}
									<div class="flex items-center justify-between gap-3 rounded-xl border border-stone bg-white px-4 py-3 text-body-sm">
										<div class="min-w-0">
											<div class="font-semibold text-ink truncate">{rule.name}</div>
											<div class="text-caption text-secondary mt-0.5 font-mono tabular-nums">
												{ruleLabel(rule.ruleType, 'ruleTypes')} · {ruleLabel(rule.actionType, 'actionTypes')} · {rule.percentage != null ? `${rule.percentage}%` : fmtMoney(rule.fixedAmount ?? 0)}
											</div>
										</div>
										<form method="POST" action="?/deleteDistributionRule" use:enhance={() => handleFormDone()}>
											<input type="hidden" name="id" value={rule.id} />
											<DeleteConfirmButton
												label={t('common.delete')}
												confirmTitle={t('finance.distribution.deleteRuleConfirmTitle')}
												confirmMessage={t('finance.distribution.deleteRuleConfirmMessage')}
												cancelLabel={t('common.cancel')}
												icon="delete"
												{submitting}
												class="inline-flex items-center gap-1 text-caption font-medium text-error hover:underline cursor-pointer"
											/>
										</form>
									</div>
								{/each}
							</div>
						{/if}

						<form method="POST" action="?/createDistributionRule" use:enhance={() => handleFormDone()} class="grid gap-3 sm:grid-cols-3 rounded-xl border border-dashed border-stone p-4 bg-ash/20">
							<div>
								<label for="new-rule-name" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.ruleName')} *
								</label>
								<input
									id="new-rule-name"
									name="name"
									bind:value={ruleName}
									required
									class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
								/>
							</div>
							<div>
								<label for="new-rule-type" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.ruleType')}
								</label>
								<Dropdown id="new-rule-type" name="ruleType" size="sm" bind:value={ruleType} options={ruleTypeOptions} buttonClass="!h-9" />
							</div>
							<div>
								<label for="new-rule-action" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.actionType')}
								</label>
								<Dropdown id="new-rule-action" name="actionType" size="sm" bind:value={ruleActionType} options={actionTypeOptions} buttonClass="!h-9" />
							</div>
							<div>
								{#if ruleType === 'PercentageOfBase'}
									<label for="new-rule-pct" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
										{t('finance.distribution.percentage')}
									</label>
									<input
										id="new-rule-pct"
										name="percentage"
										type="number"
										step="0.01"
										bind:value={rulePercentage}
										class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
									/>
								{:else}
									<label for="new-rule-fixed" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
										{t('finance.distribution.fixedAmount')}
									</label>
									<CurrencyInput
										id="new-rule-fixed"
										name="fixedAmount"
										bind:value={ruleFixedAmount}
										{locale}
										currency={currencyCode}
										prefix={currencySymbol}
										inputClass="h-9"
									/>
								{/if}
							</div>
							<div>
								{#if ruleActionType === 'TransferToPocket'}
									<label for="new-rule-target" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
										{t('finance.fields.toAccount')}
									</label>
									<Dropdown id="new-rule-target" name="targetPocketId" size="sm" bind:value={ruleTargetPocketId} options={pocketNullableOptions} buttonClass="!h-9" />
								{:else}
									<label for="new-rule-cat" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
										{t('finance.fields.costCategory')}
									</label>
									<Dropdown id="new-rule-cat" name="costCategoryId" size="sm" bind:value={ruleCostCategoryId} options={categoryNullableOptions} buttonClass="!h-9" />
								{/if}
							</div>
							<input type="hidden" name="roundingUnit" value={getDefaultRoundingIncrement(currencyCode)} />
							<div class="flex items-end">
								<button
									type="submit"
									disabled={submitting}
									class="h-9 w-full px-3 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center justify-center gap-1 cursor-pointer disabled:opacity-60"
								>
									<span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
									<span>{t('common.add')}</span>
								</button>
							</div>
						</form>
					</div>
				{:else}
					<div class="space-y-4">
						{#if owners.length > 0}
							<div class="space-y-2">
								{#each owners as owner}
									<div class="flex items-center justify-between gap-3 rounded-xl border border-stone bg-white px-4 py-3 text-body-sm">
										<div class="min-w-0">
											<div class="font-semibold text-ink truncate">{owner.displayName}</div>
											<div class="text-caption text-secondary mt-0.5 font-mono tabular-nums">
												{owner.sharePercent}% · {owner.defaultSourcePocketName || t('finance.distribution.defaultAccountFallback')}
											</div>
										</div>
										<form method="POST" action="?/deleteDistributionOwner" use:enhance={() => handleFormDone()}>
											<input type="hidden" name="id" value={owner.id} />
											<DeleteConfirmButton
												label={t('common.delete')}
												confirmTitle={t('finance.distribution.deleteOwnerConfirmTitle')}
												confirmMessage={t('finance.distribution.deleteOwnerConfirmMessage')}
												cancelLabel={t('common.cancel')}
												icon="delete"
												{submitting}
												class="inline-flex items-center gap-1 text-caption font-medium text-error hover:underline cursor-pointer"
											/>
										</form>
									</div>
								{/each}
							</div>
						{/if}

						<form method="POST" action="?/createDistributionOwner" use:enhance={() => handleFormDone()} class="grid gap-3 sm:grid-cols-2 rounded-xl border border-dashed border-stone p-4 bg-ash/20">
							<div>
								<label for="new-owner-name" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.ownerDisplayName')} *
								</label>
								<input
									id="new-owner-name"
									name="displayName"
									bind:value={ownerName}
									required
									class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
								/>
							</div>
							<div>
								<label for="new-owner-share" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.ownerSharePercent')} *
								</label>
								<input
									id="new-owner-share"
									name="sharePercent"
									type="number"
									step="0.01"
									min="0"
									max="100"
									bind:value={ownerSharePercent}
									required
									class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
								/>
							</div>
							<div>
								<label for="new-owner-staff" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.staffLinkOptional')}
								</label>
								<Dropdown id="new-owner-staff" name="shopUserId" size="sm" bind:value={ownerShopUserId} options={staffLinkOptions} searchable={shopUsers.length > 5} buttonClass="!h-9" />
							</div>
							<div>
								<label for="new-owner-pocket" class="font-label-caps text-secondary text-[10px] font-bold uppercase tracking-wider block mb-1">
									{t('finance.distribution.defaultSourceAccount')}
								</label>
								<Dropdown id="new-owner-pocket" name="defaultSourcePocketId" size="sm" bind:value={ownerSourcePocketId} options={pocketNullableOptions} buttonClass="!h-9" />
							</div>
							<input type="hidden" name="roundingMode" value={config.defaultOwnerRoundingMode || 'RoundDown'} />
							<input type="hidden" name="roundingUnit" value={config.defaultOwnerRoundingUnit || getDefaultRoundingIncrement(currencyCode)} />
							<div class="sm:col-span-2 flex justify-end">
								<button
									type="submit"
									disabled={submitting}
									class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1 cursor-pointer disabled:opacity-60"
								>
									<span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
									<span>{t('common.add')}</span>
								</button>
							</div>
						</form>
					</div>
				{/if}
			</div>
		</div>
	</div>
{/if}
