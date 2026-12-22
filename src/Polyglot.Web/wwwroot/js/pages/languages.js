import { api } from '../api.js';
import * as store from '../store.js';
import { h, icon, toast, errorToast, confirmDialog, empty } from '../ui.js';
import { openForm } from '../forms.js';
import { LEVEL_OPTIONS, TRANSLATION_LANGS, LANGUAGE_CODES } from '../consts.js';
import { pageHead } from './common.js';
import * as speech from '../speech.js';

const isEnglish = code => /^en/i.test(code || '');

export async function render(view) {
  const list = h('div', { class: 'grid grid-2' });
  const reload = async () => {
    await store.refreshLanguages();
    paint();
  };

  function fields(lang) {
    return [
      { name: 'name', label: 'Име на езика (на български)', required: true, width: 'half', maxlength: 100 },
      { name: 'nativeName', label: 'Име на самия език', width: 'half', maxlength: 100, help: 'Например English, Español.' },
      { name: 'code', label: 'Езиков код', required: true, width: 'half', maxlength: 20, list: 'lang-codes', help: 'Използва се за произношението: en-US, es-ES, de-DE...' },
      { name: 'level', label: 'Ниво', type: 'select', options: LEVEL_OPTIONS, width: 'half' },
      {
        name: 'translationLanguage', label: 'Език за превод', type: 'select', options: TRANSLATION_LANGS, width: 'half',
        help: 'При английски преводът винаги е на български.'
      }
    ];
  }

  const codesList = h('datalist', { id: 'lang-codes' }, LANGUAGE_CODES.map(c => h('option', { value: c })));

  const openLanguageForm = lang => {
    const editing = !!lang;
    openForm({
      title: editing ? 'Редакция на език' : 'Нов език',
      fields: fields(lang),
      values: lang || { level: 'A1', translationLanguage: 'Bulgarian' },
      onSubmit: async v => {
        const payload = { ...v, level: v.level || 'A1', translationLanguage: v.translationLanguage || 'Bulgarian', sortOrder: lang?.sortOrder ?? 0 };
        if (isEnglish(payload.code)) payload.translationLanguage = 'Bulgarian';
        if (editing) await api.put(`/api/languages/${lang.id}`, payload);
        else await api.post('/api/languages', payload);
        store.invalidateLookup();
        toast(editing ? 'Езикът е обновен.' : 'Езикът е добавен.', 'success');
        await reload();
      }
    });
  };

  const removeLanguage = async lang => {
    if (!await confirmDialog(`Да се изтрие ли езикът „${lang.name}“?`, { confirmText: 'Продължи', danger: true })) return;
    try {
      await api.del(`/api/languages/${lang.id}`);
    } catch (err) {
      if (err.status !== 409) return errorToast(err);
      const d = err.data?.details || {};
      const text = `${err.message}\n\nДуми: ${d.words ?? 0}\nБукви: ${d.letters ?? 0}\nГраматически теми: ${d.grammarTopics ?? 0}\n` +
        `Местоимения: ${d.pronouns ?? 0}\nСтруктури на изречения: ${d.sentenceStructures ?? 0}\nУпражнения: ${d.exercises ?? 0}`;
      if (!await confirmDialog(text, { confirmText: 'Изтрий завинаги', danger: true, title: 'Необратимо изтриване' })) return;
      try { await api.del(`/api/languages/${lang.id}`, { force: true }); } catch (e2) { return errorToast(e2); }
    }
    store.invalidateLookup(lang.id);
    toast('Езикът е изтрит.', 'success');
    await reload();
  };

  const changeInline = async (lang, patch) => {
    try {
      await api.put(`/api/languages/${lang.id}`, { ...lang, ...patch });
      store.invalidateLookup(lang.id);
      await reload();
    } catch (err) { errorToast(err); await reload(); }
  };

  function card(lang) {
    const active = lang.id === store.state.activeId;
    const levelSel = h('select', { 'aria-label': 'Ниво', onChange: e => changeInline(lang, { level: e.target.value }) },
      LEVEL_OPTIONS.map(o => h('option', { value: o.value, selected: o.value === lang.level }, o.label)));
    const trSel = h('select', {
      'aria-label': 'Език за превод', disabled: isEnglish(lang.code),
      onChange: e => changeInline(lang, { translationLanguage: e.target.value })
    }, TRANSLATION_LANGS.map(o => h('option', { value: o.value, selected: o.value === (isEnglish(lang.code) ? 'Bulgarian' : lang.translationLanguage) }, o.label)));

    return h('div', { class: `card lang-card${active ? ' active' : ''}` },
      h('div', { class: 'spread' },
        h('h3', null, lang.name, lang.nativeName ? h('span', { class: 'muted small' }, lang.nativeName) : null),
        active ? h('span', { class: 'badge accent' }, 'Активен') : null),
      h('div', { class: 'small muted' }, `Код: ${lang.code} · ${speech.describeSupport(lang.code)}`),
      h('div', { class: 'form-grid' },
        h('label', { class: 'field' }, h('span', null, 'Ниво'), levelSel),
        h('label', { class: 'field' }, h('span', null, 'Превод на'), trSel)),
      h('div', { class: 'row' },
        active ? null : h('button', { class: 'btn btn-primary', onClick: async () => { try { await store.setActive(lang.id); paint(); } catch (e) { errorToast(e); } } }, 'Избери като активен'),
        h('button', { class: 'btn', onClick: () => openLanguageForm(lang) }, icon('edit'), 'Редактирай'),
        h('button', { class: 'btn btn-danger', onClick: () => removeLanguage(lang) }, icon('trash'), 'Премахни')));
  }

  function paint() {
    list.replaceChildren(...(store.state.languages.length
      ? store.state.languages.map(card)
      : [h('div', { class: 'card' }, empty('Няма добавени езици', 'Добави първия език, който искаш да изучаваш.'))]));
  }

  view.append(
    pageHead('Моите езици', 'Всеки език има собствено съдържание: азбука, речник, граматика и статистика.',
      h('button', { class: 'btn btn-primary', onClick: () => openLanguageForm(null) }, icon('plus'), 'Добави език')),
    h('div', { class: 'notice', style: 'margin-bottom:16px' },
      'Примерните езици са добавени без учебно съдържание – речникът, азбуките и граматиката се въвеждат от теб.'),
    codesList, list);
  paint();
}
