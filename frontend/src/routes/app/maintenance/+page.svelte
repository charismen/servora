<script lang="ts">
	import { enhance } from '$app/forms';
	import { fade } from 'svelte/transition';
	import DeleteConfirmButton from '$lib/components/DeleteConfirmButton.svelte';
	import PageHeader from '$lib/components/PageHeader.svelte';
	import { DatePicker } from '$lib/components/ui/date-picker';
	import Dropdown from '$lib/components/ui/dropdown/Dropdown.svelte';
	import { can, permissions } from '$lib/auth/permissions';
	import { createTranslator, formatDate, resolveTerminology } from '$lib/i18n';
	import { toast } from '$lib/stores/toast.svelte';
	import type { MaintenanceSchedule } from '$lib/types/maintenance';
	import { formatEnhanceUnexpectedError } from '$lib/utils/http';
	import type { ActionData, PageData } from './$types';

	let { data, form }: { data: PageData; form: ActionData } = $props();
	const t = $derived(createTranslator(data.locale));
	const terms = $derived(resolveTerminology(data.user.workspace.terminology, data.locale));
	const canWrite = $derived(can(data.user.permissions, permissions.maintenanceWrite));
	const canDelete = $derived(can(data.user.permissions, permissions.maintenanceDelete));

	let submitting = $state(false);
	let showCreateModal = $state(false);
	let completeCycleTarget = $state<MaintenanceSchedule | null>(null);
	let completeMeterReading = $state('');

	// Create form state
	let scheduleTitle = $state('');
	let serviceAssetId = $state('');
	let serviceTemplateId = $state('');
	let triggerType = $state<'Calendar' | 'Meter' | 'Both'>('Calendar');
	let intervalValue = $state(3);
	let intervalUnit = $state('Months');
	let nextDueAt = $state('');
	let meterInterval = $state('');
	let nextDueMeter = $state('');
	let defaultLocationType = $state('InShop');
	let leadTimeDays = $state(7);
	let description = $state('');
	let autoCreateTicket = $state(false);

	$effect(() => {
		if (!form) return;
		const payload = form as { success?: boolean; message?: string; messageKey?: string };
		const translated = payload.messageKey ? t(payload.messageKey) : '';
		const msg = (translated && translated !== payload.messageKey ? translated : payload.message) || '';
		if (!msg) return;
		if (payload.success) toast.success(msg);
		else toast.error(msg);
	});

	function openCreateModal() {
		scheduleTitle = '';
		serviceAssetId = '';
		serviceTemplateId = '';
		triggerType = 'Calendar';
		intervalValue = 3;
		intervalUnit = 'Months';
		nextDueAt = '';
		meterInterval = '';
		nextDueMeter = '';
		defaultLocationType = 'InShop';
		leadTimeDays = 7;
		description = '';
		autoCreateTicket = false;
		showCreateModal = true;
	}

	function openCompleteCycleModal(sched: MaintenanceSchedule) {
		completeCycleTarget = sched;
		completeMeterReading = sched.currentMeterReading != null ? String(sched.currentMeterReading) : '';
	}

	function handleKeydown(event: KeyboardEvent) {
		if (event.key !== 'Escape' || submitting) return;
		if (completeCycleTarget) {
			completeCycleTarget = null;
			return;
		}
		if (showCreateModal) {
			showCreateModal = false;
		}
	}

	function withActionEnhance(onSuccess: (() => void) | undefined = undefined) {
		return () => {
			submitting = true;
			return async ({
				result,
				update
			}: {
				result: { type: string; error?: unknown };
				update: () => Promise<void>;
			}) => {
				try {
					if (result.type === 'error') {
						toast.error(formatEnhanceUnexpectedError(result.error, t));
						return;
					}
					if (result.type === 'success') {
						onSuccess?.();
					}
					await update();
				} finally {
					submitting = false;
				}
			};
		};
	}

	const assetOptions = $derived([
		{ value: '', label: t('maintenance.selectAsset') },
		...data.assets.map((asset) => ({
			value: String(asset.id),
			label: `${asset.brand} ${asset.model}${asset.serialNumber ? ` (${asset.serialNumber})` : ''}${asset.customerName ? ` — ${asset.customerName}` : ''}`
		}))
	]);

	const templateOptions = $derived([
		{ value: '', label: t('maintenance.selectTemplate') },
		...data.templates.map((tpl) => ({ value: String(tpl.id), label: tpl.name }))
	]);

	const triggerOptions = $derived([
		{ value: 'Calendar', label: t('maintenance.triggerCalendar') },
		{ value: 'Meter', label: t('maintenance.triggerMeter') },
		{ value: 'Both', label: t('maintenance.triggerBoth') }
	]);

	const unitOptions = $derived([
		{ value: 'Days', label: t('maintenance.unitDays') },
		{ value: 'Weeks', label: t('maintenance.unitWeeks') },
		{ value: 'Months', label: t('maintenance.unitMonths') }
	]);

	const locationOptions = $derived([
		{ value: 'InShop', label: t('fieldService.inShop') },
		{ value: 'OnSite', label: t('fieldService.onSite') },
		{ value: 'PickupDelivery', label: t('fieldService.pickupDelivery') }
	]);

	const dueCount = $derived(data.schedules.filter((s) => s.isDue).length);
	const upcomingCount = $derived(data.schedules.filter((s) => !s.isDue && s.isUpcoming).length);
	const autoCount = $derived(data.schedules.filter((s) => s.autoCreateTicket).length);

	function formatIntervalSummary(sched: MaintenanceSchedule): string {
		const parts: string[] = [];
		if (sched.intervalValue && sched.intervalUnit) {
			const unitKey =
				sched.intervalUnit === 'Days'
					? 'maintenance.unitDays'
					: sched.intervalUnit === 'Weeks'
						? 'maintenance.unitWeeks'
						: 'maintenance.unitMonths';
			parts.push(`${sched.intervalValue} ${t(unitKey)}`);
		}
		if (sched.meterInterval) {
			parts.push(`${sched.meterInterval}${sched.meterUnit ? ` ${sched.meterUnit}` : ''}`);
		}
		return parts.join(' / ') || '—';
	}
</script>

<svelte:window onkeydown={handleKeydown} />

<div class="space-y-lg pb-24">
	<PageHeader
		items={[
			{ label: t('nav.dashboard'), href: '/app' },
			{ label: t('nav.maintenance') }
		]}
		title={t('maintenance.title')}
		subtitle={t('maintenance.subtitle')}
	>
		{#snippet actions()}
			{#if canWrite}
				<form method="POST" action="?/runDueCheck" use:enhance={withActionEnhance()}>
					<button
						type="submit"
						disabled={submitting}
						class="h-9 px-3.5 rounded-button border border-stone bg-white text-ink hover:bg-ash transition-colors text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
					>
						<span class="material-symbols-outlined text-[17px]" aria-hidden="true">fact_check</span>
						<span>{t('maintenance.runDueCheck')}</span>
					</button>
				</form>
				<button
					type="button"
					onclick={openCreateModal}
					class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 active:scale-[0.99] transition-all text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer"
				>
					<span class="material-symbols-outlined text-[18px]" aria-hidden="true">add</span>
					<span>{t('maintenance.newSchedule')}</span>
				</button>
			{/if}
		{/snippet}
	</PageHeader>

	<!-- Summary KPI Strip -->
	<div class="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">
				{t('maintenance.summaryTotal')}
			</div>
			<div class="mt-1 text-2xl font-mono font-bold tabular-nums text-ink">{data.schedules.length}</div>
		</div>
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">
				{t('maintenance.summaryDue')}
			</div>
			<div class="mt-1 text-2xl font-mono font-bold tabular-nums {dueCount > 0 ? 'text-error' : 'text-ink'}">{dueCount}</div>
		</div>
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">
				{t('maintenance.summaryUpcoming')}
			</div>
			<div class="mt-1 text-2xl font-mono font-bold tabular-nums {upcomingCount > 0 ? 'text-warning' : 'text-ink'}">{upcomingCount}</div>
		</div>
		<div class="rounded-xl border border-stone bg-white p-4 shadow-2xs">
			<div class="font-label-caps text-[11px] font-bold uppercase tracking-wider text-secondary">
				{t('maintenance.summaryAuto')}
			</div>
			<div class="mt-1 text-2xl font-mono font-bold tabular-nums text-ink">{autoCount}</div>
		</div>
	</div>

	<!-- Filter tabs -->
	<div class="flex flex-wrap items-center gap-2 border-b border-stone pb-3">
		<a
			href="/app/maintenance"
			class="h-8 px-3.5 rounded-button border text-xs font-semibold inline-flex items-center gap-1.5 transition-colors {!data.dueOnly
				? 'border-ink bg-ink text-white'
				: 'border-stone bg-white text-secondary hover:bg-ash hover:text-ink'}"
		>
			<span class="material-symbols-outlined text-[15px]" aria-hidden="true">event_repeat</span>
			<span>{t('maintenance.filterAll')}</span>
		</a>
		<a
			href="/app/maintenance?dueOnly=true"
			class="h-8 px-3.5 rounded-button border text-xs font-semibold inline-flex items-center gap-1.5 transition-colors {data.dueOnly
				? 'border-claytile bg-claytile text-white'
				: 'border-stone bg-white text-secondary hover:bg-ash hover:text-ink'}"
		>
			<span class="material-symbols-outlined text-[15px]" aria-hidden="true">notifications_active</span>
			<span>{t('maintenance.filterDue')}</span>
		</a>
	</div>

	{#if data.schedules.length === 0}
		<div class="rounded-xl border border-dashed border-stone bg-white p-12 text-center shadow-2xs space-y-3">
			<div class="mx-auto flex h-12 w-12 items-center justify-center rounded-full border border-stone bg-ash text-secondary">
				<span class="material-symbols-outlined text-[24px]" aria-hidden="true">event_repeat</span>
			</div>
			<p class="text-body-sm text-secondary max-w-md mx-auto">{t('maintenance.empty')}</p>
			{#if canWrite}
				<button
					type="button"
					onclick={openCreateModal}
					class="h-9 px-4 rounded-button bg-ink text-white hover:bg-ink/90 text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer"
				>
					<span class="material-symbols-outlined text-[17px]" aria-hidden="true">add</span>
					<span>{t('maintenance.emptyAction')}</span>
				</button>
			{/if}
		</div>
	{:else}
		<div class="grid gap-4 md:grid-cols-2">
			{#each data.schedules as sched (sched.id)}
				<div class="flex flex-col justify-between rounded-xl border border-stone bg-white p-5 shadow-2xs space-y-4">
					<div class="space-y-3">
						<div class="flex items-start justify-between gap-3">
							<div class="min-w-0">
								<h3 class="text-body font-bold text-ink leading-snug">{sched.title}</h3>
								<p class="mt-0.5 text-xs text-secondary truncate">
									{sched.assetDisplayName}
									{#if sched.assetIdentifier}<span class="font-mono text-overcast"> · {sched.assetIdentifier}</span>{/if}
									<span> · {sched.customerName}</span>
								</p>
							</div>
							<span class="shrink-0 rounded-full border px-2.5 py-0.5 text-[11px] font-semibold {sched.isDue
								? 'border-error/25 bg-error-container text-on-error-container'
								: sched.isUpcoming
									? 'border-amber-200 bg-amber-50 text-amber-800'
									: 'border-emerald-200 bg-emerald-50 text-emerald-700'}">
								{sched.isDue ? t('maintenance.badgeDue') : sched.isUpcoming ? t('maintenance.badgeUpcoming') : t('maintenance.badgeScheduled')}
							</span>
						</div>

						{#if sched.description}
							<p class="text-xs text-secondary leading-relaxed line-clamp-2">{sched.description}</p>
						{/if}

						<div class="grid grid-cols-2 sm:grid-cols-3 gap-2.5 rounded-lg border border-stone/70 bg-ash/40 p-3 text-xs">
							<div>
								<span class="text-[11px] uppercase tracking-wider text-secondary block">{t('maintenance.nextDueAt')}</span>
								<div class="font-mono font-semibold text-ink tabular-nums mt-0.5">
									{sched.nextDueAt ? formatDate(sched.nextDueAt, data.locale) : '—'}
								</div>
							</div>
							<div>
								<span class="text-[11px] uppercase tracking-wider text-secondary block">{t('maintenance.nextDueMeter')}</span>
								<div class="font-mono font-semibold text-ink tabular-nums mt-0.5">
									{sched.nextDueMeter != null ? `${sched.currentMeterReading ?? 0} / ${sched.nextDueMeter} ${sched.meterUnit ?? ''}` : '—'}
								</div>
							</div>
							<div>
								<span class="text-[11px] uppercase tracking-wider text-secondary block">{t('maintenance.intervalSummary')}</span>
								<div class="font-mono font-semibold text-ink tabular-nums mt-0.5">
									{formatIntervalSummary(sched)}
								</div>
							</div>
						</div>

						<div class="flex flex-wrap items-center gap-2 text-xs text-secondary">
							{#if sched.autoCreateTicket}
								<span class="inline-flex items-center gap-1 rounded border border-stone bg-surface px-2 py-0.5 text-[11px] font-medium text-ink">
									<span class="material-symbols-outlined text-[13px] text-claytile" aria-hidden="true">bolt</span>
									<span>{t('maintenance.autoTicketEnabled')}</span>
								</span>
							{/if}
							{#if sched.serviceTemplateName}
								<span class="inline-flex items-center gap-1 rounded border border-stone bg-surface px-2 py-0.5 text-[11px] text-secondary">
									<span class="material-symbols-outlined text-[13px]" aria-hidden="true">checklist</span>
									<span>{sched.serviceTemplateName}</span>
								</span>
							{/if}
							{#if sched.lastGeneratedTicketNumber}
								<span>
									{terms.ticketSingular}:
									<a href="/app/tickets/{sched.lastGeneratedTicketId}" class="font-mono font-semibold text-claytile hover:underline">
										{sched.lastGeneratedTicketNumber}
									</a>
								</span>
							{/if}
						</div>
					</div>

					{#if canWrite || canDelete}
						<div class="flex flex-wrap items-center justify-end gap-2 border-t border-stone/70 pt-3">
							{#if canWrite}
								<form method="POST" action="?/generateTicket" use:enhance={withActionEnhance()}>
									<input type="hidden" name="id" value={sched.id} />
									<button
										type="submit"
										disabled={submitting}
										class="h-8 px-3 rounded-button bg-ink text-white hover:bg-ink/90 text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
									>
										<span class="material-symbols-outlined text-[15px]" aria-hidden="true">build</span>
										<span>{t('maintenance.generateNow')}</span>
									</button>
								</form>
								<button
									type="button"
									disabled={submitting}
									onclick={() => openCompleteCycleModal(sched)}
									class="h-8 px-3 rounded-button border border-stone bg-white text-ink hover:bg-ash text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60"
								>
									<span class="material-symbols-outlined text-[15px] text-success" aria-hidden="true">task_alt</span>
									<span>{t('maintenance.markCompleted')}</span>
								</button>
							{/if}
							{#if canDelete}
								<form method="POST" action="?/delete" use:enhance={withActionEnhance()}>
									<input type="hidden" name="id" value={sched.id} />
									<DeleteConfirmButton
										label={t('common.delete')}
										confirmTitle={t('maintenance.deleteConfirmTitle')}
										confirmMessage={t('maintenance.deleteConfirmMessage')}
										cancelLabel={t('common.cancel')}
										icon="delete"
										{submitting}
										class="h-8 px-2.5 rounded-button border border-error/25 bg-white text-error hover:bg-error-container text-xs font-medium inline-flex items-center gap-1 cursor-pointer"
									/>
								</form>
							{/if}
						</div>
					{/if}
				</div>
			{/each}
		</div>
	{/if}
</div>

<!-- Create Maintenance Schedule Modal -->
{#if showCreateModal && canWrite}
	<div
		transition:fade={{ duration: 150 }}
		class="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4 overflow-y-auto"
		role="presentation"
		onclick={(e) => {
			if (e.target === e.currentTarget && !submitting) showCreateModal = false;
		}}
	>
		<div
			role="dialog"
			aria-modal="true"
			aria-labelledby="pm-create-title"
			class="w-full max-w-2xl max-h-[90vh] flex flex-col rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
		>
			<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3 shrink-0">
				<div class="min-w-0">
					<h3 id="pm-create-title" class="font-subheading text-[17px] font-bold text-ink truncate">
						{t('maintenance.newSchedule')}
					</h3>
					<p class="text-xs text-secondary mt-0.5">{t('maintenance.modalSubtitle')}</p>
				</div>
				<button
					type="button"
					disabled={submitting}
					onclick={() => (showCreateModal = false)}
					aria-label={t('common.close')}
					class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors shrink-0"
				>
					<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
				</button>
			</div>

			<form
				method="POST"
				action="?/create"
				use:enhance={withActionEnhance(() => (showCreateModal = false))}
				class="flex-1 min-h-0 flex flex-col"
			>

			<div class="p-6 overflow-y-auto space-y-4 custom-scrollbar">
				<div class="grid gap-4 sm:grid-cols-2">
					<div class="sm:col-span-2">
						<label for="pm-title" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('maintenance.scheduleTitle')} *
						</label>
						<input
							id="pm-title"
							name="title"
							bind:value={scheduleTitle}
							required
							class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none transition-colors"
						/>
					</div>

					<div>
						<label for="pm-asset" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{terms.assetSingular} *
						</label>
						<Dropdown
							id="pm-asset"
							name="serviceAssetId"
							bind:value={serviceAssetId}
							options={assetOptions}
							searchable={true}
							required={true}
							searchPlaceholder={t('common.search')}
							noOptionsLabel={t('common.noOptions')}
						/>
					</div>

					<div>
						<label for="pm-template" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('maintenance.template')}
						</label>
						<Dropdown
							id="pm-template"
							name="serviceTemplateId"
							bind:value={serviceTemplateId}
							options={templateOptions}
							searchable={data.templates.length > 5}
							searchPlaceholder={t('common.search')}
							noOptionsLabel={t('common.noOptions')}
						/>
					</div>

					<div>
						<label for="pm-trigger" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('maintenance.triggerType')}
						</label>
						<Dropdown
							id="pm-trigger"
							name="triggerType"
							bind:value={triggerType}
							options={triggerOptions}
						/>
					</div>

					<div>
						<label for="pm-location" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('fieldService.locationType')}
						</label>
						<Dropdown
							id="pm-location"
							name="defaultLocationType"
							bind:value={defaultLocationType}
							options={locationOptions}
						/>
					</div>

					{#if triggerType === 'Calendar' || triggerType === 'Both'}
						<div class="grid grid-cols-2 gap-2">
							<div>
								<label for="pm-int-val" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
									{t('maintenance.intervalValue')}
								</label>
								<input
									id="pm-int-val"
									name="intervalValue"
									type="number"
									min="1"
									bind:value={intervalValue}
									class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
								/>
							</div>
							<div>
								<label for="pm-int-unit" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
									{t('maintenance.intervalUnit')}
								</label>
								<Dropdown
									id="pm-int-unit"
									name="intervalUnit"
									bind:value={intervalUnit}
									options={unitOptions}
								/>
							</div>
						</div>

						<div>
							<label for="pm-next-due" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('maintenance.nextDueAt')}
							</label>
							<DatePicker
								id="pm-next-due"
								name="nextDueAt"
								bind:value={nextDueAt}
								clearable={true}
								locale={data.locale}
							/>
						</div>
					{/if}

					{#if triggerType === 'Meter' || triggerType === 'Both'}
						<div>
							<label for="pm-meter-int" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('maintenance.meterInterval')}
							</label>
							<input
								id="pm-meter-int"
								name="meterInterval"
								type="number"
								step="any"
								min="1"
								placeholder="5000"
								bind:value={meterInterval}
								class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono tabular-nums text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
							/>
						</div>
						<div>
							<label for="pm-next-meter" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
								{t('maintenance.nextDueMeter')}
							</label>
							<input
								id="pm-next-meter"
								name="nextDueMeter"
								type="number"
								step="any"
								bind:value={nextDueMeter}
								class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
							/>
						</div>
					{/if}

					<div>
						<label for="pm-lead" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('maintenance.leadTimeDays')}
						</label>
						<input
							id="pm-lead"
							name="leadTimeDays"
							type="number"
							min="1"
							bind:value={leadTimeDays}
							class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
						/>
					</div>
				</div>

				<div>
					<label for="pm-desc" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
						{t('maintenance.description')}
					</label>
					<textarea
						id="pm-desc"
						name="description"
						rows="2"
						bind:value={description}
						placeholder={t('maintenance.descriptionPlaceholder')}
						class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-ink placeholder:text-lead focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
					></textarea>
				</div>

				<label class="flex items-center gap-2.5 rounded-xl border border-stone bg-ash/30 px-4 py-3 text-body-sm text-ink cursor-pointer select-none hover:bg-ash/50 transition-colors">
					<input type="checkbox" name="autoCreateTicket" bind:checked={autoCreateTicket} class="h-4 w-4 rounded border-stone accent-ink cursor-pointer" />
					<span class="font-medium">{t('maintenance.autoCreateTicket')}</span>
				</label>
			</div>

			<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex items-center justify-end gap-2.5 shrink-0">
				<button
					type="button"
					disabled={submitting}
					onclick={() => (showCreateModal = false)}
					class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer disabled:opacity-50"
				>
					{t('common.cancel')}
				</button>
				<button
					type="submit"
					disabled={submitting}
					class="h-10 px-5 rounded-button bg-ink text-white hover:bg-ink/90 active:scale-[0.99] transition-all text-body-sm font-medium inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60 disabled:cursor-not-allowed"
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

<!-- Complete Maintenance Cycle Modal -->
{#if completeCycleTarget}
	<div
		transition:fade={{ duration: 150 }}
		class="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4 overflow-y-auto"
		role="presentation"
		onclick={(e) => {
			if (e.target === e.currentTarget && !submitting) completeCycleTarget = null;
		}}
	>
		<div
			role="dialog"
			aria-modal="true"
			aria-labelledby="pm-complete-title"
			class="w-full max-w-md rounded-2xl bg-white border border-stone shadow-2xl overflow-hidden my-auto"
		>
		<form
			method="POST"
			action="?/completeCycle"
			use:enhance={withActionEnhance(() => (completeCycleTarget = null))}
		>
			<input type="hidden" name="id" value={completeCycleTarget.id} />

			<div class="px-6 py-4 border-b border-stone bg-surface-container-low flex items-center justify-between gap-3">
				<div class="min-w-0">
					<h3 id="pm-complete-title" class="font-subheading text-[17px] font-bold text-ink truncate">
						{t('maintenance.completeCycleTitle')}
					</h3>
					<p class="text-xs text-secondary mt-0.5 truncate">{completeCycleTarget.title}</p>
				</div>
				<button
					type="button"
					disabled={submitting}
					onclick={() => (completeCycleTarget = null)}
					aria-label={t('common.close')}
					class="w-8 h-8 rounded-lg hover:bg-ash text-secondary hover:text-ink flex items-center justify-center cursor-pointer transition-colors shrink-0"
				>
					<span class="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
				</button>
			</div>

			<div class="p-6 space-y-4">
				<p class="text-body-sm text-secondary">{t('maintenance.completeCycleSubtitle')}</p>

				{#if completeCycleTarget.triggerType === 'Meter' || completeCycleTarget.triggerType === 'Both'}
					<div>
						<label for="pm-complete-meter" class="font-label-caps text-secondary text-[11px] font-bold uppercase tracking-wider block mb-1.5 leading-4">
							{t('maintenance.currentMeterInput')} {completeCycleTarget.meterUnit ? `(${completeCycleTarget.meterUnit})` : ''}
						</label>
						<input
							id="pm-complete-meter"
							name="meterReading"
							type="number"
							step="any"
							bind:value={completeMeterReading}
							class="w-full h-10 rounded-input border border-stone bg-white px-3 text-body-sm font-mono tabular-nums text-ink focus:border-ink focus:ring-2 focus:ring-focus-blue/25 focus:outline-none"
						/>
					</div>
				{:else}
					<input type="hidden" name="meterReading" value="" />
				{/if}
			</div>

			<div class="px-6 py-4 border-t border-stone bg-surface-container-low/50 flex items-center justify-end gap-2.5">
				<button
					type="button"
					disabled={submitting}
					onclick={() => (completeCycleTarget = null)}
					class="h-10 px-4 rounded-button border border-stone bg-white text-ink hover:bg-ash text-body-sm font-medium cursor-pointer"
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
						<span class="material-symbols-outlined text-[17px]" aria-hidden="true">task_alt</span>
						<span>{t('maintenance.markCompleted')}</span>
					{/if}
				</button>
			</div>
		</form>
		</div>
	</div>
{/if}
