import { api } from '../api.js';
import { h, icon, iconBtn, toast, errorToast, confirmDialog, empty, annotate, debounce, select, masteryBadge } from '../ui.js';
import { openForm } from '../forms.js';
import { speakButton } from '../speech.js';
import { LEVEL_OPTIONS, SENTENCE_TYPES } from '../consts.js';
import { needLanguage, pageHead } from './common.js';

const TYPE_LABEL = Object.fromEntries(SENTENCE_TYPES.map(t => [t.value, t.label]));

const splitFormula = f => (f || '').split('+').map(s => s.trim()).filter(Boolean);

/** Визуално представяне на словореда: чипове за формулата и подравнени сегменти в примерите. */
export function formulaView(formula) {
  const parts = splitFormula(formula);
  if (!parts.length) return null;
  const nodes = [];
  parts.forEach((p, i) => {
    if (i) nodes.push(h('span', { class: 'plus' }, '+'));
    nodes.push(h('span', { class: 'part' }, p));
  });
  return h('div', { class: 'formula' }, nodes);
}

/** Преизползва се и от страница „Повторение“. */
export function structureBody(s, languageId) {
  const parts = splitFormula(s.formula);
  return h('div', { class: 'topic-body' },
    s.theory ? [h('h4', null, 'Теоретично обяснение'), h('div', { class: 'pre' }, annotate(s.theory, languageId))] : [],
    s.formula ? [h('h4', null, 'Формула / словоред'), formulaView(s.formula)] : [],
    s.examples.length ? [h('h4', null, 'Примери'), s.examples.map(e => {
      const segs = (e.segments || '').split('|').map(x => x.trim()).filter(Boolean);
      return h('div', { class: 'ex-item' },
        h('div', { class: 'row', style: 'flex-wrap:nowrap' }, speakButton(e.text, undefined, 'Произнеси изречението'),
          h('div', null,
            segs.length && segs.length === parts.length
              ? h('div', { class: 'aligned' }, segs.map((seg, i) => h('div', { class: 'seg' }, h('small', null, parts[i]), h('span', null, annotate(seg, languageId)))))
              : h('div', null, annotate(e.text, languageId)),
            e.translationBg ? h('div', { class: 'muted' }, e.translationBg) : null)));
    })] : [],
    s.notes ? [h('h4', null, 'Бележки'), h('div', { class: 'pre' }, s.notes)] : []);
}

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  const filters = { level: '', sentenceType: '', search: '' };
  let items = [];
  const host = h('div');

  async function load() {
    try {
      items = await api.get('/api/sentencestructures', { languageId: lang.id, ...filters });
    } catch (err) { return errorToast(err); }
    paint();
  }

  const structureForm = s => openForm({
    title: s ? 'Редакция на структура' : 'Нова структура на изречение',
    wide: true,
    fields: [
      { name: 'title', label: 'Заглавие', required: true, width: 'half', maxlength: 200 },
      { name: 'sentenceType', label: 'Тип изречение', type: 'select', width: 'half', options: SENTENCE_TYPES },
      { name: 'level', label: 'Ниво', type: 'select', width: 'half', options: LEVEL_OPTIONS },
      { name: 'formula', label: 'Формула / модел (елементите се разделят с „+“)', width: 'half', maxlength: 2000, placeholder: 'Подлог + Сказуемо + Допълнение' },
      { name: 'theory', label: 'Теоретично обяснение', type: 'textarea', rows: 4 },
      { name: 'notes', label: 'Допълнителни бележки', type: 'textarea' },
      {
        name: 'examples', label: 'Примерни конструкции', type: 'list', addLabel: 'Добави пример',
        itemFields: [
          { name: 'text', label: 'Пример на изучавания език', maxlength: 1000 },
          { name: 'translationBg', label: 'Превод на български', maxlength: 1000 },
          { name: 'segments', label: 'Сегменти (разделени с „|“, по реда на формулата)', maxlength: 1000 }
        ]
      }
    ],
    values: s || { level: 'A1', sentenceType: 'Positive' },
    onSubmit: async v => {
      const payload = { ...v, level: v.level || 'A1', sentenceType: v.sentenceType || 'Positive', languageId: lang.id, examples: (v.examples || []).filter(e => e.text) };
      if (s) await api.put(`/api/sentencestructures/${s.id}`, payload);
      else await api.post('/api/sentencestructures', payload);
      toast('Структурата е запазена.', 'success');
      await load();
    }
  });

  const remove = async s => {
    if (!await confirmDialog(`Да се изтрие ли „${s.title}“ с примерите и прогреса ѝ?`, { confirmText: 'Изтрий', danger: true })) return;
    try { await api.del(`/api/sentencestructures/${s.id}`); await load(); } catch (e) { errorToast(e); }
  };

  function paint() {
    if (!items.length) {
      host.replaceChildren(h('div', { class: 'card' }, empty(
        filters.level || filters.sentenceType || filters.search ? 'Няма резултати' : `Още няма структури на изречения за ${lang.name}`,
        'Въведи словореда и моделите така, както важат за този език.',
        h('button', { class: 'btn btn-primary', onClick: () => structureForm(null) }, icon('plus'), 'Добави структура'))));
      return;
    }
    host.replaceChildren(...items.map(s => h('details', { class: 'topic' },
      h('summary', null,
        h('span', { class: 'title' }, s.title),
        h('span', { class: 'badge accent' }, TYPE_LABEL[s.sentenceType] || s.sentenceType),
        h('span', { class: 'badge' }, s.level),
        masteryBadge(s.mastery),
        iconBtn('edit', 'Редактирай', e => { e.preventDefault(); structureForm(s); }),
        iconBtn('trash', 'Изтрий', e => { e.preventDefault(); remove(s); }, 'danger')),
      structureBody(s, lang.id))));
  }

  view.append(
    pageHead('Структура на изреченията', `Синтаксис и словоред за ${lang.name}.`,
      h('button', { class: 'btn btn-primary', onClick: () => structureForm(null) }, icon('plus'), 'Нова структура')),
    h('div', { class: 'toolbar', style: 'margin-bottom:14px' },
      h('input', { type: 'search', class: 'grow', placeholder: 'Търсене...', 'aria-label': 'Търсене', onInput: debounce(e => { filters.search = e.target.value.trim(); load(); }, 300) }),
      select([{ value: '', label: 'Всички типове' }, ...SENTENCE_TYPES], '', { 'aria-label': 'Тип', onChange: e => { filters.sentenceType = e.target.value; load(); } }),
      select([{ value: '', label: 'Всички нива' }, ...LEVEL_OPTIONS], '', { 'aria-label': 'Ниво', onChange: e => { filters.level = e.target.value; load(); } })),
    host);
  await load();
}
