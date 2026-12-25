<script lang="ts">
	import { page } from '$app/stores';
	import { createTranslator, resolveLocale } from '$lib/i18n';

	const locale = $derived(resolveLocale($page.data?.locale));
	const t = $derived(createTranslator(locale));

	const status = $derived($page.status || 500);
	const icon = $derived(
		status === 429
			? 'hourglass_top'
			: status === 404
				? 'search_off'
				: status === 502 || status === 503 || status === 504
					? 'cloud_off'
					: 'error'
	);
	const title = $derived(
		status === 429
			? t('common.tooManyRequestsTitle')
			: status === 404
				? t('common.notFoundTitle')
				: status === 502 || status === 503 || status === 504
					? t('common.serverUnavailableTitle')
					: t('common.errorTitle')
	);
	const description = $derived.by(() => {
		if (status === 429) return t('common.tooManyRequests');
		if (status === 404) return t('common.notFoundDescription');
		if (status === 502 || status === 503 || status === 504) return t('common.serverUnavailable');
		const rawMessage = $page.error?.message;
		if (rawMessage) {
			const translated = t(rawMessage);
			if (translated !== rawMessage) return translated;
		}
		return t('common.error');
	});
</script>

<svelte:head>
	<title>{status} · {title}</title>
</svelte:head>

<div class="min-h-screen bg-paper flex items-center justify-center p-6">
	<div class="w-full max-w-md rounded-xl border border-stone bg-white p-8 shadow-sm text-center">
		<div class="mx-auto mb-4 flex h-12 w-12 items-center justify-center rounded-full bg-ash text-ink">
			<span class="material-symbols-outlined text-[24px]" aria-hidden="true">{icon}</span>
		</div>

		<p class="text-xs font-semibold uppercase tracking-wider text-secondary mb-2">{status}</p>
		<h1 class="text-xl font-semibold text-ink mb-2">{title}</h1>
		<p class="text-sm text-metal leading-relaxed mb-6">{description}</p>

		<div class="flex flex-col sm:flex-row items-center justify-center gap-3">
			<button
				type="button"
				class="button w-full sm:w-auto inline-flex items-center justify-center gap-1.5 cursor-pointer"
				onclick={() => window.location.reload()}
			>
				<span class="material-symbols-outlined text-[16px]" aria-hidden="true">refresh</span>
				<span>{t('common.retry')}</span>
			</button>
			<a
				href="/app"
				class="w-full sm:w-auto inline-flex items-center justify-center gap-1.5 px-4 py-2 text-sm font-medium text-metal hover:text-ink border border-stone rounded-[10px] hover:bg-ash transition-colors"
			>
				<span class="material-symbols-outlined text-[16px]" aria-hidden="true">arrow_back</span>
				<span>{t('common.backToWorkspace')}</span>
			</a>
		</div>
	</div>
</div>
