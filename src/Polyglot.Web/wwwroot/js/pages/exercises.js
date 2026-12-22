import { api } from '../api.js';
import * as store from '../store.js';
import { h, icon, errorToast, empty, annotate, select, formatDate, masteryBadge } from '../ui.js';
import { speakButton } from '../speech.js';
import { LEVEL_OPTIONS, EXERCISE_TYPES, EXERCISE_TYPE_LABEL, EXERCISE_MODES, EXERCISE_MODE_LABEL, PRONOUN_CATEGORIES } from '../consts.js';
import { needLanguage, pageHead } from './common.js';

// Типове, при които подсказката (Tooltip) с превод не издава отговора.
const TOOLTIP_SAFE = new Set(['FillInBlanks', 'GrammarExercise', 'SentenceConstruction']);

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  const root = h('div');
  view.append(pageHead('Упражнения', `Упражнения за ${lang.name}, генерирани само от твоето съдържание.`), root);

  const setup = { type: 'MultipleChoice', categoryId: '', level: '', count: 10, mode: 'Mixed' };
  let availability = [];

  async function showSetup() {
    root.replaceChildren(h('div', { class: 'muted' }, 'Зареждане...'));
    try {
      availability = await api.get('/api/exercises/availability', {
        languageId: lang.id, categoryId: setup.categoryId, level: setup.level, mode: setup.mode
      });
    } catch (err) { root.replaceChildren(); return errorToast(err); }

    const categoriesFor = async type => {
      if (['MultipleChoice', 'TranslationWriting', 'ReverseTranslation', 'WordMatching', 'FillInBlanks'].includes(type)) {
        const cats = await api.get('/api/vocabulary/categories', { languageId: lang.id });
        return cats.map(c => ({ value: c.id, label: c.name }));
      }
      if (type === 'GrammarExercise') {
        const cats = await api.get('/api/grammar/categories');
        return cats.map(c => ({ value: c.id, label: c.name }));
      }
      if (type === 'PronounExercise') return PRONOUN_CATEGORIES.map((c, i) => ({ value: i + 1, label: c.label }));
      return [];
    };

    const catHost = h('div', { class: 'field' });
    const paintCats = async () => {
      const opts = await categoriesFor(setup.type);
      if (!opts.length) { catHost.hidden = true; setup.categoryId = ''; return; }
      catHost.hidden = false;
      catHost.replaceChildren(h('span', null, 'Категория'),
        select([{ value: '', label: 'Всички' }, ...opts], setup.categoryId, {
          'aria-label': 'Категория', onChange: e => { setup.categoryId = e.target.value; }
        }));
    };

    const cards = h('div', { class: 'grid cols-3' });
    const paintCards = () => cards.replaceChildren(...EXERCISE_TYPES.map(t => {
      const a = availability.find(x => x.type === t.value) || {};
      const sel = setup.type === t.value;
      return h('button', {
        type: 'button',
        class: `card type-card${sel ? ' selected' : ''}${a.isAvailable ? '' : ' unavailable'}`,
        'aria-pressed': sel,
        onClick: async () => { setup.type = t.value; setup.categoryId = ''; paintCards(); await paintCats(); paintStart(); }
      }, h('strong', null, t.label), h('div', { class: 'small muted' }, t.desc),
      h('div', { class: 'small', style: 'margin-top:6px' }, a.isAvailable ? `Налични елементи: ${a.availableItems}` : (a.message || 'Няма достатъчно данни.')));
    }));

    const startBox = h('div', { class: 'row', style: 'margin-top:12px' });
    const paintStart = () => {
      const a = availability.find(x => x.type === setup.type) || {};
      startBox.replaceChildren(
        h('button', { class: 'btn btn-primary', disabled: !a.isAvailable, onClick: start }, 'Започни упражнението'),
        !a.isAvailable ? h('span', { class: 'muted small' }, a.message || 'Няма достатъчно данни за този тип упражнение.') : null);
    };

    async function start() {
      try {
        const session = await api.post('/api/exercises/generate', {
          languageId: lang.id, type: setup.type, categoryId: setup.categoryId ? Number(setup.categoryId) : null,
          level: setup.level || null, count: setup.count, mode: setup.mode
        });
        runSession(session);
      } catch (err) { errorToast(err); }
    }

    root.replaceChildren(
      h('div', { class: 'card' },
        h('div', { class: 'toolbar', style: 'margin-bottom:12px' },
          h('label', { class: 'field' }, h('span', null, 'Материал'),
            select(EXERCISE_MODES, setup.mode, { onChange: async e => { setup.mode = e.target.value; await showSetup(); } })),
          h('label', { class: 'field' }, h('span', null, 'Ниво'),
            select([{ value: '', label: 'Всички нива' }, ...LEVEL_OPTIONS], setup.level, { onChange: async e => { setup.level = e.target.value; await showSetup(); } })),
          h('label', { class: 'field' }, h('span', null, 'Брой въпроси'),
            h('input', { type: 'number', min: 1, max: 50, value: setup.count, onChange: e => { setup.count = Math.min(50, Math.max(1, parseInt(e.target.value, 10) || 10)); e.target.value = setup.count; } })),
          catHost),
        cards, startBox),
      h('div', { id: 'history-host' }));
    paintCards();
    await paintCats();
    paintStart();
    loadHistory();
  }

  async function loadHistory() {
    const host = root.querySelector('#history-host');
    if (!host) return;
    try {
      const rows = await api.get('/api/exercises/history', { languageId: lang.id, take: 15 });
      host.replaceChildren(h('div', { class: 'card', style: 'margin-top:16px' }, h('h3', null, 'Последни упражнения'),
        rows.length
          ? h('div', { class: 'table-wrap' }, h('table', null,
            h('thead', null, h('tr', null, ['Дата', 'Тип', 'Материал', 'Резултат'].map(t => h('th', null, t)))),
            h('tbody', null, rows.map(r => h('tr', null,
              h('td', null, formatDate(r.startedAt, true)),
              h('td', null, EXERCISE_TYPE_LABEL[r.type] || r.type),
              h('td', null, EXERCISE_MODE_LABEL[r.mode] || r.mode),
              h('td', null, r.completedAt ? `${r.correct} от ${r.total} (${Math.round(r.percent)}%)` : 'Незавършено'))))))
          : h('p', { class: 'muted' }, 'Още няма проведени упражнения.')));
    } catch { /* историята не е критична */ }
  }

  function runSession(session) {
    let index = 0;
    const total = session.questions.length;
    const box = h('div', { class: 'card exercise-card' });
    root.replaceChildren(box);

    const progressBar = () => h('div', { class: 'progressbar', role: 'progressbar', 'aria-valuemin': 0, 'aria-valuemax': total, 'aria-valuenow': index },
      h('div', { style: `width:${Math.round(index / total * 100)}%` }));

    function showQuestion() {
      const q = session.questions[index];
      const safe = TOOLTIP_SAFE.has(session.type);
      let answered = false;
      const feedback = h('div', { class: 'feedback', hidden: true, role: 'status' });
      const nextBtn = h('button', { class: 'btn btn-primary', hidden: true, onClick: next }, index + 1 < total ? 'Следващ въпрос' : 'Виж резултата');
      const controls = h('div', { class: 'stack' });
      const unsure = h('input', { type: 'checkbox', id: 'unsure' });
      const unsureLabel = h('label', { class: 'check small', for: 'unsure' }, unsure, ' Не съм сигурен (правилен, но с колебание)');

      async function submit(body) {
        if (answered) return;
        answered = true;
        controls.querySelectorAll('button,input,select').forEach(x => { x.disabled = true; });
        unsure.disabled = true;
        try {
          const res = await api.post(`/api/exercises/${session.exerciseId}/answer`, { questionId: q.id, unsure: unsure.checked, ...body });
          feedback.hidden = false;
          feedback.className = `feedback ${res.isCorrect ? 'ok' : 'bad'}`;
          feedback.replaceChildren(
            h('strong', null, res.isCorrect ? 'Правилно.' : 'Неправилно.'),
            !res.isCorrect && res.correctAnswer && !res.pairResults ? h('div', null, `Верен отговор: ${res.correctAnswer}`) : null,
            res.pairResults ? h('ul', null, res.pairResults.map(p => h('li', { class: p.isCorrect ? 'ok' : 'bad' }, `${p.left} — ${p.correctRight}`))) : null,
            res.mastery ? h('div', { class: 'small' }, 'Усвояване: ', masteryBadge(res.mastery), res.nextReview ? ` · следващо повторение: ${formatDate(res.nextReview)}` : '') : null);
          if (res.isCorrect) results.correct++;
          results.answered++;
          nextBtn.hidden = false;
          nextBtn.focus();
        } catch (err) {
          answered = false;
          controls.querySelectorAll('button,input,select').forEach(x => { x.disabled = false; });
          unsure.disabled = false;
          errorToast(err);
        }
      }

      if (q.kind === 'choice') {
        controls.append(h('div', { class: 'options' }, q.options.map(o => h('button', { type: 'button', class: 'btn option-btn', onClick: () => submit({ answer: o }) }, o))));
      } else if (q.kind === 'text') {
        const input = h('input', {
          type: 'text', autocomplete: 'off', autocapitalize: 'off', spellcheck: 'false', 'aria-label': 'Отговор',
          onKeydown: e => { if (e.key === 'Enter' && input.value.trim()) submit({ answer: input.value }); }
        });
        controls.append(h('div', { class: 'row' }, input,
          h('button', { class: 'btn btn-primary', onClick: () => input.value.trim() ? submit({ answer: input.value }) : input.focus() }, 'Провери')));
        setTimeout(() => input.focus(), 0);
      } else if (q.kind === 'matching') {
        const selects = q.lefts.map(l => ({
          id: l.id,
          el: select([{ value: '', label: '– избери –' }, ...[...q.rights].map(r => ({ value: r, label: r }))], '', { 'aria-label': `Превод на ${l.text}` })
        }));
        controls.append(
          h('div', { class: 'matching' }, q.lefts.map((l, i) => h('div', { class: 'match-row' }, h('strong', null, annotate(l.text, lang.id)), selects[i].el))),
          h('button', {
            class: 'btn btn-primary', onClick: () => {
              if (selects.some(s => !s.el.value)) return errorToast(new Error('Избери отговор за всяка дума.'));
              submit({ pairs: selects.map(s => ({ id: s.id, right: s.el.value })) });
            }
          }, 'Провери'));
      } else if (q.kind === 'ordering') {
        const picked = [];
        const pool = h('div', { class: 'tokens' });
        const line = h('div', { class: 'tokens answer-line', 'aria-label': 'Подредено изречение' });
        const paint = () => {
          line.replaceChildren(...picked.map((t, i) => h('button', { type: 'button', class: 'btn token', onClick: () => { picked.splice(i, 1); paint(); } }, t.text)));
          pool.replaceChildren(...q.tokens.map((t, i) => picked.some(p => p.i === i) ? null
            : h('button', { type: 'button', class: 'btn token', onClick: () => { picked.push({ i, text: t }); paint(); } }, t)));
        };
        paint();
        controls.append(line, pool, h('div', { class: 'row' },
          h('button', { class: 'btn', onClick: () => { picked.length = 0; paint(); } }, 'Изчисти'),
          h('button', {
            class: 'btn btn-primary', onClick: () => {
              if (picked.length !== q.tokens.length) return errorToast(new Error('Използвай всички думи.'));
              submit({ answer: picked.map(p => p.text).join(' ') });
            }
          }, 'Провери')));
      }

      box.replaceChildren(
        h('div', { class: 'row between' }, h('span', { class: 'muted' }, `Въпрос ${index + 1} от ${total}`), h('span', { class: 'badge accent' }, EXERCISE_TYPE_LABEL[session.type])),
        progressBar(),
        session.notice && index === 0 ? h('div', { class: 'notice' }, session.notice) : null,
        h('p', { class: 'muted' }, q.instruction),
        h('div', { class: 'prompt' }, q.speakText ? speakButton(q.speakText, undefined, 'Произнеси') : null,
          h('span', { class: 'prompt-text' }, safe ? annotate(q.prompt, lang.id) : q.prompt)),
        q.hint ? h('div', { class: 'small muted' }, `Подсказка: ${q.hint}`) : null,
        controls,
        q.kind === 'matching' ? null : unsureLabel,
        feedback,
        h('div', { class: 'row' }, nextBtn));
    }

    const results = { correct: 0, answered: 0 };

    async function next() {
      index++;
      if (index < total) return showQuestion();
      try {
        const res = await api.post(`/api/exercises/${session.exerciseId}/complete`);
        box.replaceChildren(
          h('h3', null, 'Резултат'),
          h('div', { class: 'big-number' }, `${Math.round(res.percent)}%`),
          h('p', null, `Верни отговори: ${res.correct} от ${res.total}. Отговорени въпроси: ${res.answered}.`),
          h('div', { class: 'row' },
            h('button', { class: 'btn btn-primary', onClick: () => start() }, 'Ново упражнение от същия тип'),
            h('button', { class: 'btn', onClick: () => showSetup() }, 'Към избора на упражнение')));
      } catch (err) { errorToast(err); }
    }

    async function start() {
      try { runSession(await api.post('/api/exercises/generate', {
        languageId: lang.id, type: setup.type, categoryId: setup.categoryId ? Number(setup.categoryId) : null,
        level: setup.level || null, count: setup.count, mode: setup.mode
      })); } catch (err) { errorToast(err); showSetup(); }
    }

    showQuestion();
  }

  await showSetup();
}
