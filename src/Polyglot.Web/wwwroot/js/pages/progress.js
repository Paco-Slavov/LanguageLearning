import { api } from '../api.js';
import * as store from '../store.js';
import { h, errorToast, empty, statCard, select, formatDate } from '../ui.js';
import { pageHead } from './common.js';

export async function render(view) {
  const state = { languageId: store.state.activeId ? String(store.state.activeId) : '' };
  const body = h('div');

  const filter = () => select([{ value: '', label: 'Всички езици' }, ...store.state.languages.map(l => ({ value: l.id, label: l.name }))], state.languageId, {
    'aria-label': 'Език', onChange: e => { state.languageId = e.target.value; load(); }
  });

  view.append(pageHead('Моят прогрес', 'Статистика само от реалните ти отговори и оценки.', filter()), body);

  async function load() {
    const lid = state.languageId || undefined;
    let overview, languages, hardest, daily;
    try {
      [overview, languages, hardest, daily] = await Promise.all([
        api.get('/api/progress/overview', { languageId: lid }),
        api.get('/api/progress/languages'),
        api.get('/api/progress/hardest-words', { languageId: lid, take: 10 }),
        api.get('/api/progress/daily', { languageId: lid, days: 30 })
      ]);
    } catch (err) { return errorToast(err); }

    const max = Math.max(1, ...daily.map(d => d.answers));
    const total = daily.reduce((s, d) => s + d.answers, 0);

    body.replaceChildren(
      h('div', { class: 'grid cols-4' },
        statCard('Думи в речника', overview.totalWords),
        statCard('Научени думи', overview.learnedWords, 'отбелязани или усвоени'),
        statCard('Овладени думи', overview.masteredWords),
        statCard('За повторение', overview.wordsToReview),
        statCard('Граматични теми', `${overview.grammarTopicsLearned} / ${overview.grammarTopics}`, 'усвоени'),
        statCard('Завършени упражнения', overview.exercisesCompleted),
        statCard('Среден успех', overview.exercisesCompleted ? `${Math.round(overview.averageSuccess)}%` : '–')),

      h('div', { class: 'card' }, h('h3', null, 'Активност през последните 30 дни'),
        total ? h('div', { class: 'bars', role: 'img', 'aria-label': `Отговори по дни, общо ${total}` },
          daily.map(d => h('div', { class: 'bar-col', title: `${formatDate(d.date)}: ${d.answers} отговора, ${d.correct} верни` },
            h('div', { class: 'bar', style: `height:${Math.round(d.answers / max * 100)}%` },
              h('div', { class: 'bar-ok', style: `height:${d.answers ? Math.round(d.correct / d.answers * 100) : 0}%` })),
            h('small', null, new Date(d.date).getDate()))))
          : empty('Още няма активност', 'Отговорите в упражненията и оценките в повторението ще се покажат тук.')),

      h('div', { class: 'card' }, h('h3', null, 'Прогрес по езици'),
        languages.length ? h('div', { class: 'table-wrap' }, h('table', null,
          h('thead', null, h('tr', null, ['Език', 'Думи', 'Научени', 'Овладени', 'Граматика', 'Упражнения', 'Среден успех'].map(t => h('th', null, t)))),
          h('tbody', null, languages.map(l => h('tr', null,
            h('td', null, l.languageName), h('td', null, l.words), h('td', null, l.learnedWords), h('td', null, l.masteredWords),
            h('td', null, `${l.grammarTopicsLearned} / ${l.grammarTopics}`), h('td', null, l.exercisesCompleted),
            h('td', null, l.exercisesCompleted ? `${Math.round(l.averageSuccess)}%` : '–'))))))
          : empty('Няма езици', null)),

      h('div', { class: 'card' }, h('h3', null, 'Най-трудни думи'),
        hardest.length ? h('div', { class: 'table-wrap' }, h('table', null,
          h('thead', null, h('tr', null, ['Дума', 'Превод', 'Верни', 'Грешни', 'Трудност'].map(t => h('th', null, t)))),
          h('tbody', null, hardest.map(w => h('tr', null,
            h('td', null, w.word), h('td', null, w.translation || '–'), h('td', null, w.correctCount), h('td', null, w.wrongCount),
            h('td', null, `${Math.round(w.difficultyScore)} / 100`))))))
          : empty('Няма данни', 'Трудните думи се определят по реалните ти грешки.')));
  }

  await load();
}
