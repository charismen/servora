<script lang="ts">
	import { enhance } from '$app/forms';
	import DeleteConfirmButton from '$lib/components/DeleteConfirmButton.svelte';
	import PageHeader from '$lib/components/PageHeader.svelte';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import { createTranslator, resolveFeatureConfig } from '$lib/i18n';
	import { toast } from '$lib/stores/toast.svelte';
	import { COUNTRIES, CURRENCIES, getCountryInfo, getCurrencyInfo } from '$lib/utils/currency';
	import { formatEnhanceUnexpectedError } from '$lib/utils/http';
	import type { ActionData, PageData } from './$types';

	let { data, form }: { data: PageData; form: ActionData } = $props();
	const t = $derived(createTranslator(data.locale));

	const initialProfile = $derived(form?.settings ?? data.profile);
	const initialFeatures = $derived(
		resolveFeatureConfig(form?.featureConfig ?? data.user.workspace.featureConfig, data.user.workspace.operatingMode)
	);

	let countryCode = $state('ID');
	let currencyCode = $state('IDR');
	let taxEnabled = $state(false);
	let taxLabel = $state('PPN');
	let taxRegistrationNumber = $state('');
	let defaultTaxCalculationMode = $state<'Exclusive' | 'Inclusive'>('Exclusive');
	let defaultSalesTaxRateId = $state('');
	let defaultPurchaseTaxRateId = $state('');

	let enableFinance = $state(true);
	let enableStandaloneSales = $state(true);
	let enableOperationalFloats = $state(false);
	let enableExternalReconciliation = $state(true);
	let enableMonthEndClose = $state(true);
	let enableProfitDistribution = $state(false);

	let replacePresetsExisting = $state(false);
	let newRateName = $state('');
	let newRateCode = $state('');
	let newRatePercent = $state('0');
	let newRateScope = $state('Both');
	let newRateDefault = $state(false);
	let editingRateId = $state<number | null>(null);
	let editRateName = $state('');
	let editRateCode = $state('');
	let editRatePercent = $state('0');
	let editRateScope = $state('Both');
	let editRateDefault = $state(false);
	let editRateActive = $state(true);
	let busy = $state(false);

	$effect(() => {
		countryCode = initialProfile.countryCode || 'ID';
		currencyCode = initialProfile.currencyCode || 'IDR';
		taxEnabled = Boolean(initialProfile.taxEnabled);
		taxLabel = initialProfile.taxLabel || getCountryInfo(countryCode).defaultTaxLabel;
		taxRegistrationNumber = initialProfile.taxRegistrationNumber || '';
		defaultTaxCalculationMode = initialProfile.defaultTaxCalculationMode === 'Inclusive' ? 'Inclusive' : 'Exclusive';
		defaultSalesTaxRateId = initialProfile.defaultSalesTaxRateId ? String(initialProfile.defaultSalesTaxRateId) : '';
		defaultPurchaseTaxRateId = initialProfile.defaultPurchaseTaxRateId ? String(initialProfile.defaultPurchaseTaxRateId) : '';
	});

	$effect(() => {
		enableFinance = initialFeatures.enableFinance;
		enableStandaloneSales = initialFeatures.enableStandaloneSales;
		enableOperationalFloats = initialFeatures.enableOperationalFloats;
		enableExternalReconciliation = initialFeatures.enableExternalReconciliation;
		enableMonthEndClose = initialFeatures.enableMonthEndClose;
		enableProfitDistribution = initialFeatures.enableProfitDistribution;
	});

	$effect(() => {
		if (form?.message) {
			if (form.ok) toast.success(form.message);
			else toast.error(form.message);
		}
	});

	const selectedCurrency = $derived(getCurrencyInfo(currencyCode));
	const selectedCountry = $derived(getCountryInfo(countryCode));

	const countryOptions = $derived(
		COUNTRIES.map((c) => ({
			value: c.code,
			label: `${c.code} — ${c.name}${c.isAsean ? ' [ASEAN]' : ''}`
		}))
	);

	const currencyOptions = $derived(
		CURRENCIES.map((c) => ({
			value: c.code,
			label: `${c.code} — ${c.name} (${c.symbol})${c.isAsean ? ' [ASEAN]' : ''}`
		}))
	);

	const salesRateOptions = $derived([
		{ value: '', label: t('settings.tax.noneOption') },
		...data.taxRates
			.filter((r) => r.isActive && (r.taxType === 'Sales' || r.taxType === 'Both'))
			.map((r) => ({ value: String(r.id), label: `${r.name} (${r.ratePercent}%)` }))
	]);

	const purchaseRateOptions = $derived([
		{ value: '', label: t('settings.tax.noneOption') },
		...data.taxRates
			.filter((r) => r.isActive && (r.taxType === 'Purchase' || r.taxType === 'Both'))
			.map((r) => ({ value: String(r.id), label: `${r.name} (${r.ratePercent}%)` }))
	]);

	const scopeOptions = $derived([
		{ value: 'Both', label: t('settings.tax.scopeBoth') },
		{ value: 'Sales', label: t('settings.tax.scopeSales') },
		{ value: 'Purchase', label: t('settings.tax.scopePurchase') }
	]);

	function scopeLabel(scope: string) {
		if (scope === 'Sales') return t('settings.tax.scopeSales');
		if (scope === 'Purchase') return t('settings.tax.scopePurchase');
		return t('settings.tax.scopeBoth');
	}

	function handleCountryChange(nextCountry: string) {
		const meta = getCountryInfo(nextCountry);
		currencyCode = meta.defaultCurrencyCode;
		taxLabel = meta.defaultTaxLabel;
	}

	function withToastEnhance() {
		return () => {
			busy = true;
			return async ({ result, update }: { result: { type: string; error?: unknown }; update: () => Promise<void> }) => {
				try {
					if (result.type === 'error') {
						toast.error(formatEnhanceUnexpectedError(result.error, t));
						return;
					}
					await update();
				} finally {
					busy = false;
				}
			};
		};
	}

	function startEditRate(r: (typeof data.taxRates)[number]) {
		editingRateId = r.id;
		editRateName = r.name;
		editRateCode = r.code ?? '';
		editRatePercent = String(r.ratePercent);
		editRateScope = r.taxType;
		editRateDefault = r.isDefault;
		editRateActive = r.isActive;
	}
</script>

<div class="space-y-lg pb-24 max-w-5xl">
	<PageHeader
		items={[
			{ label: t('common.console'), href: '/app' },
			{ label: t('nav.settings'), href: '/app/settings' },
			{ label: t('settings.finance.cardTitle') }
		]}
		title={t('settings.finance.title')}
		subtitle={t('settings.finance.subtitle')}
	/>

	<!-- 1. Country, Currency & Tax Profile -->
	<form
		method="POST"
		action="?/saveProfile"
		use:enhance={withToastEnhance()}
		class="rounded-xl border border-stone bg-white p-lg shadow-2xs space-y-lg"
	>
		<div class="flex flex-wrap items-start justify-between gap-2 border-b border-stone pb-md">
			<div>
				<h2 class="font-subheading text-subheading font-semibold text-primary">{t('settings.finance.localizationCard')}</h2>
				<p class="text-caption text-secondary mt-0.5">{t('settings.finance.aseanPinnedNote')}</p>
			</div>
			<button
				type="submit"
				disabled={busy}
				class="h-9 px-4 rounded-button bg-ink text-white text-body-sm font-medium hover:bg-ink/90 active:scale-[0.99] transition-all disabled:opacity-60 cursor-pointer inline-flex items-center gap-1.5"
			>
				{#if busy}
					<span class="material-symbols-outlined text-[16px] animate-spin" aria-hidden="true">progress_activity</span>
				{:else}
					<span class="material-symbols-outlined text-[17px]" aria-hidden="true">save</span>
				{/if}
				<span>{t('settings.finance.saveProfileBtn')}</span>
			</button>
		</div>

		<div class="grid gap-md sm:grid-cols-2">
			<div class="space-y-1">
				<span class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
					{t('settings.finance.countryLabel')}
				</span>
				<Dropdown
					name="countryCode"
					bind:value={countryCode}
					options={countryOptions}
					searchable={true}
					onchange={handleCountryChange}
				/>
			</div>

			<div class="space-y-1">
				<span class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
					{t('settings.finance.currencyLabel')}
				</span>
				<Dropdown
					name="currencyCode"
					bind:value={currencyCode}
					options={currencyOptions}
					searchable={true}
				/>
				<p class="text-[11px] text-secondary mt-1">
					{t('settings.finance.currencyPrecision', {
						decimals: String(selectedCurrency.decimalPlaces),
						rounding: `${selectedCurrency.symbol} ${selectedCurrency.defaultRoundingIncrement}`
					})}
				</p>
			</div>
		</div>

		<div class="border-t border-stone pt-md space-y-md">
			<h3 class="font-subheading text-body font-semibold text-primary">{t('settings.tax.cardTitle')}</h3>

			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/30 p-md cursor-pointer select-none">
				<input type="checkbox" name="taxEnabled" bind:checked={taxEnabled} class="mt-0.5 h-4 w-4 rounded border-stone text-primary focus:ring-primary" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.tax.enableTax')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.tax.enableTaxDesc')}</span>
				</div>
			</label>

			<div class="grid gap-md sm:grid-cols-2">
				<div class="space-y-1">
					<label for="taxLabel" class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
						{t('settings.tax.taxLabel')}
					</label>
					<input
						id="taxLabel"
						name="taxLabel"
						bind:value={taxLabel}
						placeholder={t('settings.tax.taxLabelPlaceholder')}
						class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none transition-colors"
					/>
				</div>
				<div class="space-y-1">
					<label for="taxRegNumber" class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
						{t('settings.tax.taxRegNumber')} ({selectedCountry.taxIdLabel})
					</label>
					<input
						id="taxRegNumber"
						name="taxRegistrationNumber"
						bind:value={taxRegistrationNumber}
						placeholder={selectedCountry.taxIdLabel}
						class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink placeholder:text-lead font-mono focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none transition-colors"
					/>
				</div>
			</div>

			<div class="grid gap-md sm:grid-cols-3">
				<div class="space-y-1">
					<span class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
						{t('settings.tax.defaultMode')}
					</span>
					<Dropdown
						name="defaultTaxCalculationMode"
						bind:value={defaultTaxCalculationMode}
						options={[
							{ value: 'Exclusive', label: t('settings.tax.modeExclusive') },
							{ value: 'Inclusive', label: t('settings.tax.modeInclusive') }
						]}
					/>
				</div>
				<div class="space-y-1">
					<span class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
						{t('settings.tax.defaultSalesRate')}
					</span>
					<Dropdown name="defaultSalesTaxRateId" bind:value={defaultSalesTaxRateId} options={salesRateOptions} />
				</div>
				<div class="space-y-1">
					<span class="text-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block">
						{t('settings.tax.defaultPurchaseRate')}
					</span>
					<Dropdown name="defaultPurchaseTaxRateId" bind:value={defaultPurchaseTaxRateId} options={purchaseRateOptions} />
				</div>
			</div>
		</div>
	</form>

	<!-- 2. Tax Rates & Country Presets -->
	<section class="rounded-xl border border-stone bg-white p-lg shadow-2xs space-y-md">
		<div class="flex flex-wrap items-center justify-between gap-2 border-b border-stone pb-md">
			<h2 class="font-subheading text-subheading font-semibold text-primary">{t('settings.tax.ratesTitle')}</h2>
			<form method="POST" action="?/applyPresets" use:enhance={withToastEnhance()} class="flex flex-wrap items-center gap-3">
				<input type="hidden" name="countryCode" value={countryCode} />
				<label class="inline-flex items-center gap-1.5 text-caption text-secondary cursor-pointer">
					<input type="checkbox" name="replaceExisting" bind:checked={replacePresetsExisting} class="rounded border-stone text-primary" />
					<span>{t('settings.tax.replaceExisting')}</span>
				</label>
				<button
					type="submit"
					disabled={busy}
					class="h-9 px-3.5 rounded-button border border-stone bg-ash/60 hover:bg-ash text-body-sm font-medium text-primary cursor-pointer inline-flex items-center gap-1.5"
				>
					<span class="material-symbols-outlined text-[16px]">auto_fix_high</span>
					<span>{t('settings.tax.applyPresetsBtn')} ({selectedCountry.name})</span>
				</button>
			</form>
		</div>

		{#if data.taxRates.length > 0}
			<div class="overflow-x-auto border border-stone rounded-lg">
				<table class="w-full text-left text-body-sm">
					<thead class="bg-ash/50 text-caption uppercase text-secondary border-b border-stone">
						<tr>
							<th class="px-3 py-2">{t('settings.tax.rateName')}</th>
							<th class="px-3 py-2">{t('settings.tax.rateCode')}</th>
							<th class="px-3 py-2 text-right">{t('settings.tax.ratePercent')}</th>
							<th class="px-3 py-2">{t('settings.tax.rateScope')}</th>
							<th class="px-3 py-2">{t('settings.tax.active')}</th>
							<th class="px-3 py-2 text-right">{t('finance.table.actions')}</th>
						</tr>
					</thead>
					<tbody class="divide-y divide-stone/60">
						{#each data.taxRates as rate}
							{#if editingRateId === rate.id}
								<tr class="bg-ash/20">
									<td colspan="6" class="p-3">
										<form
											method="POST"
											action="?/updateTaxRate"
											use:enhance={() => {
												busy = true;
												return async ({ result, update }) => {
													try {
														if (result.type === 'success') editingRateId = null;
														await update();
													} finally {
														busy = false;
													}
												};
											}}
											class="grid gap-2 sm:grid-cols-6 items-end"
										>
											<input type="hidden" name="id" value={rate.id} />
											<div class="sm:col-span-2">
												<label for="edit-rate-name-{rate.id}" class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.rateName')}</label>
												<input id="edit-rate-name-{rate.id}" name="name" bind:value={editRateName} required class="w-full h-8 rounded-input border border-stone bg-white px-2.5 text-xs text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
											</div>
											<div>
												<label for="edit-rate-code-{rate.id}" class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.rateCode')}</label>
												<input id="edit-rate-code-{rate.id}" name="code" bind:value={editRateCode} class="w-full h-8 rounded-input border border-stone bg-white px-2.5 text-xs font-mono text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
											</div>
											<div>
												<label for="edit-rate-pct-{rate.id}" class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.ratePercent')}</label>
												<input id="edit-rate-pct-{rate.id}" name="ratePercent" type="number" step="0.001" min="0" max="100" bind:value={editRatePercent} class="w-full h-8 rounded-input border border-stone bg-white px-2.5 text-xs font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
											</div>
											<div>
												<span class="text-[10px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.rateScope')}</span>
												<Dropdown name="taxType" size="sm" bind:value={editRateScope} options={scopeOptions} />
											</div>
											<div class="flex flex-wrap items-center gap-2 justify-end">
												<label class="text-caption inline-flex items-center gap-1 cursor-pointer">
													<input type="checkbox" name="isDefault" bind:checked={editRateDefault} class="rounded border-stone accent-ink" />
													<span>{t('settings.tax.setDefault')}</span>
												</label>
												<label class="text-caption inline-flex items-center gap-1 cursor-pointer">
													<input type="checkbox" name="isActive" bind:checked={editRateActive} class="rounded border-stone accent-ink" />
													<span>{t('settings.tax.active')}</span>
												</label>
												<button type="submit" class="h-8 px-3 rounded-button bg-ink text-white hover:bg-ink/90 text-xs font-medium cursor-pointer">{t('settings.save')}</button>
												<button type="button" onclick={() => (editingRateId = null)} class="h-8 px-3 rounded-button border border-stone bg-white text-ink hover:bg-ash text-xs cursor-pointer">{t('settings.cancel')}</button>
											</div>
										</form>
									</td>
								</tr>
							{:else}
								<tr>
									<td class="px-3 py-2 font-medium text-primary">
										{rate.name}
										{#if rate.isDefault}
											<span class="ml-1.5 rounded bg-ink/10 px-1.5 py-0.5 text-[10px] font-semibold text-ink">{t('settings.tax.setDefault')}</span>
										{/if}
									</td>
									<td class="px-3 py-2 font-mono text-caption text-secondary">{rate.code || '—'}</td>
									<td class="px-3 py-2 text-right font-mono tabular-nums">{rate.ratePercent}%</td>
									<td class="px-3 py-2 text-secondary">{scopeLabel(rate.taxType)}</td>
									<td class="px-3 py-2">
										<span class="rounded-full px-2 py-0.5 text-[11px] font-medium {rate.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-ash text-secondary'}">
											{rate.isActive ? t('settings.tax.active') : t('settings.tax.inactive')}
										</span>
									</td>
									<td class="px-3 py-2 text-right">
										<div class="inline-flex items-center gap-2">
											<button type="button" onclick={() => startEditRate(rate)} class="inline-flex items-center gap-1 text-caption font-medium text-secondary hover:text-ink cursor-pointer">
												<span class="material-symbols-outlined text-[14px]" aria-hidden="true">edit</span>
												<span>{t('common.edit')}</span>
											</button>
											<form method="POST" action="?/deleteTaxRate" use:enhance={withToastEnhance()} class="inline">
												<input type="hidden" name="id" value={rate.id} />
												<DeleteConfirmButton
													label={t('common.delete')}
													confirmTitle={t('settings.tax.deleteConfirmTitle')}
													confirmMessage={t('settings.tax.deleteConfirmMessage')}
													cancelLabel={t('common.cancel')}
													icon="delete"
													submitting={busy}
													class="inline-flex items-center gap-1 text-caption font-medium text-error hover:underline cursor-pointer"
												/>
											</form>
										</div>
									</td>
								</tr>
							{/if}
						{/each}
					</tbody>
				</table>
			</div>
		{/if}

		<!-- Add New Tax Rate -->
		<form method="POST" action="?/createTaxRate" use:enhance={withToastEnhance()} class="grid gap-2.5 sm:grid-cols-6 items-end rounded-xl border border-dashed border-stone bg-ash/20 p-3.5">
			<div class="sm:col-span-2">
				<label for="newRateName" class="text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.rateName')}</label>
				<input id="newRateName" name="name" bind:value={newRateName} required placeholder="VAT 10%" class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
			</div>
			<div>
				<label for="newRateCode" class="text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.rateCode')}</label>
				<input id="newRateCode" name="code" bind:value={newRateCode} placeholder="VAT10" class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm font-mono text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
			</div>
			<div>
				<label for="newRatePercent" class="text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.ratePercent')}</label>
				<input id="newRatePercent" name="ratePercent" type="number" step="0.001" min="0" max="100" bind:value={newRatePercent} required class="w-full h-9 rounded-input border border-stone bg-white px-2.5 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none" />
			</div>
			<div>
				<span class="text-[11px] font-bold uppercase tracking-wider text-secondary block mb-1">{t('settings.tax.rateScope')}</span>
				<Dropdown id="newRateScope" name="taxType" size="sm" bind:value={newRateScope} options={scopeOptions} buttonClass="!h-9" />
			</div>
			<div class="flex items-center gap-2 justify-end">
				<label class="text-caption inline-flex items-center gap-1 cursor-pointer">
					<input type="checkbox" name="isDefault" bind:checked={newRateDefault} class="rounded border-stone accent-ink" />
					<span>{t('settings.tax.setDefault')}</span>
				</label>
				<button type="submit" disabled={busy} class="h-9 px-3.5 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1 cursor-pointer shrink-0 disabled:opacity-60">
					<span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
					<span>{t('settings.tax.addRateBtn')}</span>
				</button>
			</div>
		</form>
	</section>

	<!-- 3. Finance Module Capabilities -->
	<form method="POST" action="?/saveFeatureConfig" use:enhance={withToastEnhance()} class="rounded-xl border border-stone bg-white p-lg shadow-2xs space-y-md">
		<div class="flex flex-wrap items-start justify-between gap-2 border-b border-stone pb-md">
			<div>
				<h2 class="font-subheading text-subheading font-semibold text-primary">{t('settings.financeModules.cardTitle')}</h2>
				<p class="text-caption text-secondary mt-0.5">{t('settings.financeModules.cardDesc')}</p>
			</div>
			<button type="submit" disabled={busy} class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60">
				<span class="material-symbols-outlined text-[16px]" aria-hidden="true">save</span>
				<span>{t('settings.financeModules.saveBtn')}</span>
			</button>
		</div>

		<div class="grid gap-3 sm:grid-cols-2">
			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/20 p-md cursor-pointer transition-colors has-[:checked]:border-ink/40 has-[:checked]:bg-ash/50">
				<input type="checkbox" name="enableFinance" bind:checked={enableFinance} class="mt-0.5 h-4 w-4 rounded border-stone accent-ink" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.financeModules.enableFinance')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.financeModules.enableFinanceDesc')}</span>
				</div>
			</label>
			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/20 p-md cursor-pointer transition-colors has-[:checked]:border-ink/40 has-[:checked]:bg-ash/50">
				<input type="checkbox" name="enableStandaloneSales" bind:checked={enableStandaloneSales} class="mt-0.5 h-4 w-4 rounded border-stone accent-ink" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.financeModules.enableStandaloneSales')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.financeModules.enableStandaloneSalesDesc')}</span>
				</div>
			</label>
			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/20 p-md cursor-pointer transition-colors has-[:checked]:border-ink/40 has-[:checked]:bg-ash/50">
				<input type="checkbox" name="enableOperationalFloats" bind:checked={enableOperationalFloats} class="mt-0.5 h-4 w-4 rounded border-stone accent-ink" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.financeModules.enableOperationalFloats')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.financeModules.enableOperationalFloatsDesc')}</span>
				</div>
			</label>
			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/20 p-md cursor-pointer transition-colors has-[:checked]:border-ink/40 has-[:checked]:bg-ash/50">
				<input type="checkbox" name="enableExternalReconciliation" bind:checked={enableExternalReconciliation} class="mt-0.5 h-4 w-4 rounded border-stone accent-ink" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.financeModules.enableExternalReconciliation')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.financeModules.enableExternalReconciliationDesc')}</span>
				</div>
			</label>
			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/20 p-md cursor-pointer transition-colors has-[:checked]:border-ink/40 has-[:checked]:bg-ash/50">
				<input type="checkbox" name="enableMonthEndClose" bind:checked={enableMonthEndClose} class="mt-0.5 h-4 w-4 rounded border-stone accent-ink" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.financeModules.enableMonthEndClose')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.financeModules.enableMonthEndCloseDesc')}</span>
				</div>
			</label>
			<label class="flex items-start gap-sm rounded-xl border border-stone bg-ash/20 p-md cursor-pointer transition-colors has-[:checked]:border-ink/40 has-[:checked]:bg-ash/50">
				<input type="checkbox" name="enableProfitDistribution" bind:checked={enableProfitDistribution} class="mt-0.5 h-4 w-4 rounded border-stone accent-ink" />
				<div>
					<span class="font-semibold text-primary text-body-sm block">{t('settings.financeModules.enableProfitDistribution')}</span>
					<span class="text-caption text-secondary block mt-0.5">{t('settings.financeModules.enableProfitDistributionDesc')}</span>
				</div>
			</label>
		</div>
	</form>

	<!-- 4. Quick Setup Templates -->
	<section class="rounded-xl border border-stone bg-white p-lg shadow-2xs space-y-md">
		<div class="border-b border-stone pb-md">
			<h2 class="font-subheading text-subheading font-semibold text-primary">{t('settings.financeTemplates.cardTitle')}</h2>
			<p class="text-caption text-secondary mt-0.5">{t('settings.financeTemplates.cardDesc')}</p>
		</div>

		<div class="grid gap-md md:grid-cols-3">
			{#each [
				{ key: 'retail_repair_sme', title: t('settings.financeTemplates.retailTitle'), desc: t('settings.financeTemplates.retailDesc') },
				{ key: 'partnership_profit_split', title: t('settings.financeTemplates.partnershipTitle'), desc: t('settings.financeTemplates.partnershipDesc') },
				{ key: 'internal_cost_center', title: t('settings.financeTemplates.internalTitle'), desc: t('settings.financeTemplates.internalDesc') }
			] as tpl}
				<form method="POST" action="?/applyTemplate" use:enhance={withToastEnhance()} class="flex flex-col justify-between rounded-xl border border-stone bg-surface p-md space-y-3">
					<input type="hidden" name="templateKey" value={tpl.key} />
					<div>
						<h3 class="font-semibold text-primary text-body">{tpl.title}</h3>
						<p class="text-caption text-secondary mt-1">{tpl.desc}</p>
					</div>
					<button type="submit" disabled={busy} class="h-9 w-full rounded-button border border-stone bg-white hover:bg-ash text-body-sm font-medium text-primary cursor-pointer">
						{t('settings.financeTemplates.applyBtn')}
					</button>
				</form>
			{/each}
		</div>
	</section>
</div>
