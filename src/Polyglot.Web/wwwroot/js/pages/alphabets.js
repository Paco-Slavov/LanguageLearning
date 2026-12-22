import { api } from '../api.js';
import * as store from '../store.js';
import { h, icon, iconBtn, toast, errorToast, confirmDialog, empty, annotate } from '../ui.js';
import { openForm, openImportDialog } from '../forms.js';
import { speakButton } from '../speech.js';
import { needLanguage, pageHead } from './common.js';

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  let alphabets = [];
  let currentId = null;
  let letters = [];
  const tabs = h('div', { class: 'tabs' });
  const body = h('div');

  async function loadAlphabets(selectId) {
    alphabets = await api.get('/api/alphabets', { languageId: lang.id });
    currentId = alphabets.find(a => a.id === (selectId ?? currentId))?.id ?? alphabets[0]?.id ?? null;
    await loadLetters();
  }

  async function loadLetters() {
    letters = currentId ? await api.get(`/api/alphabets/${currentId}/letters`) : [];
    paint();
  }

  const alphabetForm = alphabet => openForm({
    title: alphabet ? 'Редакция на азбука' : 'Нова азбука',
    fields: [
      { name: 'name', label: 'Име', required: true, maxlength: 100, help: 'Например: Кирилица, Латиница, Хирагана.' },
      { name: 'description', label: 'Описание', type: 'textarea', maxlength: 500 }
    ],
    values: alphabet || {},
    onSubmit: async v => {
      const saved = alphabet
        ? await api.put(`/api/alphabets/${alphabet.id}`, { ...v, languageId: lang.id })
        : await api.post('/api/alphabets', { ...v, languageId: lang.id });
      await loadAlphabets(saved.id);
    }
  });

  const deleteAlphabet = async alphabet => {
    if (!await confirmDialog(`Да се изтрие ли азбуката „${alphabet.name}“?`, { confirmText: 'Продължи', danger: true })) return;
    try {
      await api.del(`/api/alphabets/${alphabet.id}`);
    } catch (err) {
      if (err.status !== 409) return errorToast(err);
      if (!await confirmDialog(err.message, { confirmText: 'Изтрий завинаги', danger: true })) return;
      try { await api.del(`/api/alphabets/${alphabet.id}`, { force: true }); } catch (e) { return errorToast(e); }
    }
    toast('Азбуката е изтрита.', 'success');
    await loadAlphabets(null);
  };

  const letterForm = letter => openForm({
    title: letter ? 'Редакция на буква' : 'Нова буква',
    wide: true,
    fields: [
      { name: 'upper', label: 'Главна буква', width: 'half', maxlength: 20 },
      { name: 'lower', label: 'Малка буква', width: 'half', maxlength: 20 },
      { name: 'name', label: 'Име', required: true, width: 'half', maxlength: 100 },
      { name: 'pronunciation', label: 'Произношение', width: 'half', maxlength: 200 },
      { name: 'transcription', label: 'Транскрипция', width: 'half', maxlength: 200 },
      { name: 'exampleWord', label: 'Примерна дума', width: 'half', maxlength: 200 },
      { name: 'exampleTranslation', label: 'Превод на примерната дума', width: 'half', maxlength: 200 },
      { name: 'notes', label: 'Допълнителни бележки', type: 'textarea', maxlength: 2000 }
    ],
    values: letter || {},
    onSubmit: async v => {
      if (!v.upper && !v.lower) throw new Error('Въведи поне главна или малка буква.');
      if (letter) await api.put(`/api/alphabets/letters/${letter.id}`, { ...v, alphabetId: currentId });
      else await api.post(`/api/alphabets/${currentId}/letters`, v);
      await loadLetters();
    }
  });

  const deleteLetter = async letter => {
    if (!await confirmDialog(`Да се изтрие ли буквата „${letter.upper || letter.lower}“?`, { confirmText: 'Изтрий', danger: true })) return;
    try {
      await api.del(`/api/alphabets/letters/${letter.id}`);
      await loadLetters();
    } catch (err) { errorToast(err); }
  };

  const move = async (index, delta) => {
    const target = index + delta;
    if (target < 0 || target >= letters.length) return;
    const ids = letters.map(l => l.id);
    [ids[index], ids[target]] = [ids[target], ids[index]];
    try {
      await api.put(`/api/alphabets/${currentId}/letters/order`, ids);
      await loadLetters();
    } catch (err) { errorToast(err); }
  };

  function paint() {
    tabs.replaceChildren(...alphabets.map(a => h('button', {
      class: `tab${a.id === currentId ? ' active' : ''}`,
      onClick: async () => { currentId = a.id; await loadLetters(); }
    }, `${a.name} (${a.letterCount})`)));

    if (!alphabets.length) {
      body.replaceChildren(h('div', { class: 'card' }, empty('Няма азбука за този език',
        'Създай азбука (например „Кирилица“) и добави буквите ѝ.',
        h('button', { class: 'btn btn-primary', onClick: () => alphabetForm(null) }, icon('plus'), 'Създай азбука'))));
      return;
    }

    const current = alphabets.find(a => a.id === currentId);
    const rows = letters.map((l, i) => h('tr', null,
      h('td', { class: 'muted' }, i + 1),
      h('td', { class: 'letters-big nowrap' }, `${l.upper}${l.lower && l.lower !== l.upper ? ' ' + l.lower : ''}`,
        speakButton(l.lower || l.upper, undefined, 'Произнеси буквата')),
      h('td', null, l.name),
      h('td', null, l.pronunciation || '–'),
      h('td', null, l.transcription || '–'),
      h('td', null, l.exampleWord
        ? h('span', null, annotate(l.exampleWord), ' ', speakButton(l.exampleWord, undefined, 'Произнеси примера'),
          l.exampleTranslation ? h('span', { class: 'muted' }, ` – ${l.exampleTranslation}`) : null)
        : '–'),
      h('td', { class: 'small muted' }, l.notes || ''),
      h('td', { class: 'actions' },
        iconBtn('up', 'Нагоре', () => move(i, -1)),
        iconBtn('down', 'Надолу', () => move(i, 1)),
        iconBtn('edit', 'Редактирай', () => letterForm(l)),
        iconBtn('trash', 'Изтрий', () => deleteLetter(l), 'danger'))));

    body.replaceChildren(h('div', { class: 'card card-accent' },
      h('div', { class: 'spread', style: 'margin-bottom:10px' },
        h('div', null, h('h3', null, current.name), current.description ? h('p', { class: 'muted small', style: 'margin:2px 0 0' }, current.description) : null),
        h('div', { class: 'row' },
          h('button', { class: 'btn btn-sm', onClick: () => alphabetForm(current) }, icon('edit'), 'Преименувай'),
          h('button', { class: 'btn btn-sm btn-danger', onClick: () => deleteAlphabet(current) }, icon('trash'), 'Изтрий азбуката'))),
      letters.length
        ? h('div', { class: 'table-wrap' }, h('table', null,
          h('thead', null, h('tr', null, ['№', 'Буква', 'Име', 'Произношение', 'Транскрипция', 'Пример', 'Бележки', ''].map(t => h('th', null, t)))),
          h('tbody', null, rows)))
        : empty('Азбуката е празна', 'Добави букви ръчно или импортирай CSV файл.')));
  }

  view.append(
    pageHead('Азбуки', `Азбуки и писмени системи за ${lang.name}. Поддържа се пълният Unicode.`,
      h('button', { class: 'btn', onClick: () => alphabetForm(null) }, icon('plus'), 'Нова азбука'),
      h('button', { class: 'btn', onClick: () => currentId ? openImportDialog({
        title: 'Импорт на букви от CSV', endpoint: `/api/alphabets/${currentId}/letters/import`, templateUrl: '/api/alphabets/letters/template',
        hint: 'Задължителна колона: Name, плюс поне една от Upper/Lower.', onDone: () => loadLetters()
      }) : toast('Първо създай азбука.', 'error') }, icon('upload'), 'Импорт CSV'),
      h('button', { class: 'btn btn-primary', onClick: () => currentId ? letterForm(null) : toast('Първо създай азбука.', 'error') }, icon('plus'), 'Добави буква')),
    tabs, body);
  await loadAlphabets();
}
