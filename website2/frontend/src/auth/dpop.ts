/**
 * DPoP (RFC 9449) helpers for the React frontend.
 *
 * A DPoP proof is a JWT whose JOSE header is
 *   { "typ": "dpop+jwt", "alg": "ES256", "jwk": { kty, crv, x, y } }
 * and whose payload contains (for access-token bound proofs):
 *   { "jti", "htm", "htu", "iat", "ath" }
 * where ath is the base64url(SHA-256(access token)). The proof is sent in
 * the `DPoP` HTTP header; the access token is sent in
 * `Authorization: DPoP <access_token>`.
 *
 * The access token's cnf.jkt claim (JWK thumbprint of the client's DPoP
 * public key) must match the thumbprint of the proof's jwk.
 */
import { ACCESS_TOKEN_SESSION_KEY } from './authConfig';

const encoder = new TextEncoder();
const b64urlCache: Record<string, string> = {};

function bytesToBase64Url(bytes: Uint8Array): string {
  let binary = '';
  const chunk = 0x8000;
  for (let i = 0; i < bytes.length; i += chunk) {
    binary += String.fromCharCode(...bytes.subarray(i, i + chunk));
  }
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function base64UrlDecode(input: string): Uint8Array {
  const b64 = input.replace(/-/g, '+').replace(/_/g, '/');
  const padded = b64 + '='.repeat((4 - (b64.length % 4)) % 4);
  const binary = atob(padded);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
  return bytes;
}

async function sha256Base64Url(input: string): Promise<string> {
  const digest = await crypto.subtle.digest('SHA-256', encoder.encode(input));
  return bytesToBase64Url(new Uint8Array(digest));
}

/** RFC 7638 JWK thumbprint of an EC P-256 public key (crv, x, y). */
export async function dpopJwkThumbprint(jwk: JsonWebKey): Promise<string> {
  const members = (['crv', 'x', 'y'] as const).map((k) => jwk[k] as string);
  const digest = await crypto.subtle.digest('SHA-256', encoder.encode(JSON.stringify(members)));
  return bytesToBase64Url(new Uint8Array(digest));
}

let cachedKey: CryptoKeyPair | null = null;

async function getDpopKeyPair(): Promise<CryptoKeyPair> {
  if (cachedKey) return cachedKey;

  // The DPoP key is generated once per browser session (the private key is
  // kept in memory; only the public JWK is exported for the proof header).
  const pair = await crypto.subtle.generateKey(
    { name: 'ECDSA', namedCurve: 'P-256' },
    false,
    ['sign'],
  );
  cachedKey = pair;
  return pair;
}

/** Get the access token of the current session (set by AuthCallback). */
export async function getAccessToken(): Promise<string | null> {
  return sessionStorage.getItem(ACCESS_TOKEN_SESSION_KEY);
}

export interface DpopProofRequest {
  method: string;
  targetUri: string;
}

/**
 * Create a DPoP proof bound to the given access token (ath claim).
 * The proof is valid for the request's method and target URI.
 */
export async function createDpopProof(accessToken: string | null, req: DpopProofRequest): Promise<string> {
  const pair = await getDpopKeyPair();
  const publicJwk = await crypto.subtle.exportKey('jwk', pair.publicKey) as JsonWebKey;

  const now = Math.floor(Date.now() / 1000);
  const header = { typ: 'dpop+jwt', alg: 'ES256', jwk: publicJwk };
  const claims: Record<string, unknown> = {
    jti: crypto.randomUUID(),
    htm: req.method,
    htu: req.targetUri,
    iat: now,
  };
  if (accessToken) {
    claims.ath = await sha256Base64Url(accessToken);
  }

  const headerSegment = bytesToBase64Url(encoder.encode(JSON.stringify(header)));
  const claimsSegment = bytesToBase64Url(encoder.encode(JSON.stringify(claims)));
  const signingInput = `${headerSegment}.${claimsSegment}`;

  const signature = await crypto.subtle.sign('ECDSA', pair.privateKey, encoder.encode(signingInput));
  const signatureSegment = bytesToBase64Url(new Uint8Array(signature));

  return `${signingInput}.${signatureSegment}`;
}

/**
 * Build the DPoP request headers for a fetch to `targetUri`:
 *  - Authorization: DPoP <access_token>
 *  - DPoP: <proof JWT>
 */
export async function dpopRequestHeaders(
  accessToken: string,
  method: string,
  targetUri: string,
): Promise<{ Authorization: string; DPoP: string }> {
  const proof = await createDpopProof(accessToken, { method, targetUri });
  return {
    Authorization: `DPoP ${accessToken}`,
    DPoP: proof,
  };
}
