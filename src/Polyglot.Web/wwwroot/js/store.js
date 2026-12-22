import { api } from './api.js';

export const state = {
  languages: [],
  settings: null,
  activeId: null,
  lookups: new Map() // languageId -> Map(word -> {bg, en})
};

const listeners = new Map();
export function on(event, fn) {
  if (!listeners.has(event)) listeners.set(event, new Set());
  listeners.get(event).add(fn);
  return () => listeners.get(event).delete(fn);
}
function emit(event, data) {
  (listeners.get(event) || []).forEach(fn => fn(data));
}

export async function init() {
  state.settings = await api.get('/api/settings');
  await refreshLanguages();
  if (state.settings.activeLanguageId == null && state.languages.length) {
    await api.post(`/api/languages/${state.languages[0].id}/activate`);
    await refreshLanguages();
  }
  applyTheme();
}

export async function refreshLanguages() {
  state.languages = await api.get('/api/languages');
  const active = state.languages.find(l => l.isActive) || state.languages[0] || null;
  state.activeId = active ? active.id : null;
  emit('languages');
}

export function activeLanguage() {
  return state.languages.find(l => l.id === state.activeId) || null;
}

export function language(id) {
  return state.languages.find(l => l.id === id) || null;
}

export async function setActive(id) {
  await api.post(`/api/languages/${id}/activate`);
  await refreshLanguages();
  emit('active', id);
}

/** При английски преводът е винаги на български; при останалите – според избора за езика. */
export function translationFor(lang) {
  if (!lang) return 'Bulgarian';
  return /^en/i.test(lang.code) ? 'Bulgarian' : lang.translationLanguage;
}

export async function saveSettings(patch) {
  state.settings = await api.put('/api/settings', { ...state.settings, ...patch });
  applyTheme();
  emit('settings', state.settings);
  return state.settings;
}

export function applyTheme() {
  document.documentElement.dataset.theme = state.settings?.theme === 'dark' ? 'dark' : 'light';
}

// ----- речник за Tooltip -----

export async function ensureLookup(languageId) {
  if (languageId == null || state.lookups.has(languageId)) return state.lookups.get(languageId);
  const rows = await api.get('/api/vocabulary/lookup', { languageId });
  const map = new Map();
  for (const r of rows) {
    const key = r.word.trim().toLowerCase();
    const cur = map.get(key) || { bg: [], en: [] };
    if (r.translationBg) cur.bg.push(r.translationBg);
    if (r.translationEn) cur.en.push(r.translationEn);
    map.set(key, cur);
  }
  state.lookups.set(languageId, map);
  return map;
}

export function invalidateLookup(languageId) {
  if (languageId == null) state.lookups.clear();
  else state.lookups.delete(languageId);
}

/** Връща текста за Tooltip или null, ако в базата няма съответен запис. */
export function translationText(word, languageId = state.activeId) {
  const map = state.lookups.get(languageId);
  if (!map) return null;
  const entry = map.get(word.toLowerCase());
  if (!entry) return null;
  const lang = language(languageId);
  const wantEnglish = translationFor(lang) === 'English';
  const primary = wantEnglish ? entry.en : entry.bg;
  const fallback = wantEnglish ? entry.bg : entry.en;
  if (primary.length) return [...new Set(primary)].join('; ');
  if (fallback.length) return (wantEnglish ? 'BG: ' : 'EN: ') + [...new Set(fallback)].join('; ');
  return null;
}
