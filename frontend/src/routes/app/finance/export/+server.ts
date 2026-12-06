import { error } from '@sveltejs/kit';
import { env as privateEnv } from '$env/dynamic/private';
import { env as publicEnv } from '$env/dynamic/public';
import type { RequestHandler } from './$types';

export const GET: RequestHandler = async ({ url, cookies, fetch, locals }) => {
	const token = cookies.get('servora_session');
	if (!token) throw error(401, 'Unauthorized');

	const year = url.searchParams.get('year') ?? String(new Date().getFullYear());
	const month = url.searchParams.get('month') ?? String(new Date().getMonth() + 1);
	const format = url.searchParams.get('format') ?? 'xlsx';
	const locale = url.searchParams.get('locale') ?? locals.locale ?? 'en';

	const apiBaseUrl =
		privateEnv.INTERNAL_API_BASE_URL ??
		publicEnv.PUBLIC_API_BASE_URL ??
		'http://localhost:5051/api/v1';

	const target = `${apiBaseUrl.replace(/\/+$/, '')}/finance/reports/monthly/export?year=${encodeURIComponent(year)}&month=${encodeURIComponent(month)}&format=${encodeURIComponent(format)}&locale=${encodeURIComponent(locale)}`;

	const response = await fetch(target, {
		headers: {
			Authorization: `Bearer ${token}`
		}
	});

	if (!response.ok) {
		throw error(response.status, 'Failed to export financial report');
	}

	const bytes = await response.arrayBuffer();
	const contentType = response.headers.get('content-type') ?? 'application/octet-stream';
	const disposition = response.headers.get('content-disposition') ?? `attachment; filename="monthly-financial-report-${year}-${month}.${format}"`;

	return new Response(bytes, {
		status: 200,
		headers: {
			'Content-Type': contentType,
			'Content-Disposition': disposition
		}
	});
};
