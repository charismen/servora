<script lang="ts">
	import { enhance } from '$app/forms';
	import { createTranslator, formatCurrency, formatDate, type Locale } from '$lib/i18n';
	import { toast } from '$lib/stores/toast.svelte';
	import type { TicketDeletionPreview } from '$lib/types/service-tickets';

	let {
		open = false,
		ticket = null,
		locale = 'en',
		currencyCode = 'IDR',
		formAction = '?/deleteTicket',
		onclose,
		onsuccess
	}: {
		open: boolean;
		ticket: { id: number; ticketNumber: string } | null;
		locale?: Locale;
		currencyCode?: string;
		formAction?: string;
		onclose: () => void;
		onsuccess?: () => void;
	} = $props();

	const t = $derived(createTranslator(locale));

	let loading = $state(false);
	let loadError = $state('');
	let submitError = $state('');
	let submitting = $state(false);
	let preview = $state<TicketDeletionPreview | null>(null);
	let linkedTransactionMode = $state<'void_all' | 'void_payments_unlink_manual'>('void_all');
	let voidReason = $state('');
	let lastLoadedKey = $state('');

	function txTypeLabel(type: string) {
		const key = `finance.types.${type}`;
		const translated = t(key);
		return translated === key ? type : translated;
	}

	async function fetchPreview(target: { id: number; ticketNumber: string }) {
		loading = true;
		loadError = '';
		submitError = '';
		preview = null;
		voidReason = t('tickets.deleteModal.defaultVoidReason').replace('{ticketNumber}', target.ticketNumber);

		try {
			const res = await fetch(`/app/tickets/${target.id}/deletion-preview`);
			if (!res.ok) {
				let msg = res.statusText || t('tickets.deleteModal.loadFailed');
				try {
					const payload = await res.json();
					if (typeof payload?.message === 'string' && payload.message.trim()) {
						msg = payload.message;
					}
				} catch {
					// keep default error message
				}
				loadError = msg;
				return;
			}
			const data = (await res.json()) as TicketDeletionPreview;
			preview = data;
			if (data.hasManualTransactions && !data.canVoidAll && data.canUnlinkManual) {
				linkedTransactionMode = 'void_payments_unlink_manual';
			} else {
				linkedTransactionMode = 'void_all';
			}
		} catch {
			loadError = t('tickets.deleteModal.loadFailed');
		} finally {
			loading = false;
		}
	}

	$effect(() => {
		if (!open || !ticket) {
			lastLoadedKey = '';
			return;
		}
		const key = `${ticket.id}:${ticket.ticketNumber}`;
		if (key !== lastLoadedKey) {
			lastLoadedKey = key;
			fetchPreview(ticket);
		}
	});

	const needsVoidReason = $derived(
		Boolean(
			preview?.hasActiveLinkedTransactions &&
				(preview.hasTicketPayments || (preview.hasManualTransactions && linkedTransactionMode === 'void_all'))
		)
	);

	const canSubmit = $derived.by(() => {
		if (loading || submitting || loadError || !preview || !ticket) return false;
		if (!preview.hasActiveLinkedTransactions) return true;
		if (preview.hasManualTransactions) {
			if (linkedTransactionMode === 'void_all' && !preview.canVoidAll) return false;
			if (linkedTransactionMode === 'void_payments_unlink_manual' && !preview.canUnlinkManual) return false;
		} else if (!preview.canVoidAll) {
			return false;
		}
		if (needsVoidReason && !voidReason.trim()) return false;
		return true;
	});

	function handleBackdropClick(event: MouseEvent) {
		if (event.target === event.currentTarget && !submitting) {
			onclose();
		}
	}

	function handleKeydown(event: KeyboardEvent) {
		if (event.key === 'Escape' && open && !submitting) {
			onclose();
		}
	}
</script>

<svelte:window onkeydown={handleKeydown} />

{#if open && ticket}
	<!-- svelte-ignore a11y_click_events_have_key_events -->
	<!-- svelte-ignore a11y_no_static_element_interactions -->
	<div
		class="fixed inset-0 z-50 flex items-center justify-center bg-ink/45 backdrop-blur-[2px] p-4"
		onclick={handleBackdropClick}
	>
		<div
			class="w-full max-w-xl rounded-2xl border border-stone bg-white shadow-2xl overflow-hidden flex flex-col max-h-[90vh]"
			role="dialog"
			aria-modal="true"
			aria-labelledby="ticket-delete-modal-title"
		>
			<!-- Header -->
			<div class="flex items-start justify-between gap-3 px-6 py-4 border-b border-stone shrink-0">
				<div class="flex items-start gap-3 min-w-0">
					<div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-full border border-rose-200 bg-rose-50 text-rose-600">
						<span class="material-symbols-outlined text-[20px]" aria-hidden="true">warning</span>
					</div>
					<div class="min-w-0">
						<h3 id="ticket-delete-modal-title" class="text-base font-bold text-ink m-0">
							{t('tickets.deleteModal.title')}
						</h3>
						<p class="text-xs text-secondary mt-0.5 mb-0 font-mono font-semibold">{ticket.ticketNumber}</p>
					</div>
				</div>
				<button
					type="button"
					disabled={submitting}
					onclick={onclose}
					aria-label={t('common.close')}
					class="h-8 w-8 inline-flex items-center justify-center rounded-lg text-secondary hover:text-ink hover:bg-ash transition-colors cursor-pointer disabled:opacity-50"
				>
					<span class="material-symbols-outlined text-[18px]" aria-hidden="true">close</span>
				</button>
			</div>

			<!-- Form -->
			<form
				method="POST"
				action={formAction}
				class="flex flex-col flex-1 min-h-0"
				use:enhance={() => {
					const targetTicketNumber = ticket?.ticketNumber ?? '';
					submitting = true;
					submitError = '';
					return async ({ result, update }) => {
						submitting = false;
						if (result.type === 'success') {
							toast.success(t('tickets.deleteModal.deletedToast').replace('{ticketNumber}', targetTicketNumber));
							await update({ reset: false, invalidateAll: true });
							onclose();
							onsuccess?.();
						} else if (result.type === 'failure') {
							const data = result.data as { message?: string } | undefined;
							submitError = data?.message || t('tickets.deleteModal.deleteFailed');
						} else if (result.type === 'error') {
							submitError = t('tickets.deleteModal.deleteFailed');
						}
					};
				}}
			>
				<input type="hidden" name="id" value={ticket.id} />
				{#if preview?.hasActiveLinkedTransactions}
					<input type="hidden" name="linkedTransactionMode" value={linkedTransactionMode} />
				{/if}

				<div class="p-6 space-y-4 overflow-y-auto flex-1 min-h-0">
					{#if loading}
						<div class="flex items-center justify-center gap-2.5 py-8 text-sm text-secondary">
							<span class="material-symbols-outlined text-[20px] animate-spin" aria-hidden="true">progress_activity</span>
							<span>{t('tickets.deleteModal.checkingTransactions')}</span>
						</div>
					{:else if loadError}
						<div class="rounded-xl border border-rose-200 bg-rose-50 p-4 text-xs text-rose-800 space-y-2">
							<p class="font-semibold m-0">{loadError}</p>
							<button
								type="button"
								class="inline-flex items-center gap-1 rounded-button border border-rose-300 bg-white px-2.5 py-1 text-xs font-semibold text-rose-700 hover:bg-rose-50 cursor-pointer"
								onclick={() => ticket && fetchPreview(ticket)}
							>
								<span class="material-symbols-outlined text-[14px]" aria-hidden="true">refresh</span>
								<span>{t('common.retry')}</span>
							</button>
						</div>
					{:else if preview && !preview.hasActiveLinkedTransactions}
						<p class="text-body-sm text-secondary m-0 leading-relaxed">
							{t('tickets.deleteModal.noLinkedMessage').replace('{ticketNumber}', ticket.ticketNumber)}
						</p>
					{:else if preview && preview.hasActiveLinkedTransactions}
						<div class="rounded-xl border border-amber-200 bg-amber-50/80 p-3.5 text-xs text-amber-900 flex items-start gap-2.5">
							<span class="material-symbols-outlined text-[18px] text-amber-700 shrink-0 mt-0.5" aria-hidden="true">receipt_long</span>
							<div class="space-y-1">
								<p class="font-semibold m-0">
									{t('tickets.deleteModal.linkedAlertTitle').replace('{count}', String(preview.activeLinkedTransactions.length))}
								</p>
								<p class="m-0 leading-relaxed text-amber-800">
									{t('tickets.deleteModal.linkedAlertBody')}
								</p>
							</div>
						</div>

						<!-- Active Linked Transactions List -->
						<div class="rounded-xl border border-stone overflow-hidden">
							<div class="px-3.5 py-2 bg-surface-container-low border-b border-stone flex items-center justify-between text-[11px] font-bold uppercase tracking-wider text-secondary">
								<span>{t('tickets.deleteModal.linkedTransactionsList')}</span>
								<span class="font-mono">{preview.activeLinkedTransactions.length}</span>
							</div>
							<div class="divide-y divide-stone/60 max-h-52 overflow-y-auto">
								{#each preview.activeLinkedTransactions as tx (tx.id)}
									<div class="px-3.5 py-2.5 text-xs space-y-1 bg-white">
										<div class="flex items-center justify-between gap-3">
											<div class="min-w-0 flex flex-wrap items-center gap-1.5">
												<span class="font-mono font-bold text-ink">{tx.transactionNumber}</span>
												<span class="px-1.5 py-0.5 rounded text-[10px] font-semibold uppercase border {tx.isTicketPayment ? 'bg-sky-50 text-sky-800 border-sky-200' : 'bg-ash text-secondary border-stone'}">
													{txTypeLabel(tx.type)}
												</span>
											</div>
											<span class="font-mono font-bold tabular-nums shrink-0 {tx.direction === 'In' ? 'text-emerald-700' : 'text-rose-700'}">
												{tx.direction === 'In' ? '+' : '-'}{formatCurrency(tx.amount, locale, currencyCode)}
											</span>
										</div>
										<div class="flex items-center justify-between gap-2 text-[11px] text-secondary">
											<span class="truncate">{tx.pocketName}</span>
											<span class="tabular-nums shrink-0">{formatDate(tx.transactionDate, locale, { dateStyle: 'medium' })}</span>
										</div>
										{#if tx.blockingReason}
											<p class="text-[11px] font-medium text-rose-700 bg-rose-50 border border-rose-200 rounded px-2 py-1 m-0">
												{tx.blockingReason}
											</p>
										{/if}
									</div>
								{/each}
							</div>
						</div>

						<!-- Resolution Mode Choice -->
						{#if preview.hasManualTransactions}
							<div class="space-y-2">
								<span class="text-label-caps font-label-caps text-secondary uppercase block text-[11px] font-bold">
									{t('tickets.deleteModal.chooseAction')}
								</span>

								<label
									class="flex items-start gap-2.5 rounded-xl border p-3 text-xs transition-colors {preview.canVoidAll ? 'cursor-pointer' : 'opacity-60 cursor-not-allowed'} {linkedTransactionMode === 'void_all' ? 'border-rose-300 bg-rose-50/50' : 'border-stone bg-white hover:bg-ash/30'}"
								>
									<input
										type="radio"
										class="mt-0.5 accent-rose-700"
										name="linkedTransactionModeChoice"
										value="void_all"
										disabled={!preview.canVoidAll}
										bind:group={linkedTransactionMode}
									/>
									<div class="space-y-0.5 min-w-0">
										<span class="font-semibold text-ink block">{t('tickets.deleteModal.modeVoidAllTitle')}</span>
										<span class="text-secondary block leading-relaxed">{t('tickets.deleteModal.modeVoidAllHint')}</span>
										{#if preview.requiresTransactionsManageToVoidManual}
											<span class="text-rose-700 font-medium block mt-1">{t('tickets.deleteModal.requiresManagePermission')}</span>
										{/if}
									</div>
								</label>

								<label
									class="flex items-start gap-2.5 rounded-xl border p-3 text-xs transition-colors {preview.canUnlinkManual ? 'cursor-pointer' : 'opacity-60 cursor-not-allowed'} {linkedTransactionMode === 'void_payments_unlink_manual' ? 'border-claytile bg-tertiary-container/40' : 'border-stone bg-white hover:bg-ash/30'}"
								>
									<input
										type="radio"
										class="mt-0.5 accent-claytile"
										name="linkedTransactionModeChoice"
										value="void_payments_unlink_manual"
										disabled={!preview.canUnlinkManual}
										bind:group={linkedTransactionMode}
									/>
									<div class="space-y-0.5 min-w-0">
										<span class="font-semibold text-ink block">
											{preview.hasTicketPayments
												? t('tickets.deleteModal.modeVoidPaymentsUnlinkManualTitle')
												: t('tickets.deleteModal.modeUnlinkManualOnlyTitle')}
										</span>
										<span class="text-secondary block leading-relaxed">
											{preview.hasTicketPayments
												? t('tickets.deleteModal.modeVoidPaymentsUnlinkManualHint')
												: t('tickets.deleteModal.modeUnlinkManualOnlyHint')}
										</span>
									</div>
								</label>
							</div>
						{/if}

						{#if preview.hasTicketPayments && !preview.canVoidAll && !preview.hasManualTransactions}
							<div class="rounded-xl border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-xs text-rose-800 font-medium">
								{t('tickets.deleteModal.blockedByClosedOrStock')}
							</div>
						{/if}

						<!-- Void Reason -->
						{#if needsVoidReason}
							<div class="space-y-1.5">
								<label for="ticket-delete-void-reason" class="block text-xs font-semibold text-primary">
									{t('tickets.deleteModal.voidReasonLabel')} *
								</label>
								<textarea
									id="ticket-delete-void-reason"
									name="voidReason"
									rows="2"
									maxlength="500"
									required
									bind:value={voidReason}
									placeholder={t('tickets.deleteModal.voidReasonPlaceholder')}
									class="w-full rounded-input border border-stone bg-white px-3 py-2 text-body-sm text-primary placeholder:text-lead focus:border-claytile focus:ring-2 focus:ring-claytile/20 focus:outline-none"
								></textarea>
							</div>
						{/if}
					{/if}

					{#if submitError}
						<div class="rounded-xl border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-xs text-rose-800 font-medium">
							{submitError}
						</div>
					{/if}
				</div>

				<!-- Footer -->
				<div class="flex justify-end gap-2.5 px-6 py-3.5 border-t border-stone bg-surface-container-low/50 shrink-0">
					<button
						type="button"
						disabled={submitting}
						onclick={onclose}
						class="h-9 px-4 rounded-button border border-stone bg-white text-xs font-semibold text-secondary hover:text-ink hover:bg-ash transition-colors cursor-pointer disabled:opacity-50"
					>
						{t('common.cancel')}
					</button>
					<button
						type="submit"
						disabled={!canSubmit}
						class="h-9 px-4 rounded-button bg-rose-700 text-white text-xs font-semibold hover:bg-rose-800 transition-colors inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
					>
						{#if submitting}
							<span class="material-symbols-outlined text-[15px] animate-spin" aria-hidden="true">progress_activity</span>
							<span>{t('tickets.deleteModal.deleting')}</span>
						{:else}
							<span class="material-symbols-outlined text-[15px]" aria-hidden="true">delete</span>
							<span>
								{preview?.hasActiveLinkedTransactions
									? t('tickets.deleteModal.confirmWithTransactions')
									: t('tickets.deleteModal.confirmDelete')}
							</span>
						{/if}
					</button>
				</div>
			</form>
		</div>
	</div>
{/if}
