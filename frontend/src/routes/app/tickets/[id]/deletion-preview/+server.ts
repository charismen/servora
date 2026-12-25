import { json } from '@sveltejs/kit';
import { serverApiRequest, ServerApiError } from '$lib/server/api';
import type { TicketDeletionPreview } from '$lib/types/service-tickets';
import type { RequestHandler } from './$types';

export const GET: RequestHandler = async ({ cookies, fetch, params }) => {
	const token = cookies.get('servora_session');
	if (!token) {
		return json({ messageKey: 'common.sessionExpired', message: 'Unauthorized' }, { status: 401 });
	}

	try {
		const preview = await serverApiRequest<TicketDeletionPreview>(
			fetch,
			`/service-tickets/${params.id}/deletion-preview`,
			{ token }
		);
		return json(preview);
	} catch (error) {
		if (error instanceof ServerApiError) {
			return json({ message: error.message }, { status: error.status });
		}
		return json({ message: 'Failed to load ticket deletion preview.' }, { status: 500 });
	}
};
