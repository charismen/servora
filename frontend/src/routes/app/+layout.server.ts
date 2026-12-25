import { error, redirect } from '@sveltejs/kit';
import { resolveClientIp, serverApiRequest, ServerApiError } from '$lib/server/api';
import { can, permissions } from '$lib/auth/permissions';
import type { CurrentUser } from '$lib/types/auth';
import type { ShopProfileSettings } from '$lib/types/settings';
import type { ActivityPage } from '$lib/types/activity';
import type { WorkspaceBlueprintConfig } from '$lib/types/blueprints';
import type { LayoutServerLoad } from './$types';

export const load: LayoutServerLoad = async ({ cookies, fetch, request, getClientAddress }) => {
	const token = cookies.get('servora_session');

	if (!token) {
		throw redirect(303, '/login');
	}

	const clientIp = resolveClientIp({ request, getClientAddress });

	try {
		const [user, shopProfile, blueprintConfig] = await Promise.all([
			serverApiRequest<CurrentUser>(fetch, '/auth/me', { token, clientIp }),
			serverApiRequest<ShopProfileSettings>(fetch, '/settings/shop-profile', { token, clientIp }).catch(() => null),
			serverApiRequest<WorkspaceBlueprintConfig>(fetch, '/blueprints/workspace-config', { token, clientIp }).catch(() => null)
		]);
		const activityPage = can(user.permissions, permissions.reportsRead)
			? await serverApiRequest<ActivityPage>(fetch, '/activity?page=1&pageSize=5', { token, clientIp }).catch(() => null)
			: null;
		return { user, shopProfile, blueprintConfig, recentActivities: activityPage?.items ?? [] };
	} catch (err) {
		if (err instanceof ServerApiError) {
			if (err.status === 401 || err.status === 403) {
				cookies.delete('servora_session', { path: '/' });
				throw redirect(303, '/login');
			}
			if (err.status === 429) {
				throw error(429, 'common.tooManyRequests');
			}
			throw error(err.status >= 400 && err.status < 600 ? err.status : 503, 'common.serverUnavailable');
		}
		throw error(503, 'common.serverUnavailable');
	}
};
