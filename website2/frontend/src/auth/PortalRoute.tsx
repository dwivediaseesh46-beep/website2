/**
 * Protected portal route (/:portal/dashboard). The portal key must match the
 * one saved in sessionStorage by the login hub, and an access token must be
 * present; otherwise the user is sent back to /login.
 */
import { useEffect, useState } from 'react';
import { Navigate, useParams } from 'react-router-dom';
import { isPortalKey } from './portalRegistry';
import { PORTAL_SESSION_KEY, ACCESS_TOKEN_SESSION_KEY } from './authConfig';

export function PortalRoute() {
  const { portal } = useParams<{ portal: string }>();
  const [status, setStatus] = useState<'checking' | 'ok' | 'denied'>('checking');

  useEffect(() => {
    let cancelled = false;
    (async () => {
      const stored = sessionStorage.getItem(PORTAL_SESSION_KEY);
      if (!stored || stored !== portal || !isPortalKey(portal)) {
        if (!cancelled) setStatus('denied');
        return;
      }
      if (!sessionStorage.getItem(ACCESS_TOKEN_SESSION_KEY)) {
        if (!cancelled) setStatus('denied');
        return;
      }
      if (!cancelled) setStatus('ok');
    })();
    return () => {
      cancelled = true;
    };
  }, [portal]);

  if (status === 'checking') {
    return <div className="min-h-screen flex items-center justify-center">Loading…</div>;
  }
  if (status === 'denied' || !isPortalKey(portal)) {
    return <Navigate to="/login" replace />;
  }
  return (
    <div className="min-h-screen p-6">
      <h1 className="text-2xl font-semibold mb-2">{portal} portal</h1>
      <p className="opacity-70">
        You are signed in to the {portal} portal. API calls go through the DPoP
        client (see src/auth/dpopApi.ts).
      </p>
    </div>
  );
}
