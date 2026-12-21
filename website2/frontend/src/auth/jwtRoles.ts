/**
 * Minimal JWT payload decoding for role inspection.
 *
 * Keycloak access/id tokens may carry roles in:
 *   - `client_roles` (array)
 *   - `realm_access.roles` (array)
 *   - `roles` (array)
 */

function base64UrlDecodeToString(input: string): string {
  let b64 = input.replace(/-/g, '+').replace(/_/g, '/');
  while (b64.length % 4 !== 0) b64 += '=';
  return atob(b64);
}

export function decodeJwtPayload(token: string): Record<string, unknown> | null {
  if (!token || typeof token !== 'string') return null;
  const parts = token.split('.');
  if (parts.length < 2) return null;
  try {
    const json = JSON.parse(base64UrlDecodeToString(parts[1]));
    return json && typeof json === 'object' ? (json as Record<string, unknown>) : null;
  } catch {
    return null;
  }
}

export function getJwtRoles(token?: string | null): string[] {
  if (!token || typeof token !== 'string') return [];
  const payload = decodeJwtPayload(token);
  if (!payload) return [];
  const roles: string[] = [];
  const addValue = (value: unknown): void => {
    if (typeof value === 'string') {
      roles.push(value);
    } else if (Array.isArray(value)) {
      for (const item of value) {
        if (typeof item === 'string') roles.push(item);
      }
    }
  };
  addValue(payload.client_roles);
  if (payload.realm_access && typeof payload.realm_access === 'object') {
    addValue((payload.realm_access as Record<string, unknown>).roles);
  }
  addValue(payload.roles);
  return roles;
}
