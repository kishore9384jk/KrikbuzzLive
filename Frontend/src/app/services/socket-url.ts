export function socketUrl(path: string, params: Record<string, string | number> = {}) {
  const url = new URL(path, location.origin);
  url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
  Object.entries(params).forEach(([k,v]) => url.searchParams.set(k, String(v)));
  return url.toString();
}
