import * as store from '../store.js';
import { h, empty } from '../ui.js';

/**
 * Връща активния език (и зарежда речника за Tooltip). Ако няма език, показва съобщение и връща null.
 */
export async function needLanguage(view) {
  const lang = store.activeLanguage();
  if (!lang) {
    view.append(h('div', { class: 'card' }, empty(
      'Няма добавен език',
      'Добави поне един език, за да започнеш да изграждаш учебната си библиотека.',
      h('a', { class: 'btn btn-primary', href: '#/languages' }, 'Към „Моите езици“'))));
    return null;
  }
  await store.ensureLookup(lang.id).catch(() => {});
  return lang;
}

export function pageHead(titleText, subtitle, ...actions) {
  return h('div', { class: 'page-head' },
    h('div', null, h('h2', null, titleText), subtitle ? h('p', null, subtitle) : null),
    h('div', { class: 'toolbar' }, actions));
}

export function langBadge(lang) {
  return h('span', { class: 'badge accent' }, `${lang.name} · ${lang.code} · ${lang.level}`);
}
