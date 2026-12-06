import { json, error } from '@sveltejs/kit';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import type { FinancialTransactionDetail } from '$lib/types/finance';
import type { RequestHandler } from './$types';

export const GET: RequestHandler = async ({ params, cookies, fetch }) => {
	const token = cookies.get('servora_session');
	if (!token) throw error(401, 'Unauthorized');

	const id = Number(params.id);
	if (!Number.isFinite(id) || id <= 0) throw error(400, 'Invalid transaction ID');

	try {
		const detail = await serverApiRequest<FinancialTransactionDetail>(fetch, `/finance/${id}`, { token });
		return json(detail);
	} catch (err) {
		if (err instanceof ServerApiError) throw error(err.status, err.message);
		throw error(500, 'Failed to load transaction detail');
	}
};
