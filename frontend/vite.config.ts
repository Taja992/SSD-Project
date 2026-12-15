import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv, type Plugin } from 'vite'

/**
 * Pen-test finding 5 (T-ER-02, T-SPA-01): a Content-Security-Policy, so that
 * if an XSS bug ever slips in, the injected script cannot run or phone home.
 *
 * It is a <meta> tag written at BUILD time, not an nginx header, because the
 * two origins the app talks to (the API and Keycloak) are fixed at build time
 * too - from the same VITE_* values. One source, so they cannot drift apart.
 *
 * Build only: the Vite dev server injects inline scripts for hot reload,
 * which this policy would (correctly) block.
 */
function contentSecurityPolicy(env: Record<string, string>): Plugin {
  const api = new URL(env.VITE_API_URL).origin
  const keycloak = new URL(env.VITE_KEYCLOAK_AUTHORITY).origin
  const policy = [
    "default-src 'self'",
    "script-src 'self'",                    // no inline script, no eval
    "style-src 'self'",
    "img-src 'self' data:",
    `connect-src 'self' ${api} ${keycloak}`, // fetch: the API and token calls
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
  ].join('; ')

  return {
    name: 'vms-csp',
    apply: 'build',
    transformIndexHtml: () => [
      {
        tag: 'meta',
        attrs: { 'http-equiv': 'Content-Security-Policy', content: policy },
        injectTo: 'head-prepend',
      },
    ],
  }
}

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd())
  return {
    plugins: [react(), contentSecurityPolicy(env)],
  }
})
