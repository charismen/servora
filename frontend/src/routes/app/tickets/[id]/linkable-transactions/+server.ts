import { json } from '@sveltejs/kit';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import type { FinancialTransactionPage } from '$lib/types/finance';
import type { RequestHandler } from './$types';

export const GET: RequestHandler = async ({ cookies, fetch, url }) => {
	const token = cookies.get('servora_session');
	if (!token) {
		return json({ messageKey: 'common.sessionExpired', message: 'Unauthorized' }, { status: 401 });
	}

	const search = url.searchParams.get('search')?.trim() ?? '';
	const qs = new URLSearchParams({
		unlinkedOnly: 'true',
		includeVoided: 'false',
		type: 'StandaloneSale,SaleRefund,Purchase,Cost',
		page: '1',
		pageSize: '25'
	});
	if (search) qs.set('search', search);

	try {
		const page = await serverApiRequest<FinancialTransactionPage>(
			fetch,
			`/finance?${qs.toString()}`,
			{ token }
		);
		return json(page);
	} catch (error) {
		if (error instanceof ServerApiError) {
			return json({ message: error.message }, { status: error.status });
		}
		return json({ message: 'Failed to load linkable transactions.' }, { status: 500 });
	}
};
