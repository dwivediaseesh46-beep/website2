/**
 * DPoP API client — wraps fetch a protected resource request.
 * Every request carries:
 *   - Authorization: DPoP <access_token>
 *   - DPoP: <freshly signed DPoP proof JWT for that request>
 */
import { getAccessToken } from './dpop';
import { dpopRequestHeaders } from './dpop';

export async function apiFetch(path: string, init: RequestInit = {}): Promise<Response> {
  const accessToken = await getAccessToken();
  if (!accessToken) {
    throw new Error('Not authenticated: no access token');
  }

  // htu: target URI without query and fragment parts.
  const url = new URL(path, window.location.origin);
  const targetUri = `${url.origin}${url.pathname}`;

  const method = (init.method ?? 'GET').toUpperCase();
  const { Authorization, DPoP } = await dpopRequestHeaders(accessToken, method, targetUri);

  const headers = new Headers(init.headers);
  headers.set('Authorization', Authorization);
  headers.set('DPoP', DPoP);

  return fetch(url, { ...init, headers });
}
