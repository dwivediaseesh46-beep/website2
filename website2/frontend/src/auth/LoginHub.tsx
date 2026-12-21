/**
 * Central login hub. Displays a link per portal; clicking a link saves the
 * portal key in sessionStorage and redirects to that realm's custom-themed
 * Keycloak login page (via the oidc-client-ts sign-in redirect).
 */
import { useCallback } from 'react';
import { PORTALS, PortalKey } from './portalRegistry';
import { signinRedirect } from './oidcClient';
import { PORTAL_SESSION_KEY } from './authConfig';

export function LoginHub() {
  const handleSelect = useCallback(async (portal: PortalKey) => {
    sessionStorage.setItem(PORTAL_SESSION_KEY, portal);
    await signinRedirect(portal);
  }, []);

  return (
    <div className="min-h-screen flex items-center justify-center bg-surface p-6">
      <div className="w-full max-w-xl rounded-xl border border-outline-variant bg-surface-container p-8">
        <h1 className="text-2xl font-semibold mb-2">Sign in to a portal</h1>
        <p className="text-sm opacity-70 mb-6">
          Choose a portal. You will be redirected to that realm&apos;s Keycloak
          login page.
        </p>
        <ul className="space-y-3">
          {PORTALS.map((p) => (
            <li key={p.key}>
              <button
                type="button"
                className="w-full text-left rounded-lg border border-outline-variant px-4 py-3 hover:bg-surface-container-low transition"
                onClick={() => void handleSelect(p.key)}
              >
                <span className="font-medium">{p.displayName}</span>
                <span className="block text-sm opacity-70">{p.path}</span>
              </button>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
