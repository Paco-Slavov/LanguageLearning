import * as store from './store.js';
import { MASTERY_LABEL, MASTERY_CLASS } from './consts.js';

// ---------- DOM помощници ----------

function append(el, children) {
  for (const c of children.flat(Infinity)) {
    if (c === null || c === undefined || c === false) continue;
    el.append(c instanceof Node ? c : document.createTextNode(String(c)));
  }
}

export function h(tag, props, ...children) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(props || {})) {
    if (v === undefined || v === null || v === false) continue;
    if (k === 'class') el.className = v;
    else if (k === 'dataset') Object.assign(el.dataset, v);
    else if (k.startsWith('on') && typeof v === 'function') el.addEventListener(k.slice(2).toLowerCase(), v);
    else if (k === 'value' || k === 'checked' || k === 'disabled' || k === 'selected' || k === 'hidden') el[k] = v;
    else el.setAttribute(k, v === true ? '' : v);
  }
  append(el, children);
  return el;
}

export function clear(el) {
  el.replaceChildren();
  return el;
}

export const debounce = (fn, ms = 300) => {
  let t;
  return (...a) => {
    clearTimeout(t);
    t = setTimeout(() => fn(...a), ms);
  };
};

// ---------- Икони (SVG, без външни ресурси) ----------

const ICONS = {
  speaker: '<polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M15.54 8.46a5 5 0 0 1 0 7.07"/><path d="M19.07 4.93a10 10 0 0 1 0 14.14"/>',
  stop: '<rect x="6" y="6" width="12" height="12" rx="1"/>',
  star: '<polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>',
  check: '<polyline points="20 6 9 17 4 12"/>',
  flag: '<path d="M4 15s1-1 4-1 5 2 8 2 4-1 4-1V3s-1 1-4 1-5-2-8-2-4 1-4 1z"/><line x1="4" y1="22" x2="4" y2="15"/>',
  edit: '<path d="M12 20h9"/><path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z"/>',
  trash: '<polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6"/><path d="M14 11v6"/><path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2"/>',
  plus: '<line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/>',
  up: '<polyline points="18 15 12 9 6 15"/>',
  down: '<polyline points="6 9 12 15 18 9"/>',
  upload: '<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="17 8 12 3 7 8"/><line x1="12" y1="3" x2="12" y2="15"/>',
  download: '<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/>',
  x: '<line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>',
  menu: '<line x1="3" y1="6" x2="21" y2="6"/><line x1="3" y1="12" x2="21" y2="12"/><line x1="3" y1="18" x2="21" y2="18"/>',
  moon: '<path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/>',
  sun: '<circle cx="12" cy="12" r="4"/><line x1="12" y1="2" x2="12" y2="4"/><line x1="12" y1="20" x2="12" y2="22"/><line x1="2" y1="12" x2="4" y2="12"/><line x1="20" y1="12" x2="22" y2="12"/><line x1="4.9" y1="4.9" x2="6.3" y2="6.3"/><line x1="17.7" y1="17.7" x2="19.1" y2="19.1"/><line x1="4.9" y1="19.1" x2="6.3" y2="17.7"/><line x1="17.7" y1="6.3" x2="19.1" y2="4.9"/>',
  list: '<line x1="8" y1="6" x2="21" y2="6"/><line x1="8" y1="12" x2="21" y2="12"/><line x1="8" y1="18" x2="21" y2="18"/><circle cx="4" cy="6" r="1"/><circle cx="4" cy="12" r="1"/><circle cx="4" cy="18" r="1"/>'
};

export function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('aria-hidden', 'true');
  svg.classList.add('fillable');
  svg.innerHTML = ICONS[name] || '';
  return svg;
}

export function iconBtn(name, title, onClick, extra = '') {
  return h('button', { type: 'button', class: `icon-btn ${extra}`.trim(), title, 'aria-label': title, onClick }, icon(name));
}

// ---------- Съобщения ----------

export function toast(message, type = 'info', ms = 4500) {
  const root = document.getElementById('toasts');
  const el = h('div', { class: `toast ${type}`, role: 'status' }, message);
  root.append(el);
  setTimeout(() => el.remove(), ms);
}

export function errorToast(err) {
  toast(err?.message || 'Възникна грешка.', 'error', 7000);
}

// ---------- Модални прозорци ----------

export function openModal({ title, content, wide = false, onClose }) {
  const root = document.getElementById('modal-root');
  const backdrop = h('div', { class: 'backdrop' });
  const close = () => {
    document.removeEventListener('keydown', onKey);
    backdrop.remove();
    onClose?.();
  };
  const onKey = e => {
    if (e.key === 'Escape' && root.lastElementChild === backdrop) close();
  };
  const modal = h('div', { class: `modal${wide ? ' wide' : ''}`, role: 'dialog', 'aria-modal': 'true', 'aria-label': title },
    h('div', { class: 'modal-head' }, h('h2', null, title), iconBtn('x', 'Затвори', close)),
    h('div', { class: 'modal-body' }, content));
  backdrop.append(modal);
  root.append(backdrop);
  document.addEventListener('keydown', onKey);
  const first = modal.querySelector('input:not([type=hidden]), select, textarea');
  if (first) first.focus();
  return { close, modal };
}

export function confirmDialog(message, { confirmText = 'Потвърди', danger = false, title = 'Потвърждение' } = {}) {
  return new Promise(resolve => {
    let done = false;
    const finish = v => {
      if (done) return;
      done = true;
      m.close();
      resolve(v);
    };
    const body = h('div', null,
      h('p', { class: 'pre' }, message),
      h('div', { class: 'modal-foot', style: 'padding:12px 0 0;border:0' },
        h('button', { type: 'button', class: 'btn', onClick: () => finish(false) }, 'Отказ'),
        h('button', { type: 'button', class: `btn ${danger ? 'btn-danger solid' : 'btn-primary'}`, onClick: () => finish(true) }, confirmText)));
    const m = openModal({ title, content: body, onClose: () => { if (!done) { done = true; resolve(false); } } });
  });
}

// ---------- Малки градивни елементи ----------

export function empty(title, text, action) {
  return h('div', { class: 'empty' }, h('h3', null, title), text ? h('p', null, text) : null, action || null);
}

export function statCard(label, value, hint) {
  return h('div', { class: 'stat' },
    h('div', { class: 'value' }, value),
    h('div', { class: 'label' }, label),
    hint ? h('div', { class: 'small muted' }, hint) : null);
}

export function masteryBadge(mastery) {
  const m = mastery || 'New';
  return h('span', { class: `badge ${MASTERY_CLASS[m] || ''}` }, MASTERY_LABEL[m] || m);
}

export function formatDate(iso, withTime = false) {
  if (!iso) return '–';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '–';
  return withTime ? d.toLocaleString('bg-BG') : d.toLocaleDateString('bg-BG');
}

export function formatInterval(days) {
  if (days < 1 / 24) return `${Math.max(1, Math.round(days * 24 * 60))} мин.`;
  if (days < 1) return `${Math.round(days * 24)} ч.`;
  const d = Math.round(days);
  return d === 1 ? '1 ден' : `${d} дни`;
}

export function option(value, label, selected) {
  return h('option', { value, selected: !!selected }, label);
}

export function select(options, value, props = {}) {
  const el = h('select', props, options.map(o => option(o.value, o.label, String(o.value) === String(value ?? ''))));
  el.value = value ?? '';
  return el;
}

export function download(url) {
  const a = h('a', { href: url, download: '' });
  document.body.append(a);
  a.click();
  a.remove();
}

// ---------- Интерактивен превод (Tooltip) ----------

const TOKEN = /[\p{L}\p{M}][\p{L}\p{M}'’-]*/gu;

/**
 * Връща DocumentFragment, в който думите, намиращи се в речника на езика, са обвити в .tr-word.
 * Няма автоматичен превод – показва се само преводът, въведен от потребителя в базата.
 */
export function annotate(text, languageId = store.state.activeId) {
  const frag = document.createDocumentFragment();
  if (text == null) return frag;
  text = String(text);
  if (!store.state.settings?.showTooltips || !store.state.lookups.has(languageId)) {
    frag.append(text);
    return frag;
  }
  let last = 0;
  for (const m of text.matchAll(TOKEN)) {
    const tr = store.translationText(m[0].toLowerCase(), languageId);
    if (!tr) continue;
    if (m.index > last) frag.append(text.slice(last, m.index));
    frag.append(h('span', { class: 'tr-word', tabindex: '0', dataset: { tr } }, m[0]));
    last = m.index + m[0].length;
  }
  if (last < text.length) frag.append(text.slice(last));
  return frag;
}

export function initTooltips() {
  const tip = document.getElementById('tooltip');
  let current = null;
  const hide = () => {
    tip.hidden = true;
    current = null;
  };
  const show = el => {
    tip.textContent = el.dataset.tr;
    tip.hidden = false;
    const r = el.getBoundingClientRect();
    const t = tip.getBoundingClientRect();
    const left = Math.min(Math.max(8, r.left + r.width / 2 - t.width / 2), window.innerWidth - t.width - 8);
    const top = r.top - t.height - 8 < 8 ? r.bottom + 8 : r.top - t.height - 8;
    tip.style.left = `${left}px`;
    tip.style.top = `${top}px`;
    current = el;
  };
  const touchOnly = () => window.matchMedia('(hover: none)').matches;

  document.addEventListener('mouseover', e => {
    const el = e.target.closest?.('.tr-word');
    if (el && !touchOnly()) show(el);
  });
  document.addEventListener('mouseout', e => {
    if (e.target.closest?.('.tr-word') && !touchOnly()) hide();
  });
  document.addEventListener('focusin', e => {
    const el = e.target.closest?.('.tr-word');
    if (el) show(el);
  });
  document.addEventListener('focusout', e => {
    if (e.target.closest?.('.tr-word')) hide();
  });
  // тъчскрийн: докосване показва/скрива превода
  document.addEventListener('click', e => {
    const el = e.target.closest?.('.tr-word');
    if (el && touchOnly()) current === el ? hide() : show(el);
    else if (!el) hide();
  });
  window.addEventListener('scroll', hide, true);
}
