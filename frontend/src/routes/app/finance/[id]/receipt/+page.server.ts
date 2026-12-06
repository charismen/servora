import { error, redirect } from '@sveltejs/kit';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import type { SaleReceipt } from '$lib/types/finance';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ parent, params, cookies, fetch }) => {
	await parent();
	const token = cookies.get('servora_session');
	if (!token) throw redirect(303, '/login');

	const id = Number(params.id);
	if (!Number.isFinite(id) || id <= 0) throw error(400, 'Invalid transaction ID');

	try {
		const receipt = await serverApiRequest<SaleReceipt>(fetch, `/finance/${id}/receipt`, { token });
		return { receipt };
	} catch (err) {
		if (err instanceof ServerApiError) throw error(err.status, err.message);
		throw error(500, 'Receipt not found');
	}
};
