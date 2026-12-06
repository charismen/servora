<script lang="ts">
	import type { Locale } from '$lib/i18n';
	import DatePicker from './DatePicker.svelte';
	import TimePicker from '../time-picker/TimePicker.svelte';

	let {
		value = $bindable(''),
		name = '',
		id,
		required = false,
		disabled = false,
		clearable = false,
		size = 'default',
		locale: localeProp,
		class: className = '',
		onchange
	}: {
		value?: string;
		name?: string;
		id?: string;
		required?: boolean;
		disabled?: boolean;
		clearable?: boolean;
		size?: 'default' | 'sm';
		locale?: Locale;
		class?: string;
		onchange?: (val: string) => void;
	} = $props();

	let datePart = $state('');
	let timePart = $state('');

	function localNowDate(): string {
		const now = new Date();
		const y = now.getFullYear();
		const m = String(now.getMonth() + 1).padStart(2, '0');
		const d = String(now.getDate()).padStart(2, '0');
		return `${y}-${m}-${d}`;
	}

	function localNowTime(): string {
		const now = new Date();
		const h = String(now.getHours()).padStart(2, '0');
		const m = String(now.getMinutes()).padStart(2, '0');
		return `${h}:${m}`;
	}

	$effect(() => {
		const raw = (value ?? '').trim();
		if (!raw) {
			datePart = '';
			timePart = '';
			return;
		}
		const match = /^(\d{4}-\d{2}-\d{2})(?:[T\s](\d{2}:\d{2}))?/.exec(raw);
		if (match) {
			datePart = match[1];
			timePart = match[2] ?? '';
		}
	});

	const combinedValue = $derived(
		datePart && timePart ? `${datePart}T${timePart}` : datePart ? `${datePart}T00:00` : ''
	);

	function commit(nextDate: string, nextTime: string) {
		if (!nextDate && !nextTime) {
			datePart = '';
			timePart = '';
			value = '';
			onchange?.('');
			return;
		}
		const resolvedDate = nextDate || localNowDate();
		const resolvedTime = nextTime || localNowTime();
		datePart = resolvedDate;
		timePart = resolvedTime;
		const next = `${resolvedDate}T${resolvedTime}`;
		value = next;
		onchange?.(next);
	}
</script>

<div class="grid grid-cols-[minmax(0,1fr)_104px] gap-1.5 w-full min-w-0 {className}">
	<input type="hidden" {name} value={combinedValue} />
	<div class="min-w-0">
		<DatePicker
			{id}
			value={datePart}
			{required}
			{disabled}
			{clearable}
			{size}
			align="left"
			locale={localeProp}
			onchange={(nextDate) => commit(nextDate, timePart)}
		/>
	</div>
	<div class="min-w-0">
		<TimePicker
			value={timePart}
			{required}
			{disabled}
			{clearable}
			{size}
			locale={localeProp}
			align="right"
			onchange={(nextTime) => commit(datePart, nextTime)}
		/>
	</div>
</div>
