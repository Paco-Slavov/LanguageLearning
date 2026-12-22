import * as store from '../store.js';
import { api } from '../api.js';
import { h, toast, errorToast, select, empty } from '../ui.js';
import { supported, voicesFor, describeSupport, speak, stop } from '../speech.js';
import { pageHead } from './common.js';

export async function render(view) {
  const s = store.state.settings;
  let voicePrefs = {};
  try { voicePrefs = JSON.parse(s.voicePreferencesJson || '{}') || {}; } catch { voicePrefs = {}; }

  const theme = select([{ value: 'light', label: 'Светла' }, { value: 'dark', label: 'Тъмна' }], s.theme, { 'aria-label': 'Тема' });
  const limit = h('input', { type: 'number', min: 1, max: 500, value: s.dailyReviewLimit, 'aria-label': 'Дневен лимит' });
  const rate = h('input', { type: 'range', min: 0.3, max: 2, step: 0.1, value: s.speechRate, 'aria-label': 'Скорост на речта' });
  const rateOut = h('output', null, `${Number(s.speechRate).toFixed(1)}x`);
  rate.addEventListener('input', () => { rateOut.textContent = `${Number(rate.value).toFixed(1)}x`; });
  const tips = h('input', { type: 'checkbox', checked: !!s.showTooltips, id: 'tips' });

  const err = h('div', { class: 'form-error', hidden: true, role: 'alert' });

  async function save(e) {
    e.preventDefault();
    err.hidden = true;
    const dl = parseInt(limit.value, 10);
    if (!(dl >= 1 && dl <= 500)) { err.hidden = false; err.textContent = 'Дневният лимит трябва да е число между 1 и 500.'; return; }
    try {
      await store.saveSettings({
        theme: theme.value, dailyReviewLimit: dl, speechRate: Number(rate.value), showTooltips: tips.checked,
        voicePreferencesJson: JSON.stringify(voicePrefs)
      });
      toast('Настройките са запазени.', 'success');
    } catch (ex) { errorToast(ex); }
  }

  const voiceRows = h('div', { class: 'stack' });
  const paintVoices = () => {
    const languages = store.state.languages;
    if (!languages.length) return voiceRows.replaceChildren(empty('Няма добавени езици', 'Добави език, за да избереш глас.'));
    if (!supported) return voiceRows.replaceChildren(h('p', { class: 'notice' }, 'Този браузър не поддържа синтез на реч (Speech Synthesis). Произнасянето няма да е налично.'));
    voiceRows.replaceChildren(...languages.map(l => {
      const voices = voicesFor(l.code);
      const sel = select([{ value: '', label: voices.length ? 'Автоматично (най-подходящ)' : 'Няма наличен глас' },
        ...voices.map(v => ({ value: v.voiceURI, label: `${v.name} (${v.lang})` }))], voicePrefs[l.code] || '', {
        'aria-label': `Глас за ${l.name}`, disabled: !voices.length,
        onChange: e => { if (e.target.value) voicePrefs[l.code] = e.target.value; else delete voicePrefs[l.code]; }
      });
      return h('div', { class: 'row voice-row' },
        h('strong', { style: 'min-width:140px' }, `${l.name} (${l.code})`), sel,
        h('button', {
          type: 'button', class: 'btn btn-sm', disabled: !voices.length, onClick: () => {
            // тест с избрания, още незапазен глас
            const saved = store.state.settings.voicePreferencesJson;
            store.state.settings.voicePreferencesJson = JSON.stringify(voicePrefs);
            const oldRate = store.state.settings.speechRate;
            store.state.settings.speechRate = Number(rate.value);
            speak(l.name, l.code);
            store.state.settings.voicePreferencesJson = saved;
            store.state.settings.speechRate = oldRate;
          }
        }, 'Тествай'),
        h('span', { class: 'small muted' }, describeSupport(l.code)));
    }));
  };
  paintVoices();
  if (supported && window.speechSynthesis.addEventListener) {
    const refresh = () => { if (voiceRows.isConnected) paintVoices(); };
    window.speechSynthesis.addEventListener('voiceschanged', refresh);
  }

  view.append(pageHead('Настройки', 'Лични настройки на приложението.'),
    h('form', { class: 'card stack', onSubmit: save, novalidate: true },
      h('label', { class: 'field' }, h('span', null, 'Тема'), theme),
      h('label', { class: 'field' }, h('span', null, 'Дневен лимит за повторение'), limit,
        h('small', null, 'Максимален брой елементи (думи, граматика, местоимения, структури) на ден.')),
      h('label', { class: 'field' }, h('span', null, 'Скорост на речта'), h('div', { class: 'row' }, rate, rateOut)),
      h('label', { class: 'check', for: 'tips' }, tips, ' Показвай превод при посочване на думи (Tooltip)'),
      h('h3', null, 'Гласове за произношение'),
      h('p', { class: 'muted small' }, 'Използват се гласовете, инсталирани в браузъра и операционната система. Ако за даден език няма глас, приложението ще покаже съобщение и няма да симулира звук.'),
      voiceRows,
      h('div', { class: 'row' },
        h('button', { class: 'btn btn-primary', type: 'submit' }, 'Запази настройките'),
        h('button', { class: 'btn', type: 'button', onClick: stop }, 'Спри звука')),
      err));
}
