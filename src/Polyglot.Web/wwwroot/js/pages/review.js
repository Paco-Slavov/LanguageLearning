import { api } from '../api.js';
import { h, errorToast, empty, formatDate, formatInterval, masteryBadge } from '../ui.js';
import { speakButton } from '../speech.js';
import { RATINGS } from '../consts.js';
import { needLanguage, pageHead } from './common.js';
import { topicBody } from './grammar.js';
import { pronounDetail } from './pronouns.js';
import { structureBody } from './structures.js';

const TYPE_LABEL = { Word: 'Дума', Grammar: 'Граматика', Pronoun: 'Местоимение', SentenceStructure: 'Структура на изречение' };

export async function render(view) {
  const lang = await needLanguage(view);
  if (!lang) return;

  const root = h('div');
  view.append(pageHead('Повторение', `Интервално повторение за ${lang.name}: само материал, който вече е планиран или още не е започван.`), root);

  async function showToday() {
    let today;
    try { today = await api.get('/api/review/today', { languageId: lang.id }); }
    catch (err) { return errorToast(err); }

    const queue = [...today.words, ...today.grammar, ...today.pronouns, ...today.sentences];
    const group = (title, items) => items.length ? h('div', { class: 'card' }, h('h3', null, title),
      h('ul', { class: 'plain-list' }, items.map(i => h('li', null,
        h('strong', null, i.title), i.subtitle ? h('span', { class: 'muted' }, ` · ${i.subtitle}`) : null, ' ',
        i.isNew ? h('span', { class: 'badge' }, 'Нов') : masteryBadge(i.mastery),
        i.nextReview ? h('span', { class: 'small muted' }, ` · планирано: ${formatDate(i.nextReview)}`) : null)))) : null;

    root.replaceChildren(
      h('div', { class: 'card card-accent' },
        h('div', { class: 'row between' },
          h('div', null,
            h('h3', null, queue.length ? `За повторение днес: ${queue.length}` : 'Няма материал за повторение'),
            h('p', { class: 'muted' }, `Просрочени: ${today.totalDue} · нови: ${today.totalNew} · дневен лимит: ${today.dailyLimit}`)),
          queue.length ? h('button', { class: 'btn btn-primary', onClick: () => runSession(queue) }, 'Започни повторението') : null),
        !queue.length ? h('p', { class: 'muted' }, 'Няма просрочени елементи. Добави съдържание или го упражни в „Упражнения“, за да се планират повторения. Нови елементи не се обявяват за научени само защото са показани.') : null),
      group('Думи', today.words), group('Граматика', today.grammar), group('Местоимения', today.pronouns), group('Структури на изречения', today.sentences));
  }

  function runSession(queue) {
    let i = 0;
    const stats = { done: 0, again: 0 };
    const box = h('div', { class: 'card review-card' });
    root.replaceChildren(box);

    async function rateItem(item, rating, wasCorrect) {
      try {
        const res = await api.post('/api/review/rate', { itemType: item.itemType, itemId: item.itemId, rating, wasCorrect });
        stats.done++;
        if (res.appliedRating === 'Again') stats.again++;
        return res;
      } catch (err) { errorToast(err); return null; }
    }

    function ratingButtons(item, allowed, wasCorrect, onDone) {
      return h('div', { class: 'ratings' }, RATINGS.filter(r => allowed.includes(r.value)).map(r => h('button', {
        class: `btn rating-btn rating-${r.value.toLowerCase()}`,
        onClick: async e => {
          const btns = e.target.closest('.ratings').querySelectorAll('button');
          btns.forEach(b => { b.disabled = true; });
          const res = await rateItem(item, r.value, wasCorrect);
          if (!res) return btns.forEach(b => { b.disabled = false; });
          onDone(res);
        }
      }, h('span', null, r.label), h('small', null, r.hint))));
    }

    const header = () => h('div', null,
      h('div', { class: 'row between' }, h('span', { class: 'muted' }, `Елемент ${i + 1} от ${queue.length}`),
        h('span', { class: 'badge accent' }, TYPE_LABEL[queue[i].itemType] || queue[i].itemType)),
      h('div', { class: 'progressbar' }, h('div', { style: `width:${Math.round(i / queue.length * 100)}%` })));

    function afterRate(res, container) {
      container.replaceChildren(
        h('p', null, `Следващо повторение след ${formatInterval(res.intervalDays)} (${formatDate(res.nextReview, true)}). `, masteryBadge(res.mastery)),
        h('button', { class: 'btn btn-primary', onClick: next }, i + 1 < queue.length ? 'Следващ' : 'Край'));
    }

    async function showWord(item) {
      let prompt;
      try { prompt = await api.get(`/api/review/words/${item.itemId}/prompt`); }
      catch (err) { errorToast(err); return showToday(); }
      const area = h('div', { class: 'stack' });
      const input = h('input', {
        type: 'text', autocomplete: 'off', 'aria-label': 'Превод', placeholder: 'Напиши превода...',
        onKeydown: e => { if (e.key === 'Enter') check(); }
      });
      const checkBtn = h('button', { class: 'btn btn-primary', onClick: check }, 'Провери');
      async function check() {
        if (!input.value.trim()) return input.focus();
        input.disabled = true; checkBtn.disabled = true;
        try {
          const res = await api.post('/api/review/words/check', { wordId: item.itemId, answer: input.value });
          const done = h('div', { class: 'stack' });
          area.replaceChildren(
            h('div', { class: `feedback ${res.isCorrect ? 'ok' : 'bad'}` },
              h('strong', null, res.isCorrect ? 'Правилно.' : 'Неправилно.'),
              h('div', null, `Верен превод: ${res.correctAnswer}`)),
            h('p', { class: 'muted small' }, res.isCorrect ? 'Оцени колко лесно си се сетил.' : 'При грешен отговор оценката е „Отново“.'),
            done);
          done.append(ratingButtons(item, res.isCorrect ? ['Again', 'Hard', 'Good', 'Easy'] : ['Again'], res.isCorrect, r => afterRate(r, done)));
        } catch (err) { errorToast(err); input.disabled = false; checkBtn.disabled = false; }
      }
      area.append(h('div', { class: 'row' }, input, checkBtn));
      box.replaceChildren(header(),
        h('div', { class: 'prompt big' }, speakButton(prompt.word, undefined, 'Произнеси думата'), h('span', null, prompt.word)),
        h('div', { class: 'muted small' }, [prompt.pronunciation, prompt.partOfSpeech].filter(Boolean).join(' · ')),
        area);
      setTimeout(() => input.focus(), 0);
    }

    async function showOther(item) {
      const urls = { Grammar: `/api/grammar/topics/${item.itemId}`, Pronoun: `/api/pronouns/${item.itemId}`, SentenceStructure: `/api/sentencestructures/${item.itemId}` };
      const area = h('div', { class: 'stack' });
      box.replaceChildren(header(), h('h3', null, item.title), item.subtitle ? h('div', { class: 'muted' }, item.subtitle) : null,
        h('p', { class: 'muted' }, 'Опитай се първо да си припомниш правилото, примерите и формите. После покажи съдържанието и се оцени честно.'),
        area);
      area.append(h('button', {
        class: 'btn btn-primary', onClick: async e => {
          e.target.disabled = true;
          try {
            const data = await api.get(urls[item.itemType]);
            const content = item.itemType === 'Grammar' ? topicBody(data, lang.id)
              : item.itemType === 'Pronoun' ? pronounDetail(data, lang.id) : structureBody(data, lang.id);
            const done = h('div', { class: 'stack' });
            area.replaceChildren(content, h('p', { class: 'muted small' }, 'Колко добре го знаеше?'), done);
            done.append(ratingButtons(item, ['Again', 'Hard', 'Good', 'Easy'], undefined, r => afterRate(r, done)));
          } catch (err) { errorToast(err); e.target.disabled = false; }
        }
      }, 'Покажи съдържанието'));
    }

    function next() {
      i++;
      if (i < queue.length) return show();
      box.replaceChildren(
        h('h3', null, 'Повторението приключи'),
        h('p', null, `Оценени елементи: ${stats.done}. От тях за повторно учене: ${stats.again}.`),
        h('button', { class: 'btn btn-primary', onClick: showToday }, 'Обратно към прегледа'));
    }

    function show() {
      const item = queue[i];
      if (item.itemType === 'Word') showWord(item); else showOther(item);
    }
    show();
  }

  await showToday();
}
