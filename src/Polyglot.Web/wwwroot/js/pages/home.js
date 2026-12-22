import { api } from '../api.js';
import * as store from '../store.js';
import { h, statCard, empty } from '../ui.js';
import { MODULES } from '../consts.js';
import { pageHead, langBadge } from './common.js';

export async function render(view) {
  const lang = store.activeLanguage();
  if (!lang) {
    view.append(h('div', { class: 'card' }, empty(
      'Добре дошъл в Polyglot',
      'Започни, като добавиш език, който изучаваш. Цялото съдържание (думи, азбуки, граматика) е твое и се пази в локалната SQL Server база.',
      h('a', { class: 'btn btn-primary', href: '#/languages' }, 'Добави език'))));
    return;
  }

  const [overview, today] = await Promise.all([
    api.get('/api/progress/overview', { languageId: lang.id }),
    api.get('/api/review/today', { languageId: lang.id })
  ]);

  const due = today.totalDue;
  view.append(
    pageHead(`${lang.name}${lang.nativeName ? ` – ${lang.nativeName}` : ''}`, null, langBadge(lang)),
    h('div', { class: 'grid grid-cards' },
      statCard('Думи в речника', overview.totalWords),
      statCard('Научени думи', overview.learnedWords, 'маркирани от теб'),
      statCard('Усвоени по резултати', overview.masteredWords),
      statCard('Думи за повторение', overview.wordsToReview),
      statCard('Граматически теми', overview.grammarTopics),
      statCard('Завършени упражнения', overview.exercisesCompleted),
      statCard('Средна успеваемост', `${overview.averageSuccess}%`)),
    h('div', { class: 'card card-accent', style: 'margin-top:16px' },
      h('div', { class: 'spread' },
        h('div', null,
          h('h3', null, 'Повторение за днес'),
          h('p', { class: 'muted', style: 'margin:4px 0 0' },
            due || today.totalNew
              ? `Просрочени/за днес: ${due}. Нови материали: ${today.totalNew}. Дневен лимит: ${today.dailyLimit}.`
              : 'Няма материал за повторение. Добави думи в речника или граматични теми.')),
        h('a', { class: 'btn btn-primary', href: '#/review' }, 'Към повторението'))),
    h('h3', { style: 'margin:22px 0 10px' }, 'Модули'),
    h('div', { class: 'grid grid-cards' },
      MODULES.filter(m => !['home', 'settings'].includes(m.path)).map(m =>
        h('a', { class: 'card', href: `#/${m.path}`, style: `border-top:3px solid ${m.color};text-decoration:none;color:inherit` },
          h('strong', null, m.title)))));
}
