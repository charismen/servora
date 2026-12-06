<script lang="ts">
	import { invalidateAll } from '$app/navigation';
	import PageHeader from '$lib/components/PageHeader.svelte';
	import { createTranslator, formatCurrency, resolveBlueprintLabel } from '$lib/i18n';
	import { toast } from '$lib/stores/toast.svelte';
	import type { PageData } from './$types';

	let { data }: { data: PageData } = $props();
	const t = $derived(createTranslator(data.locale));

	async function switchTo(workspaceId: number) {
		const res = await fetch('/app/switch-workspace', {
			method: 'POST',
			headers: { 'Content-Type': 'application/json' },
			body: JSON.stringify({ workspaceId })
		});
		if (res.ok) {
			toast.success(t('workspaces.switched'));
			await invalidateAll();
			window.location.href = '/app';
		} else {
			toast.error(t('common.error'));
		}
	}
</script>

<div class="space-y-6">
	<PageHeader
		items={[
			{ label: t('nav.dashboard'), href: '/app' },
			{ label: t('organization.title') }
		]}
		title={data.summary?.organizationName ?? t('organization.title')}
		subtitle={t('organization.subtitle')}
	>
		{#snippet actions()}
			<a
				href="/app/onboarding?mode=create"
				class="rounded-xl bg-ink px-4 py-2 text-xs font-semibold text-surface transition hover:bg-claytile"
			>
				+ {t('workspaces.createNew')}
			</a>
		{/snippet}
	</PageHeader>

	{#if data.summary}
		<div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-6">
			{#each [
				{ label: t('organization.totalWorkspaces'), value: data.summary.totalWorkspaces },
				{ label: t('organization.totalOpenTickets'), value: data.summary.totalOpenTickets },
				{ label: t('organization.totalOverdue'), value: data.summary.totalOverdueTickets },
				{ label: t('organization.totalCompletedToday'), value: data.summary.totalCompletedToday },
				{ label: t('organization.totalAssets'), value: data.summary.totalServiceAssets },
				{ label: t('organization.totalDuePm'), value: data.summary.totalDueMaintenanceSchedules }
			] as stat}
				<div class="rounded-2xl border border-stone bg-white p-4 shadow-xs">
					<div class="text-[11px] font-semibold uppercase tracking-wide text-secondary">{stat.label}</div>
					<div class="mt-1 text-2xl font-bold tabular-nums text-ink">{stat.value}</div>
				</div>
			{/each}
		</div>

		<div class="rounded-2xl border border-stone bg-white p-5 shadow-xs">
			<h2 class="mb-4 text-sm font-semibold text-ink">{t('organization.workspaceBreakdown')}</h2>
			<div class="overflow-x-auto">
				<table class="w-full text-left text-xs">
					<thead class="border-b border-stone text-[11px] uppercase tracking-wide text-secondary">
						<tr>
							<th class="pb-2.5 pr-4">{t('onboarding.workspaceName')}</th>
							<th class="pb-2.5 pr-4">{t('onboarding.step2')}</th>
							<th class="pb-2.5 pr-4">{t('organization.totalOpenTickets')}</th>
							<th class="pb-2.5 pr-4">{t('organization.totalOverdue')}</th>
							<th class="pb-2.5 pr-4">{t('organization.totalAssets')}</th>
							<th class="pb-2.5 pr-4">{t('organization.totalDuePm')}</th>
							<th class="pb-2.5 pr-4">{t('organization.monthNetRevenue')}</th>
							<th class="pb-2.5 pr-4">{t('organization.monthNetCashflow')}</th>
							<th class="pb-2.5 pr-4">{t('organization.totalCashBalance')}</th>
							<th class="pb-2.5 text-right"></th>
						</tr>
					</thead>
					<tbody class="divide-y divide-stone/60 tabular-nums">
						{#each data.summary.workspaces as ws (ws.workspaceId)}
							<tr>
								<td class="py-3 pr-4">
									<div class="font-semibold text-ink">{ws.name}</div>
									<div class="mt-0.5 text-[11.5px] text-secondary">{resolveBlueprintLabel(ws.industryBlueprintKey, data.locale)} · {ws.currencyCode}</div>
								</td>
								<td class="py-3 pr-4">
									<span class="rounded-full bg-ash px-2 py-0.5 text-[11px] font-medium text-ink">
										{t(`workspaces.mode.${ws.operatingMode}`)}
									</span>
								</td>
								<td class="py-3 pr-4 font-semibold text-ink">{ws.openTickets}</td>
								<td class="py-3 pr-4 font-semibold {ws.overdueTickets > 0 ? 'text-red-600' : 'text-slate-600'}">{ws.overdueTickets}</td>
								<td class="py-3 pr-4 text-slate-700">{ws.activeServiceAssets}</td>
								<td class="py-3 pr-4 font-semibold {ws.dueMaintenanceSchedules > 0 ? 'text-amber-700' : 'text-slate-600'}">{ws.dueMaintenanceSchedules}</td>
								<td class="py-3 pr-4 font-medium text-ink">
									{#if ws.financeEnabled}
										{formatCurrency(ws.monthNetRevenue ?? 0, data.locale, ws.currencyCode)}
									{:else}
										<span class="rounded bg-ash px-2 py-0.5 text-[10.5px] text-secondary">{t('organization.financeDisabledBadge')}</span>
									{/if}
								</td>
								<td class="py-3 pr-4 font-mono font-medium {(ws.monthNetCashflow ?? 0) < 0 ? 'text-rose-700' : 'text-emerald-700'}">
									{ws.financeEnabled ? formatCurrency(ws.monthNetCashflow ?? 0, data.locale, ws.currencyCode) : '—'}
								</td>
								<td class="py-3 pr-4 font-mono font-semibold text-ink">
									{ws.financeEnabled ? formatCurrency(ws.totalCashBalance ?? 0, data.locale, ws.currencyCode) : '—'}
								</td>
								<td class="py-3 text-right">
									<button
										type="button"
										onclick={() => switchTo(ws.workspaceId)}
										class="rounded-lg border border-stone px-3 py-1 text-xs font-semibold text-ink transition hover:border-claytile hover:text-claytile"
									>
										{t('organization.switchToWorkspace')}
									</button>
								</td>
							</tr>
						{/each}
					</tbody>
				</table>
			</div>
		</div>

		{#if data.summary.currencyRollups && data.summary.currencyRollups.length > 0}
			<div class="rounded-2xl border border-stone bg-white p-5 shadow-xs space-y-3">
				<div>
					<h2 class="text-sm font-semibold text-ink">{t('organization.financeSectionTitle')}</h2>
					<p class="text-[11.5px] text-secondary mt-0.5">{t('organization.currencyRollupsTitle')}</p>
				</div>
				<div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
					{#each data.summary.currencyRollups as rollup (rollup.currencyCode)}
						<div class="rounded-xl border border-stone bg-ash/20 p-4 space-y-2">
							<div class="flex items-center justify-between">
								<span class="rounded bg-ink px-2 py-0.5 text-[11px] font-mono font-bold text-white">{rollup.currencyCode}</span>
								<span class="text-[11px] text-secondary">{rollup.workspaceCount} {t('nav.workspace')}</span>
							</div>
							<div class="grid grid-cols-2 gap-2 text-xs pt-1">
								<div>
									<div class="text-[10.5px] text-secondary">{t('organization.monthNetRevenue')}</div>
									<div class="font-mono font-semibold text-ink">{formatCurrency(rollup.monthNetRevenue, data.locale, rollup.currencyCode)}</div>
								</div>
								<div>
									<div class="text-[10.5px] text-secondary">{t('organization.monthOutflows')}</div>
									<div class="font-mono font-semibold text-rose-700">{formatCurrency(rollup.monthOperatingOutflows, data.locale, rollup.currencyCode)}</div>
								</div>
								<div>
									<div class="text-[10.5px] text-secondary">{t('organization.monthNetCashflow')}</div>
									<div class="font-mono font-semibold {rollup.monthNetCashflow < 0 ? 'text-rose-700' : 'text-emerald-700'}">{formatCurrency(rollup.monthNetCashflow, data.locale, rollup.currencyCode)}</div>
								</div>
								<div>
									<div class="text-[10.5px] text-secondary">{t('organization.totalCashBalance')}</div>
									<div class="font-mono font-bold text-ink">{formatCurrency(rollup.totalCashBalance, data.locale, rollup.currencyCode)}</div>
								</div>
							</div>
						</div>
					{/each}
				</div>
			</div>
		{/if}
	{:else}
		<div class="rounded-2xl border border-stone bg-white p-8 text-center text-sm text-slate-500">
			{t('common.noOptions')}
		</div>
	{/if}
</div>
