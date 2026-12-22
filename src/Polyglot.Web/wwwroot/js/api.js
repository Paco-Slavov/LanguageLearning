export class ApiError extends Error {
  constructor(message, status, data) {
    super(message);
    this.status = status;
    this.data = data;
  }
}

function extractMessage(data, res) {
  if (data && typeof data === 'object') {
    if (data.errors && typeof data.errors === 'object') {
      const msgs = Object.values(data.errors).flat().filter(Boolean);
      if (msgs.length) return msgs.join(' ');
    }
    if (data.title) return data.title;
    if (data.detail) return data.detail;
  }
  if (typeof data === 'string' && data.trim() && data.length < 300) return data;
  return `Грешка ${res.status}${res.statusText ? ' – ' + res.statusText : ''}`;
}

async function request(method, url, body) {
  const init = { method, headers: {} };
  if (body instanceof FormData) init.body = body;
  else if (body !== undefined) {
    init.headers['Content-Type'] = 'application/json';
    init.body = JSON.stringify(body);
  }
  let res;
  try {
    res = await fetch(url, init);
  } catch {
    throw new ApiError('Няма връзка със сървъра. Проверете дали приложението работи.', 0, null);
  }
  if (res.status === 204) return null;
  const type = res.headers.get('content-type') || '';
  const data = type.includes('json') ? await res.json().catch(() => null) : await res.text();
  if (!res.ok) throw new ApiError(extractMessage(data, res), res.status, data);
  return data;
}

export function qs(params = {}) {
  const sp = new URLSearchParams();
  for (const [k, v] of Object.entries(params)) {
    if (v === undefined || v === null || v === '') continue;
    sp.append(k, String(v));
  }
  const s = sp.toString();
  return s ? `?${s}` : '';
}

export const api = {
  get: (url, params) => request('GET', url + qs(params)),
  post: (url, body, params) => request('POST', url + qs(params), body ?? {}),
  put: (url, body) => request('PUT', url, body ?? {}),
  patch: (url, body) => request('PATCH', url, body ?? {}),
  del: (url, params) => request('DELETE', url + qs(params)),
  upload(url, file, params) {
    const fd = new FormData();
    fd.append('file', file);
    return request('POST', url + qs(params), fd);
  }
};
