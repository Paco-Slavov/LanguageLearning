// Централен модул за произношение (Web Speech API – window.speechSynthesis).
// Не симулира аудио: ако няма подходящ глас, показва съобщение.

import * as store from './store.js';
import { h, icon, toast } from './ui.js';

const synth = typeof window !== 'undefined' ? window.speechSynthesis : undefined;
export const supported = !!synth && typeof window.SpeechSynthesisUtterance === 'function';

let voices = [];
function loadVoices() {
  if (supported) voices = synth.getVoices();
}
if (supported) {
  loadVoices();
  synth.addEventListener?.('voiceschanged', loadVoices);
}

const norm = l => (l || '').toLowerCase().replace('_', '-');

/** Всички налични гласове за езиковия код (първо точно съвпадение, после същият език). */
export function voicesFor(langCode) {
  if (!supported) return [];
  if (!voices.length) loadVoices();
  const lc = norm(langCode);
  const primary = lc.split('-')[0];
  const exact = voices.filter(v => norm(v.lang) === lc);
  const same = voices.filter(v => norm(v.lang).split('-')[0] === primary && !exact.includes(v));
  return [...exact, ...same];
}

function savedVoiceUri(langCode) {
  try {
    const map = JSON.parse(store.state.settings?.voicePreferencesJson || '{}');
    return map[langCode] || null;
  } catch {
    return null;
  }
}

export function pickVoice(langCode) {
  const list = voicesFor(langCode);
  const saved = savedVoiceUri(langCode);
  return list.find(v => v.voiceURI === saved) || list[0] || null;
}

export function hasVoice(langCode) {
  return supported && !!pickVoice(langCode);
}

export function describeSupport(langCode) {
  if (!supported) return 'Браузърът не поддържа синтез на реч.';
  const n = voicesFor(langCode).length;
  return n ? `Налични гласове: ${n}` : `Няма наличен глас за ${langCode}.`;
}

export function speak(text, langCode) {
  if (!text || !String(text).trim()) return false;
  if (!supported) {
    toast('Браузърът не поддържа синтез на реч (Speech Synthesis).', 'error');
    return false;
  }
  const code = langCode || store.activeLanguage()?.code || 'en-US';
  const voice = pickVoice(code);
  if (!voice) {
    toast(`Няма наличен глас за езика ${code}. Инсталирайте глас в операционната система или браузъра.`, 'error', 7000);
    return false;
  }
  synth.cancel();
  const u = new window.SpeechSynthesisUtterance(String(text));
  u.voice = voice;
  u.lang = voice.lang;
  u.rate = store.state.settings?.speechRate || 1;
  synth.speak(u);
  return true;
}

export function stop() {
  if (supported) synth.cancel();
}

/** Бутон за произнасяне. langCode по подразбиране е кодът на активния език. */
export function speakButton(text, langCode, title = 'Произнеси') {
  const btn = h('button', {
    type: 'button',
    class: 'icon-btn speak-btn',
    title,
    'aria-label': title,
    onClick: e => {
      e.stopPropagation();
      speak(text, langCode);
    }
  }, icon('speaker'));
  return btn;
}
