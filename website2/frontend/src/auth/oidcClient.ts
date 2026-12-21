/**
 * oidc-client-ts based multi-realm OIDC client.
 *
 * Configuration (per the spec):
 *  - response_type: "code" (Authorization Code Flow)
 *  - pkce: true (S256 code challenge)
 *  - dpop: { bind_token: true, store: window.indexedDB } (DPoP with
 *    the proof JWT stored in IndexedDB instead of localStorage)
 */
import { UserManager, UserManagerSettings, User, IndexedDbDPoPStore } from 'oidc-client-ts';
import { AUTH_SCOPE, KEYCLOAK_BASE_URL, REDIRECT_URI } from './authConfig';
import { PortalKey, isPortalKey } from './portalRegistry';

export const OIDC_CLIENT_SETTINGS: UserManagerSettings = {
  authority: KEYCLOAK_BASE_URL,
  client_id: 'hrms',
  response_type: 'code',
  // PKCE is enabled by default in oidc-client-ts (disablePKCE: false);
  // no explicit `pkce: true` option exists in v3.
  dpop: { bind_authorization_code: true, store: new IndexedDbDPoPStore() },
  redirect_uri: REDIRECT_URI,
  scope: AUTH_SCOPE,
  post_logout_redirect_uri: REDIRECT_URI,
};

const managers = new Map<string, Promise<UserManager>>();

function createManagerConfig(portal: PortalKey): UserManagerSettings {
  return {
    ...OIDC_CLIENT_SETTINGS,
    client_id: portal,
    // Point the authority at the portal's realm so the sign-in redirect
    // goes to that realm's (custom-themed) Keycloak login page.
    authority: `${KEYCLOAK_BASE_URL}/realms/${portal}`,
  };
}

async function ensureManager(portal: PortalKey): Promise<UserManager> {
  const existing = managers.get(portal);
  if (existing) return existing;

  const config = createManagerConfig(portal);
  // Note: the UserManager constructor's 2nd+ args are navigator
  // overrides, not discovery metadata; discovery is handled internally
  // via the `authority` setting.
  const manager = new UserManager(config);
  managers.set(portal, Promise.resolve(manager));
  return manager;
}

/** Get (or create) the UserManager for a portal's realm. */
export async function getUserManager(portal: PortalKey): Promise<UserManager> {
  if (!isPortalKey(portal)) {
    throw new Error(`Unknown portal: ${portal}`);
  }
  return ensureManager(portal);
}

/**
 * Start the sign-in redirect for the given portal. The portal key is saved
 * to sessionStorage by the login hub before calling this.
 */
export async function signinRedirect(portal: PortalKey): Promise<void> {
  const manager = await getUserManager(portal);
  await manager.signinRedirect({ redirect_uri: REDIRECT_URI });
}

/**
 * Process the OAuth callback (code exchange) for the portal saved in
 * sessionStorage and return the resulting user.
 */
export async function signinCallback(portal: PortalKey): Promise<User | undefined> {
  const manager = await getUserManager(portal);
  return manager.signinCallback();
}


