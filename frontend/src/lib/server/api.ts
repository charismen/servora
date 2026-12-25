import { env as publicEnv } from '$env/dynamic/public';
import { env as privateEnv } from '$env/dynamic/private';

export class ServerApiError extends Error {
	constructor(
		message: string,
		public readonly status: number,
		public readonly details?: unknown
	) {
		super(message);
		this.name = 'ServerApiError';
	}
}

type RequestOptions = Omit<RequestInit, 'body'> & {
	body?: unknown;
	token?: string;
	workspaceId?: number | string;
	clientIp?: string;
};

export function resolveClientIp(event: {
	request?: Request;
	getClientAddress?: () => string;
}): string | undefined {
	if (event.getClientAddress) {
		try {
			const addr = event.getClientAddress();
			if (addr) return addr;
		} catch {
			// adapter-node throws if ADDRESS_HEADER is configured but absent
		}
	}

	const forwardedFor = event.request?.headers.get('x-forwarded-for');
	if (forwardedFor) {
		const first = forwardedFor.split(',')[0]?.trim();
		if (first) return first;
	}

	const realIp = event.request?.headers.get('x-real-ip')?.trim();
	return realIp || undefined;
}

export async function serverApiRequest<TResponse>(
	fetcher: typeof fetch,
	path: string,
	options: RequestOptions = {}
): Promise<TResponse> {
	const apiBaseUrl =
		privateEnv.INTERNAL_API_BASE_URL ||
		publicEnv.PUBLIC_API_BASE_URL ||
		'http://localhost:5051/api/v1';
	const { body, token, workspaceId, clientIp, ...fetchOptions } = options;
	const headers = new Headers(fetchOptions.headers);
	headers.set('Accept', 'application/json');
	const isFormData = body instanceof FormData;

	if (body !== undefined && !isFormData) {
		headers.set('Content-Type', 'application/json');
	}

	if (token) {
		headers.set('Authorization', `Bearer ${token}`);
	}

	if (workspaceId !== undefined && workspaceId !== '') {
		headers.set('X-Workspace-Id', String(workspaceId));
	}

	if (clientIp && !headers.has('X-Forwarded-For')) {
		headers.set('X-Forwarded-For', clientIp);
	}

	const requestBody: BodyInit | undefined =
		body === undefined
			? undefined
			: isFormData
				? (body as FormData)
				: JSON.stringify(body);

	let response: Response;
	try {
		response = await fetcher(`${apiBaseUrl.replace(/\/+$/, '')}${path}`, {
			...fetchOptions,
			headers,
			body: requestBody
		});
	} catch {
		throw new ServerApiError(`API unavailable at ${apiBaseUrl}`, 503);
	}

	const contentType = response.headers.get('content-type')?.toLowerCase() ?? '';
	const rawText = await response.text();
	let payload: unknown = rawText;
	if (contentType.includes('json') && rawText.trim().length > 0) {
		try {
			payload = JSON.parse(rawText);
		} catch {
			payload = rawText;
		}
	}

	if (!response.ok) {
		const message = extractErrorMessage(payload) || response.statusText || 'API request failed';
		throw new ServerApiError(message, response.status, payload);
	}

	return payload as TResponse;
}

function extractErrorMessage(payload: unknown): string {
	if (typeof payload === 'string') {
		const trimmed = payload.trim();
		if (trimmed.startsWith('{') && trimmed.endsWith('}')) {
			try {
				return extractErrorMessage(JSON.parse(trimmed));
			} catch {
				return payload;
			}
		}
		if (trimmed.startsWith('<')) {
			const titleMatch = /<title[^>]*>([^<]+)<\/title>/i.exec(trimmed);
			return titleMatch?.[1]?.trim() ?? '';
		}
		return payload;
	}
	if (!payload || typeof payload !== 'object') return '';
	if ('detail' in payload && payload.detail) return String(payload.detail);
	if ('errors' in payload && payload.errors && typeof payload.errors === 'object') {
		return Object.values(payload.errors)
			.flatMap((value) => (Array.isArray(value) ? value : [value]))
			.filter(Boolean)
			.map(String)
			.join(' ');
	}
	if ('title' in payload && payload.title) return String(payload.title);
	return '';
}
