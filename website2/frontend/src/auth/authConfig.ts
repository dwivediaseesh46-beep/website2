/** Shared auth configuration for the multi-realm Keycloak + oidc-client-ts flow. */

export const KEYCLOAK_BASE_URL = 'http://localhost:8080';

/** Shared callback route (the SPA is served at http://localhost:5173). */
export const REDIRECT_URI = 'http://localhost:5173/callback';

/** Scopes requested from every realm (openid, profile, email, roles, organization). */
export const AUTH_SCOPE = 'openid profile email roles organization';

/** sessionStorage key holding the selected portal key. */
export const PORTAL_SESSION_KEY = 'oauth_portal';

/** sessionStorage key holding the access token of the signed-in user. */
export const ACCESS_TOKEN_SESSION_KEY = 'access_token';

/** sessionStorage key holding the id token of the signed-in user. */
export const ID_TOKEN_SESSION_KEY = 'id_token';

/** sessionStorage key holding the token type of the signed-in user. */
export const TOKEN_TYPE_SESSION_KEY = 'token_type';
