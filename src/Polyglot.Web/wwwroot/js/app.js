import * as store from './store.js';
import * as speech from './speech.js';
import { MODULES } from './consts.js';
import { h, clear, icon, initTooltips, errorToast, select } from './ui.js';

const loaders = {
  home: () => import('./pages/home.js'),
  languages: () => import('./pages/languages.js'),
  alphabets: () => import('./pages/alphabets.js'),
  vocabulary: () => import('./pages/vocabulary.js'),
  grammar: () => import('./pages/grammar.js'),
  pronouns: () => import('./pages/pronouns.js'),
  structures: () => import('./pages/structures.js'),
  exercises: () => import('./pages/exercises.js'),
  review: () => import('./pages/review.js'),
  progress: () => import('./pages/progress.js'),
  settings: () => import('./pages/settings.js')
};

const view = document.getElementById('view');
const nav = document.getElementById('nav');
const title = document.getElementById('page-title');
const langSelect = document.getElementById('active-language');
let renderToken = 0;

function currentRoute() {
  const m = location.hash.match(/^#\/([a-z]+)/);
  return m && loaders[m[1]] ? m[1] : 'home';
}

function buildNav() {
  clear(nav);
  for (const m of MODULES) {
    nav.append(h('a', { href: `#/${m.path}`, dataset: { path: m.path }, style: `--dot:${m.color}` },
      h('span', { class: 'dot' }), m.title));
  }
}

function buildLanguageSwitch() {
  const langs = store.state.languages;
  langSelect.replaceChildren(...(langs.length
    ? langs.map(l => h('option', { value: l.id }, `${l.name}${l.nativeName ? ` (${l.nativeName})` : ''}`))
    : [h('option', { value: '' }, 'Няма добавени езици')]));
  langSelect.disabled = !langs.length;
  if (store.state.activeId != null) langSelect.value = String(store.state.activeId);
}

async function renderRoute() {
  const route = currentRoute();
  const module = MODULES.find(m => m.path === route);
  const token = ++renderToken;
  title.textContent = module.title;
  document.title = `${module.title} – Polyglot`;
  nav.querySelectorAll('a').forEach(a => a.classList.toggle('active', a.dataset.path === route));
  document.body.classList.remove('nav-open');

  clear(view);
  view.dataset.module = route;
  view.style.setProperty('--module', module.color);
  view.append(h('p', { class: 'muted' }, 'Зареждане...'));
  try {
    const page = await loaders[route]();
    const fresh = h('div');
    await page.render(fresh, { language: store.activeLanguage() });
    if (token !== renderToken) return; // междувременно е избрана друга страница
    view.replaceChildren(fresh);
  } catch (err) {
    if (token !== renderToken) return;
    console.error(err);
    view.replaceChildren(h('div', { class: 'notice bad' },
      h('strong', null, 'Страницата не може да бъде заредена. '), err.message || String(err)));
  }
  view.focus({ preventScroll: true });
}

function setupChrome() {
  document.getElementById('menu-btn').append(icon('menu'));
  const stopBtn = document.getElementById('stop-audio');
  stopBtn.append(icon('stop'), 'Стоп');
  stopBtn.addEventListener('click', () => speech.stop());

  const themeBtn = document.getElementById('theme-btn');
  const paintTheme = () => themeBtn.replaceChildren(icon(store.state.settings?.theme === 'dark' ? 'sun' : 'moon'));
  paintTheme();
  themeBtn.addEventListener('click', async () => {
    try {
      await store.saveSettings({ theme: store.state.settings.theme === 'dark' ? 'light' : 'dark' });
      paintTheme();
    } catch (err) { errorToast(err); }
  });
  store.on('settings', paintTheme);

  const toggleNav = open => document.body.classList.toggle('nav-open', open);
  document.getElementById('menu-btn').addEventListener('click', () => toggleNav(!document.body.classList.contains('nav-open')));
  document.getElementById('scrim').addEventListener('click', () => toggleNav(false));

  langSelect.addEventListener('change', async () => {
    try {
      await store.setActive(parseInt(langSelect.value, 10));
      buildLanguageSwitch();
      renderRoute();
    } catch (err) { errorToast(err); }
  });
  store.on('languages', buildLanguageSwitch);
}

async function start() {
  initTooltips();
  buildNav();
  try {
    await store.init();
  } catch (err) {
    view.replaceChildren(h('div', { class: 'notice bad' },
      h('h3', null, 'Няма връзка с базата данни'),
      h('p', null, err.message),
      h('p', { class: 'small' }, 'Проверете дали SQL Server Express (DESKTOP-04CHU2C\\SQLEXPRESS) работи и че connection string-ът в appsettings.json е верен.')));
    return;
  }
  setupChrome();
  buildLanguageSwitch();
  window.addEventListener('hashchange', renderRoute);
  renderRoute();
}

start();
