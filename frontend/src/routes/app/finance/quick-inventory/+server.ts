import { json, error } from '@sveltejs/kit';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import type { RequestHandler } from './$types';

export const POST: RequestHandler = async ({ request, cookies, fetch }) => {
	const token = cookies.get('servora_session');
	if (!token) throw error(401, 'Unauthorized');

	let body: Record<string, unknown>;
	try {
		body = await request.json();
	} catch {
		throw error(400, 'Invalid JSON body');
	}

	try {
		const created = await serverApiRequest<{
			id: number;
			sku: string;
			name: string;
			unit: string;
			costPrice: number;
			salePrice: number;
			onHandQuantity: number;
		}>(fetch, '/finance/quick-inventory', {
			method: 'POST',
			token,
			body: {
				name: String(body.name ?? '').trim(),
				sku: body.sku ? String(body.sku).trim() : null,
				unit: body.unit ? String(body.unit).trim() : null,
				costPrice: Number(body.costPrice ?? 0) || 0,
				salePrice: Number(body.salePrice ?? 0) || 0,
				itemType: body.itemType ? String(body.itemType) : null,
				initialStock: body.initialStock ? Number(body.initialStock) : null
			}
		});
		return json(created, { status: 201 });
	} catch (err) {
		if (err instanceof ServerApiError) throw error(err.status, err.message);
		throw error(500, 'Failed to quick-create inventory item');
	}
};
