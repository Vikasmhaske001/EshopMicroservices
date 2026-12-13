export const environment = {
  production: false,
  // Relative: `ng serve` proxies /api to the gateway (proxy.conf.json), so the browser sees one
  // origin - no CORS preflight before each API call.
  apiBaseUrl: '/api',
};
