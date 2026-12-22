import { api } from '../api.js';
import { h, icon, iconBtn, toast, errorToast, confirmDialog, empty, annotate, debounce, select, masteryBadge, openModal } from '../ui.js';
import { openForm } from '../forms.js';
import { speakButton } from '../speech.js';
import { LEVEL_OPTIONS } from '../consts.js';
import { needLanguage, pageHead } from './common.js';

/** Преизползва се и от страница „Повторение“. */
export function topicBody(t, languageId) {
  const section = (title, text) => text ? [h('h4', null, title), h('div', { class: 'pre' }, annotate(text, languageId))] : [];
  return h('div', { class: 'topic-body' },
    section('Теоретично обяснение', t.theory),
    section('Правила', t.rules),
    t.formula ? [h('h4', null, 'Формула / модел'), h('div', { class: 'mono pre' }, t.formula)] : [],
    t.examples.length
      ? [h('h4', null, 'Примерни изречения'), t.examples.map(e => h('div', { class: 'ex-item' },
        h('div', { class: 'row', style: 'flex-wrap:nowrap' }, speakButton(e.text, undefined, 'Произнеси изречението'),
          h('div', null, h('div', null, annotate(e.text, languageId)),
            e.translationBg ? h('div', { class: 'muted' }, e.translationBg) : null,
            e.translationEn ? h('div', { class: 'muted small' }, e.translationEn) : null,
            e.notes ? h('div', { class: 'small muted' }, e.notes) : null))))]
      : [],
    t.examples.length ? h('div', { style: 'margin-top:8px' }, h('button', {
      class: 'btn btn-sm', onClick: () => speakAll(t.examples.map(e => e.text))
    }, icon('speaker'), 'Произнеси всички примери')) : null,
    section('Бележки', t.notes));
}

import { speak } from '../speech.js';
function speakAll(texts) {
  speak(texts.join('. '));
}

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  const filters = { categoryId: '', level: '', search: '' };
  let categories = [];
  let topics = [];
  const listHost = h('div');
  const catSelect = h('select', { 'aria-label': 'Категория', onChange: e => { filters.categoryId = e.target.value; load(); } });

  const catOptions = (includeEmpty = '') => {
    const out = includeEmpty ? [{ value: '', label: includeEmpty }] : [];
    const walk = (parentId, depth) => {
      categories.filter(c => (c.parentId ?? null) === parentId).forEach(c => {
        out.push({ value: c.id, label: `${'— '.repeat(depth)}${c.name}` });
        walk(c.id, depth + 1);
      });
    };
    walk(null, 0);
    return out;
  };

  async function loadCategories() {
    categories = await api.get('/api/grammar/categories');
    catSelect.replaceChildren(...catOptions('Всички категории').map(o => h('option', { value: o.value, selected: String(o.value) === String(filters.categoryId) }, o.label)));
  }

  async function load() {
    try {
      topics = await api.get('/api/grammar/topics', { languageId: lang.id, categoryId: filters.categoryId, level: filters.level, search: filters.search });
    } catch (err) { return errorToast(err); }
    paint();
  }

  const topicForm = topic => openForm({
    title: topic ? 'Редакция на граматическа тема' : 'Нова граматическа тема',
    wide: true,
    fields: [
      { name: 'title', label: 'Заглавие', required: true, width: 'half', maxlength: 200 },
      { name: 'categoryId', label: 'Категория', type: 'select', cast: 'int', required: true, width: 'half', options: catOptions('– избери –') },
      { name: 'level', label: 'Ниво', type: 'select', width: 'half', options: LEVEL_OPTIONS },
      { name: 'formula', label: 'Формула или модел', width: 'half', maxlength: 2000 },
      { name: 'theory', label: 'Теоретично обяснение', type: 'textarea', rows: 5 },
      { name: 'rules', label: 'Правила', type: 'textarea', rows: 4 },
      { name: 'notes', label: 'Бележки', type: 'textarea' },
      {
        name: 'examples', label: 'Примерни изречения', type: 'list', addLabel: 'Добави пример',
        itemFields: [
          { name: 'text', label: 'Изречение', maxlength: 1000 },
          { name: 'translationBg', label: 'Превод на български', maxlength: 1000 },
          { name: 'translationEn', label: 'Превод на английски', maxlength: 1000 },
          { name: 'notes', label: 'Бележка', maxlength: 1000 }
        ]
      }
    ],
    values: topic ? { ...topic, categoryId: topic.categoryId } : { level: 'A1' },
    onSubmit: async v => {
      const payload = { ...v, level: v.level || 'A1', languageId: lang.id, examples: (v.examples || []).filter(e => e.text) };
      if (topic) await api.put(`/api/grammar/topics/${topic.id}`, payload);
      else await api.post('/api/grammar/topics', payload);
      toast('Темата е запазена.', 'success');
      await load();
    }
  });

  const removeTopic = async t => {
    if (!await confirmDialog(`Да се изтрие ли темата „${t.title}“ заедно с примерите и прогреса ѝ?`, { confirmText: 'Изтрий', danger: true })) return;
    try { await api.del(`/api/grammar/topics/${t.id}`); await load(); } catch (e) { errorToast(e); }
  };

  function manageCategories() {
    const host = h('div', { class: 'stack' });
    const paintCats = async () => {
      await loadCategories();
      const rows = [];
      const walk = (parentId, depth) => categories.filter(c => (c.parentId ?? null) === parentId).forEach(c => {
        rows.push(h('tr', null,
          h('td', { style: `padding-left:${10 + depth * 18}px` }, c.name),
          h('td', { class: 'actions' },
            iconBtn('edit', 'Редактирай', () => catForm(c)),
            iconBtn('trash', 'Изтрий', async () => {
              if (!await confirmDialog(`Да се изтрие ли категорията „${c.name}“?`, { confirmText: 'Изтрий', danger: true })) return;
              try { await api.del(`/api/grammar/categories/${c.id}`); await paintCats(); } catch (e) { errorToast(e); }
            }, 'danger'))));
        walk(c.id, depth + 1);
      });
      walk(null, 0);
      host.replaceChildren(
        h('p', { class: 'muted small' }, 'Категориите са общи за всички езици. Тема, която не е приложима за даден език, просто не се добавя.'),
        h('div', { class: 'row' }, h('button', { class: 'btn btn-primary btn-sm', onClick: () => catForm(null) }, icon('plus'), 'Нова категория')),
        h('table', null, h('tbody', null, rows)));
    };
    const catForm = cat => openForm({
      title: cat ? 'Редакция на категория' : 'Нова категория',
      fields: [
        { name: 'name', label: 'Име', required: true, maxlength: 150 },
        { name: 'parentId', label: 'Родителска категория', type: 'select', cast: 'int', options: catOptions('– без родител –').filter(o => !cat || o.value !== cat.id) },
        { name: 'sortOrder', label: 'Ред', type: 'number', width: 'half' }
      ],
      values: cat || { sortOrder: 0 },
      onSubmit: async v => {
        const body = { ...v, sortOrder: v.sortOrder ?? 0 };
        if (cat) await api.put(`/api/grammar/categories/${cat.id}`, body);
        else await api.post('/api/grammar/categories', body);
        await paintCats();
      }
    });
    openModal({ title: 'Граматически категории', content: host, onClose: async () => { await loadCategories(); await load(); } });
    paintCats();
  }

  function paint() {
    if (!topics.length) {
      listHost.replaceChildren(h('div', { class: 'card' }, empty(
        filters.search || filters.categoryId || filters.level ? 'Няма резултати' : `Още няма граматически теми за ${lang.name}`,
        'Добави правилата така, както ги учиш – приложението не налага еднакви правила за всички езици.',
        h('button', { class: 'btn btn-primary', onClick: () => topicForm(null) }, icon('plus'), 'Добави тема'))));
      return;
    }
    listHost.replaceChildren(...topics.map(t => h('details', { class: 'topic' },
      h('summary', null,
        h('span', { class: 'title' }, t.title),
        h('span', { class: 'badge accent' }, t.categoryName),
        h('span', { class: 'badge' }, t.level),
        masteryBadge(t.mastery),
        iconBtn('edit', 'Редактирай', e => { e.preventDefault(); topicForm(t); }),
        iconBtn('trash', 'Изтрий', e => { e.preventDefault(); removeTopic(t); }, 'danger')),
      topicBody(t, lang.id))));
  }

  await loadCategories();
  view.append(
    pageHead('Граматика', `Граматически правила за ${lang.name}, въведени от теб.`,
      h('button', { class: 'btn', onClick: manageCategories }, icon('list'), 'Категории'),
      h('button', { class: 'btn btn-primary', onClick: () => topicForm(null) }, icon('plus'), 'Нова тема')),
    h('div', { class: 'toolbar', style: 'margin-bottom:14px' },
      h('input', {
        type: 'search', class: 'grow', placeholder: 'Търсене в темите...', 'aria-label': 'Търсене',
        onInput: debounce(e => { filters.search = e.target.value.trim(); load(); }, 300)
      }),
      catSelect,
      select([{ value: '', label: 'Всички нива' }, ...LEVEL_OPTIONS], '', { 'aria-label': 'Ниво', onChange: e => { filters.level = e.target.value; load(); } })),
    listHost);
  await load();
}
