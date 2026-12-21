/**
 * Shared /callback route. oidc-client-ts processes the code exchange
 * (PKCE + DPoP) and, once the user is signed in, routes to the portal
 * dashboard (or the employee zone for tenantadmin users).
 */
import { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { signinCallback } from './oidcClient';
import { PORTAL_SESSION_KEY, ACCESS_TOKEN_SESSION_KEY, ID_TOKEN_SESSION_KEY, TOKEN_TYPE_SESSION_KEY } from './authConfig';
import { isPortalKey } from './portalRegistry';
import { getJwtRoles } from './jwtRoles';

export function AuthCallback() {
  const navigate = useNavigate();

  useEffect(() => {
    let cancelled = false;
    (async () => {
      const portal = sessionStorage.getItem(PORTAL_SESSION_KEY) ?? 'hrms';
      if (!isPortalKey(portal)) {
        navigate('/login', { replace: true });
        return;
      }
      try {
        const user = await signinCallback(portal);
        if (!user || !user.access_token) {
          sessionStorage.removeItem(PORTAL_SESSION_KEY);
          navigate('/login', { replace: true });
          return;
        }
        // Persist tokens so the DPoP API client can attach them to requests.
        sessionStorage.setItem(ACCESS_TOKEN_SESSION_KEY, user.access_token);
        if (user.id_token) sessionStorage.setItem(ID_TOKEN_SESSION_KEY, user.id_token);
        if (user.token_type) sessionStorage.setItem(TOKEN_TYPE_SESSION_KEY, user.token_type);
        // Keep PORTAL_SESSION_KEY: PortalRoute matches the stored portal
        // key against the route param, so removing it here would bounce
        // the post-login route back to /login.
        // The employee zone page is shown for tenantadmin users (the
        // role present in the JWT).
        const roles = getJwtRoles(user.id_token ?? user.access_token);
        if (roles.includes('tenantadmin')) {
          if (!cancelled) navigate('/employee-zone', { replace: true });
        } else {
          if (!cancelled) navigate(`/${portal}/dashboard`, { replace: true });
        }
      } catch {
        if (!cancelled) navigate('/login', { replace: true });
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [navigate]);

  return null;
}
