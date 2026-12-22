import { api } from '../api.js';
import * as store from '../store.js';
import { h, icon, iconBtn, toast, errorToast, confirmDialog, empty, annotate, debounce, select, download, masteryBadge, openModal } from '../ui.js';
import { openForm, openImportDialog } from '../forms.js';
import { speakButton } from '../speech.js';
import { LEVEL_OPTIONS, PARTS_OF_SPEECH } from '../consts.js';
import { needLanguage, pageHead } from './common.js';

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  const filters = { search: '', categoryId: '', partOfSpeech: '', level: '', flag: '', sortBy: 'word', descending: false, page: 1, pageSize: 25 };
  let categories = [];
  let data = { items: [], total: 0 };
  const tableHost = h('div');
  const pager = h('div', { class: 'pager' });
  const catSelect = h('select', { 'aria-label': 'Категория', onChange: e => { filters.categoryId = e.target.value; filters.page = 1; load(); } });

  const reloadAll = async () => {
    store.invalidateLookup(lang.id);
    await store.ensureLookup(lang.id);
    await load();
  };

  async function loadCategories() {
    categories = await api.get('/api/vocabulary/categories', { languageId: lang.id });
    catSelect.replaceChildren(h('option', { value: '' }, 'Всички категории'),
      ...categories.map(c => h('option', { value: c.id, selected: String(c.id) === String(filters.categoryId) }, `${c.name} (${c.wordCount})`)));
  }

  async function load() {
    const params = {
      languageId: lang.id, search: filters.search, categoryId: filters.categoryId, partOfSpeech: filters.partOfSpeech,
      level: filters.level, sortBy: filters.sortBy, descending: filters.descending, page: filters.page, pageSize: filters.pageSize
    };
    if (filters.flag === 'favorite') params.favorite = true;
    if (filters.flag === 'learned') params.learned = true;
    if (filters.flag === 'notLearned') params.learned = false;
    if (filters.flag === 'difficult') params.difficult = true;
    try {
      data = await api.get('/api/vocabulary', params);
    } catch (err) { return errorToast(err); }
    paint();
  }

  const entryFields = () => [
    { name: 'word', label: 'Дума на изучавания език', required: true, width: 'half', maxlength: 300 },
    { name: 'translationBg', label: 'Превод на български', required: true, width: 'half', maxlength: 500 },
    { name: 'translationEn', label: 'Превод на английски (по желание)', width: 'half', maxlength: 500 },
    { name: 'pronunciation', label: 'Произношение', width: 'half', maxlength: 300 },
    { name: 'ipa', label: 'IPA транскрипция', width: 'half', maxlength: 300 },
    { name: 'partOfSpeech', label: 'Част на речта', width: 'half', maxlength: 100, list: 'pos-list' },
    {
      name: 'categoryId', label: 'Категория', type: 'select', cast: 'int', width: 'half',
      options: [{ value: '', label: '– без категория –' }, ...categories.map(c => ({ value: c.id, label: c.name }))]
    },
    { name: 'level', label: 'Ниво на трудност', type: 'select', width: 'half', options: [{ value: '', label: '– не е зададено –' }, ...LEVEL_OPTIONS] },
    { name: 'notes', label: 'Бележки', type: 'textarea', maxlength: 4000 },
    {
      name: 'examples', label: 'Примерни изречения', type: 'list', addLabel: 'Добави изречение',
      itemFields: [
        { name: 'text', label: 'Изречение', maxlength: 1000 },
        { name: 'translationBg', label: 'Превод (BG)', maxlength: 1000 },
        { name: 'translationEn', label: 'Превод (EN)', maxlength: 1000 }
      ]
    },
    { name: 'isFavorite', label: 'Любима', type: 'checkbox', width: 'half' },
    { name: 'isLearned', label: 'Научена', type: 'checkbox', width: 'half' },
    { name: 'isDifficult', label: 'Трудна', type: 'checkbox', width: 'half' }
  ];

  const openEntryForm = entry => openForm({
    title: entry ? 'Редакция на дума' : 'Нова дума',
    wide: true,
    fields: entryFields(),
    values: entry || {},
    onSubmit: async v => {
      const payload = { ...v, languageId: lang.id, examples: (v.examples || []).filter(e => e.text) };
      if (entry) await api.put(`/api/vocabulary/${entry.id}`, payload);
      else await api.post('/api/vocabulary', payload);
      toast(entry ? 'Думата е обновена.' : 'Думата е добавена.', 'success');
      await loadCategories();
      await reloadAll();
    }
  });

  const removeEntry = async entry => {
    if (!await confirmDialog(`Да се изтрие ли думата „${entry.word}“ заедно с прогреса ѝ?`, { confirmText: 'Изтрий', danger: true })) return;
    try {
      await api.del(`/api/vocabulary/${entry.id}`);
      await loadCategories();
      await reloadAll();
    } catch (err) { errorToast(err); }
  };

  const toggle = async (entry, key) => {
    try {
      await api.patch(`/api/vocabulary/${entry.id}/flags`, { [key]: !entry[key] });
      await load();
    } catch (err) { errorToast(err); }
  };

  function manageCategories() {
    const host = h('div', { class: 'stack' });
    const paintCats = async () => {
      await loadCategories();
      host.replaceChildren(
        h('div', { class: 'row' }, h('button', { class: 'btn btn-primary btn-sm', onClick: () => categoryForm(null) }, icon('plus'), 'Нова категория')),
        categories.length
          ? h('table', null, h('tbody', null, categories.map(c => h('tr', null,
            h('td', null, c.name), h('td', { class: 'muted' }, `${c.wordCount} думи`),
            h('td', { class: 'actions' },
              iconBtn('edit', 'Преименувай', () => categoryForm(c)),
              iconBtn('trash', 'Изтрий', async () => {
                if (!await confirmDialog(`Да се изтрие ли категорията „${c.name}“? Думите остават, но без категория.`, { confirmText: 'Изтрий', danger: true })) return;
                try { await api.del(`/api/vocabulary/categories/${c.id}`); await paintCats(); await load(); } catch (e) { errorToast(e); }
              }, 'danger'))))))
          : h('p', { class: 'muted' }, 'Още няма категории.'));
    };
    const categoryForm = cat => openForm({
      title: cat ? 'Преименуване' : 'Нова категория',
      fields: [{ name: 'name', label: 'Име', required: true, maxlength: 100 }],
      values: cat || {},
      onSubmit: async v => {
        if (cat) await api.put(`/api/vocabulary/categories/${cat.id}`, { ...v, languageId: lang.id });
        else await api.post('/api/vocabulary/categories', { ...v, languageId: lang.id });
        await paintCats();
      }
    });
    openModal({ title: 'Категории на думите', content: host, onClose: () => load() });
    paintCats();
  }

  function paint() {
    const rows = data.items.map(w => h('tr', null,
      h('td', { class: 'word-cell' },
        h('div', { class: 'row', style: 'flex-wrap:nowrap' },
          speakButton(w.word, undefined, 'Произнеси думата'),
          h('div', null,
            h('div', { class: 'word' }, annotate(w.word)),
            h('div', { class: 'sub' }, [w.pronunciation, w.ipa ? `/${w.ipa.replace(/^\/|\/$/g, '')}/` : null].filter(Boolean).join(' · ')))),
        w.examples.slice(0, 2).map(ex => h('div', { class: 'example' },
          speakButton(ex.text, undefined, 'Произнеси изречението'),
          h('div', null, h('div', null, annotate(ex.text)),
            (ex.translationBg || ex.translationEn) ? h('div', { class: 'tx' }, ex.translationBg || ex.translationEn) : null)))),
      h('td', null, h('div', null, w.translationBg), w.translationEn ? h('div', { class: 'small muted' }, w.translationEn) : null,
        w.notes ? h('div', { class: 'small muted', style: 'margin-top:4px' }, w.notes) : null),
      h('td', null, w.partOfSpeech || '–'),
      h('td', null, w.categoryName || '–'),
      h('td', null, w.level ? h('span', { class: 'badge' }, w.level) : '–'),
      h('td', null, masteryBadge(w.mastery), (w.correctCount + w.wrongCount) ? h('div', { class: 'small muted' }, `верни: ${w.correctCount}, грешни: ${w.wrongCount}`) : null),
      h('td', { class: 'nowrap' },
        iconBtn('star', 'Любима', () => toggle(w, 'isFavorite'), w.isFavorite ? 'on' : ''),
        iconBtn('check', 'Научена', () => toggle(w, 'isLearned'), w.isLearned ? 'on' : ''),
        iconBtn('flag', 'Трудна', () => toggle(w, 'isDifficult'), w.isDifficult ? 'on' : '')),
      h('td', { class: 'actions' },
        iconBtn('edit', 'Редактирай', () => openEntryForm(w)),
        iconBtn('trash', 'Изтрий', () => removeEntry(w), 'danger'))));

    tableHost.replaceChildren(data.items.length
      ? h('div', { class: 'table-wrap' }, h('table', null,
        h('thead', null, h('tr', null, ['Дума', 'Превод', 'Част на речта', 'Категория', 'Ниво', 'Усвояване', 'Отметки', ''].map(t => h('th', null, t)))),
        h('tbody', null, rows)))
      : empty(
        filters.search || filters.categoryId || filters.level || filters.flag || filters.partOfSpeech ? 'Няма резултати' : 'Речникът е празен',
        filters.search || filters.categoryId || filters.level || filters.flag || filters.partOfSpeech
          ? 'Опитай с други филтри.'
          : 'Добави първата си дума или импортирай CSV файл. Приложението не добавя думи автоматично.'));

    const pages = Math.max(1, Math.ceil(data.total / filters.pageSize));
    pager.replaceChildren(
      h('button', { class: 'btn btn-sm', disabled: filters.page <= 1, onClick: () => { filters.page--; load(); } }, 'Назад'),
      h('span', { class: 'muted' }, `Стр. ${filters.page} от ${pages} · ${data.total} думи`),
      h('button', { class: 'btn btn-sm', disabled: filters.page >= pages, onClick: () => { filters.page++; load(); } }, 'Напред'));
  }

  await loadCategories();

  const search = h('input', {
    type: 'search', class: 'grow', placeholder: 'Търсене по дума, превод или бележка...', 'aria-label': 'Търсене',
    onInput: debounce(e => { filters.search = e.target.value.trim(); filters.page = 1; load(); }, 300)
  });
  const posSel = select([{ value: '', label: 'Всички части на речта' }, ...PARTS_OF_SPEECH.map(p => ({ value: p, label: p }))], '', {
    'aria-label': 'Част на речта', onChange: e => { filters.partOfSpeech = e.target.value; filters.page = 1; load(); }
  });
  const levelSel = select([{ value: '', label: 'Всички нива' }, ...LEVEL_OPTIONS], '', {
    'aria-label': 'Ниво', onChange: e => { filters.level = e.target.value; filters.page = 1; load(); }
  });
  const flagSel = select([
    { value: '', label: 'Всички думи' }, { value: 'favorite', label: 'Любими' }, { value: 'learned', label: 'Научени' },
    { value: 'notLearned', label: 'Ненаучени' }, { value: 'difficult', label: 'Трудни' }
  ], '', { 'aria-label': 'Отметки', onChange: e => { filters.flag = e.target.value; filters.page = 1; load(); } });
  const sortSel = select([
    { value: 'word', label: 'Подредба: дума' }, { value: 'translation', label: 'Подредба: превод' },
    { value: 'date', label: 'Подредба: дата на добавяне' }, { value: 'level', label: 'Подредба: ниво' }, { value: 'category', label: 'Подредба: категория' }
  ], 'word', { 'aria-label': 'Подредба', onChange: e => { filters.sortBy = e.target.value; load(); } });
  const dirBtn = h('button', {
    class: 'btn btn-sm', title: 'Посока на подредбата', onClick: () => {
      filters.descending = !filters.descending;
      dirBtn.textContent = filters.descending ? 'Низходящо' : 'Възходящо';
      load();
    }
  }, 'Възходящо');

  view.append(
    h('datalist', { id: 'pos-list' }, PARTS_OF_SPEECH.map(p => h('option', { value: p }))),
    pageHead('Моят речник', `Личен речник за ${lang.name}. Преводът в Tooltip се взема само от въведените от теб думи.`,
      h('button', { class: 'btn', onClick: manageCategories }, icon('list'), 'Категории'),
      h('button', { class: 'btn', onClick: () => openImportDialog({
        title: 'Импорт на думи от CSV', endpoint: '/api/vocabulary/import', params: { languageId: lang.id }, templateUrl: '/api/vocabulary/template',
        hint: 'Задължителни колони: Word и TranslationBg. Няколко примера в една клетка се разделят с „||“. Нивото е A1–C2. Липсващите категории се създават автоматично.',
        onDone: async () => { await loadCategories(); await reloadAll(); }
      }) }, icon('upload'), 'Импорт CSV'),
      h('button', { class: 'btn', onClick: () => download(`/api/vocabulary/export?languageId=${lang.id}`) }, icon('download'), 'Експорт CSV'),
      h('button', { class: 'btn btn-primary', onClick: () => openEntryForm(null) }, icon('plus'), 'Добави дума')),
    h('div', { class: 'card' },
      h('div', { class: 'toolbar', style: 'margin-bottom:12px' }, search, catSelect, posSel, levelSel, flagSel, sortSel, dirBtn),
      tableHost, pager));
  await load();
}
