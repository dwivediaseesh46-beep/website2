/**
 * Portal registry — the five Keycloak realms (one per portal type).
 * Each realm has a public client with the exact same name as the realm.
 */
export const PORTALS = [
  { key: 'hrms', realm: 'hrms', displayName: 'Company (HRMS)', path: '/hrms' },
  { key: 'customer', realm: 'customer', displayName: 'Customer', path: '/customer' },
  { key: 'supplier', realm: 'supplier', displayName: 'Supplier', path: '/supplier' },
  { key: 'visitor', realm: 'visitor', displayName: 'Visitor', path: '/visitor' },
  { key: 'recruitment', realm: 'recruitment', displayName: 'Recruitment', path: '/recruitment' },
] as const;

export type PortalKey = (typeof PORTALS)[number]['key'];

export const PORTAL_KEYS: PortalKey[] = PORTALS.map((p) => p.key);

export function getPortal(key: string | null | undefined): PortalKey | undefined {
  if (!key) return undefined;
  return PORTALS.find((p) => p.key === key)?.key;
}

export function isPortalKey(key: string | null | undefined): key is PortalKey {
  return PORTAL_KEYS.includes(key as PortalKey);
}
