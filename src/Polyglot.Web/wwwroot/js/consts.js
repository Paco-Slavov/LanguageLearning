export const LEVELS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
export const LEVEL_OPTIONS = LEVELS.map(l => ({ value: l, label: l }));

export const TRANSLATION_LANGS = [
  { value: 'Bulgarian', label: 'Български' },
  { value: 'English', label: 'Английски' }
];

export const PRONOUN_CATEGORIES = [
  { value: 'Personal', label: 'Лични' },
  { value: 'Possessive', label: 'Притежателни' },
  { value: 'Reflexive', label: 'Възвратни' },
  { value: 'Demonstrative', label: 'Показателни' },
  { value: 'Interrogative', label: 'Въпросителни' },
  { value: 'Relative', label: 'Относителни' },
  { value: 'Indefinite', label: 'Неопределителни' },
  { value: 'Negative', label: 'Отрицателни' }
];

export const SENTENCE_TYPES = [
  { value: 'Positive', label: 'Положително' },
  { value: 'Negative', label: 'Отрицателно' },
  { value: 'Interrogative', label: 'Въпросително' },
  { value: 'Complex', label: 'Сложно' },
  { value: 'Other', label: 'Друго' }
];

export const EXERCISE_TYPES = [
  { value: 'MultipleChoice', label: 'Избор на правилен превод', desc: 'Избери верния превод на дума.' },
  { value: 'TranslationWriting', label: 'Писмен превод', desc: 'Напиши превода на думата.' },
  { value: 'ReverseTranslation', label: 'Превод към изучавания език', desc: 'От превода към думата на изучавания език.' },
  { value: 'WordMatching', label: 'Свързване на думи', desc: 'Свържи думите с преводите им.' },
  { value: 'FillInBlanks', label: 'Попълване на липсващи думи', desc: 'Попълни пропуска в примерно изречение.' },
  { value: 'AlphabetPractice', label: 'Упражнения с букви', desc: 'Имена, букви и произношение.' },
  { value: 'GrammarExercise', label: 'Граматически упражнения', desc: 'Въпроси по твоите граматически примери.' },
  { value: 'PronounExercise', label: 'Упражнения с местоимения', desc: 'Форми, преводи и попълване.' },
  { value: 'SentenceConstruction', label: 'Изграждане на изречения', desc: 'Подреди разбърканите думи.' }
];
export const EXERCISE_TYPE_LABEL = Object.fromEntries(EXERCISE_TYPES.map(t => [t.value, t.label]));

export const EXERCISE_MODES = [
  { value: 'Mixed', label: 'Смесен материал' },
  { value: 'New', label: 'Само нов материал' },
  { value: 'Review', label: 'Материал за повторение' }
];
export const EXERCISE_MODE_LABEL = Object.fromEntries(EXERCISE_MODES.map(m => [m.value, m.label]));

export const MASTERY_LABEL = {
  New: 'Нов', Learning: 'Учи се', Familiar: 'Познат', Known: 'Усвоен', Mastered: 'Овладян'
};
export const MASTERY_CLASS = { New: '', Learning: 'warn', Familiar: 'accent', Known: 'ok', Mastered: 'ok' };

export const RATINGS = [
  { value: 'Again', label: 'Отново', hint: 'Не го знаех' },
  { value: 'Hard', label: 'Трудно', hint: 'С усилие' },
  { value: 'Good', label: 'Добре', hint: 'Знаех го' },
  { value: 'Easy', label: 'Лесно', hint: 'Без колебание' }
];

export const PARTS_OF_SPEECH = [
  'съществително', 'глагол', 'прилагателно', 'наречие', 'местоимение', 'предлог', 'съюз',
  'числително', 'междуметие', 'частица', 'фраза'
];

export const LANGUAGE_CODES = [
  'en-US', 'en-GB', 'es-ES', 'es-MX', 'de-DE', 'fr-FR', 'it-IT', 'ru-RU', 'pt-PT', 'pt-BR', 'nl-NL', 'pl-PL',
  'cs-CZ', 'tr-TR', 'el-GR', 'sv-SE', 'ro-RO', 'uk-UA', 'ja-JP', 'zh-CN', 'ko-KR', 'ar-SA'
];

export const MODULES = [
  { path: 'home', title: 'Начало', color: '#4f6ef7' },
  { path: 'languages', title: 'Моите езици', color: '#0e9aa0' },
  { path: 'alphabets', title: 'Азбуки', color: '#d1700f' },
  { path: 'vocabulary', title: 'Моят речник', color: '#2f6fe4' },
  { path: 'grammar', title: 'Граматика', color: '#8a4fd6' },
  { path: 'pronouns', title: 'Местоимения', color: '#10a07a' },
  { path: 'structures', title: 'Структура на изреченията', color: '#c0407f' },
  { path: 'exercises', title: 'Упражнения', color: '#d9503f' },
  { path: 'review', title: 'Повторение', color: '#b8860b' },
  { path: 'progress', title: 'Моят прогрес', color: '#5a67d8' },
  { path: 'settings', title: 'Настройки', color: '#6b7a90' }
];
