import { api } from '../api.js';
import { h, icon, iconBtn, toast, errorToast, confirmDialog, empty, annotate, masteryBadge, download } from '../ui.js';
import { openForm, openImportDialog } from '../forms.js';
import { speakButton } from '../speech.js';
import { PRONOUN_CATEGORIES } from '../consts.js';
import { needLanguage, pageHead } from './common.js';

const CAT_LABEL = Object.fromEntries(PRONOUN_CATEGORIES.map(c => [c.value, c.label + ' местоимения']));

/** Преизползва се и от страница „Повторение“. */
export function pronounDetail(p, languageId) {
  return h('div', { class: 'stack' },
    h('div', { class: 'row' }, h('span', { class: 'letters-big' }, p.form), speakButton(p.form, undefined, 'Произнеси'),
      h('span', { class: 'badge accent' }, CAT_LABEL[p.category] || p.category)),
    h('div', null, p.translationBg, p.translationEn ? h('span', { class: 'muted' }, ` · ${p.translationEn}`) : null),
    h('div', { class: 'row' }, [p.grammaticalCategory, p.gender, p.number, p.person, p.case].filter(Boolean).map(x => h('span', { class: 'badge' }, x))),
    p.exampleSentence ? h('div', { class: 'example' }, speakButton(p.exampleSentence, undefined, 'Произнеси изречението'),
      h('div', null, h('div', null, annotate(p.exampleSentence, languageId)), p.exampleTranslation ? h('div', { class: 'tx' }, p.exampleTranslation) : null)) : null,
    p.forms.length ? h('table', null, h('tbody', null, p.forms.map(f => h('tr', null, h('td', { class: 'muted' }, f.label), h('td', null, f.form, ' ', speakButton(f.form, undefined, 'Произнеси формата')))))) : null,
    p.notes ? h('div', { class: 'small muted pre' }, p.notes) : null);
}

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  let tab = 'list';
  let category = '';
  let items = [];
  let tables = [];
  const body = h('div');
  const tabs = h('div', { class: 'tabs' });

  async function load() {
    try {
      [items, tables] = await Promise.all([
        api.get('/api/pronouns', { languageId: lang.id, category }),
        api.get('/api/pronouns/tables', { languageId: lang.id })
      ]);
    } catch (err) { return errorToast(err); }
    paint();
  }

  const pronounForm = p => openForm({
    title: p ? 'Редакция на местоимение' : 'Ново местоимение',
    wide: true,
    fields: [
      { name: 'category', label: 'Категория', type: 'select', required: true, width: 'half', options: PRONOUN_CATEGORIES },
      { name: 'form', label: 'Форма на изучавания език', required: true, width: 'half', maxlength: 200 },
      { name: 'translationBg', label: 'Превод на български', required: true, width: 'half', maxlength: 300 },
      { name: 'translationEn', label: 'Превод на английски', width: 'half', maxlength: 300 },
      { name: 'grammaticalCategory', label: 'Граматическа категория', width: 'half', maxlength: 150 },
      { name: 'gender', label: 'Род (ако е приложимо)', width: 'half', maxlength: 50 },
      { name: 'number', label: 'Число', width: 'half', maxlength: 50 },
      { name: 'person', label: 'Лице', width: 'half', maxlength: 50 },
      { name: 'case', label: 'Падеж (ако е приложимо)', width: 'half', maxlength: 100 },
      { name: 'exampleSentence', label: 'Примерно изречение', maxlength: 1000 },
      { name: 'exampleTranslation', label: 'Превод на изречението', maxlength: 1000 },
      { name: 'notes', label: 'Бележки', type: 'textarea', maxlength: 2000 },
      {
        name: 'forms', label: 'Допълнителни форми (за таблицата)', type: 'list', addLabel: 'Добави форма',
        itemFields: [
          { name: 'label', label: 'Етикет (напр. падеж, род)', maxlength: 100 },
          { name: 'form', label: 'Форма', maxlength: 200 },
          { name: 'notes', label: 'Бележка', maxlength: 500 }
        ]
      }
    ],
    values: p || { category: category || 'Personal' },
    onSubmit: async v => {
      const payload = { ...v, languageId: lang.id, forms: (v.forms || []).filter(f => f.label && f.form) };
      if (p) await api.put(`/api/pronouns/${p.id}`, payload);
      else await api.post('/api/pronouns', payload);
      toast('Местоимението е запазено.', 'success');
      await load();
    }
  });

  const remove = async p => {
    if (!await confirmDialog(`Да се изтрие ли „${p.form}“?`, { confirmText: 'Изтрий', danger: true })) return;
    try { await api.del(`/api/pronouns/${p.id}`); await load(); } catch (e) { errorToast(e); }
  };

  function paint() {
    tabs.replaceChildren(
      h('button', { class: `tab${tab === 'list' ? ' active' : ''}`, onClick: () => { tab = 'list'; paint(); } }, 'Списък'),
      h('button', { class: `tab${tab === 'tables' ? ' active' : ''}`, onClick: () => { tab = 'tables'; paint(); } }, 'Таблици с форми'));

    if (!items.length && !category) {
      body.replaceChildren(h('div', { class: 'card' }, empty(`Още няма местоимения за ${lang.name}`,
        'Добави ги ръчно или импортирай CSV. Структурата позволява различни форми за всеки език.',
        h('button', { class: 'btn btn-primary', onClick: () => pronounForm(null) }, icon('plus'), 'Добави местоимение'))));
      return;
    }

    if (tab === 'tables') {
      body.replaceChildren(...(tables.length ? tables.map(t => h('div', { class: 'card card-accent' },
        h('h3', { style: 'margin-bottom:8px' }, t.categoryLabel),
        h('div', { class: 'table-wrap' }, h('table', null,
          h('thead', null, h('tr', null, h('th', null, 'Форма'), h('th', null, 'Превод'), t.columns.map(c => h('th', null, c)))),
          h('tbody', null, t.rows.map(r => h('tr', null,
            h('td', null, h('strong', null, annotate(r.form)), ' ', speakButton(r.form, undefined, 'Произнеси')),
            h('td', null, r.translationBg),
            t.columns.map(c => h('td', null, r.cells[c] ? [annotate(r.cells[c]), ' ', speakButton(r.cells[c], undefined, 'Произнеси')] : '–')))))))))
        : [h('div', { class: 'card' }, empty('Няма таблици', 'Добави допълнителни форми към местоименията, за да се изградят таблици.'))]));
      return;
    }

    body.replaceChildren(h('div', { class: 'card' },
      items.length ? h('div', { class: 'table-wrap' }, h('table', null,
        h('thead', null, h('tr', null, ['Форма', 'Превод', 'Категория', 'Род / число / лице / падеж', 'Пример', 'Усвояване', ''].map(t => h('th', null, t)))),
        h('tbody', null, items.map(p => h('tr', null,
          h('td', { class: 'nowrap' }, speakButton(p.form, undefined, 'Произнеси'), ' ', h('strong', null, annotate(p.form))),
          h('td', null, p.translationBg, p.translationEn ? h('div', { class: 'small muted' }, p.translationEn) : null),
          h('td', null, h('span', { class: 'badge accent' }, CAT_LABEL[p.category] || p.category)),
          h('td', { class: 'small' }, [p.gender, p.number, p.person, p.case].filter(Boolean).join(' · ') || '–'),
          h('td', null, p.exampleSentence ? h('div', { class: 'example', style: 'margin:0' }, speakButton(p.exampleSentence, undefined, 'Произнеси изречението'),
            h('div', null, annotate(p.exampleSentence), p.exampleTranslation ? h('div', { class: 'tx' }, p.exampleTranslation) : null)) : '–'),
          h('td', null, masteryBadge(p.mastery)),
          h('td', { class: 'actions' }, iconBtn('edit', 'Редактирай', () => pronounForm(p)), iconBtn('trash', 'Изтрий', () => remove(p), 'danger')))))))
        : empty('Няма местоимения в тази категория', null)));
  }

  view.append(
    pageHead('Местоимения', `Местоимения за ${lang.name} – форми, падежи и таблици, въведени от теб.`,
      h('button', { class: 'btn', onClick: () => openImportDialog({
        title: 'Импорт на местоимения от CSV', endpoint: '/api/pronouns/import', params: { languageId: lang.id }, templateUrl: '/api/pronouns/template',
        hint: 'Задължителни колони: Category (Personal, Possessive, Reflexive, Demonstrative, Interrogative, Relative, Indefinite, Negative или българско име), Form, TranslationBg. Допълнителни форми: „Етикет=Форма; Етикет2=Форма2“ в колона Forms.',
        onDone: load
      }) }, icon('upload'), 'Импорт CSV'),
      h('button', { class: 'btn btn-primary', onClick: () => pronounForm(null) }, icon('plus'), 'Ново местоимение')),
    h('div', { class: 'chips', style: 'margin-bottom:12px' },
      [{ value: '', label: 'Всички' }, ...PRONOUN_CATEGORIES].map(c => h('button', {
        class: `chip${category === c.value ? ' active' : ''}`,
        onClick: async e => { category = c.value; await load(); e.target.parentElement.querySelectorAll('.chip').forEach(x => x.classList.toggle('active', x === e.target)); }
      }, c.label))),
    tabs, body);
  await load();
}
