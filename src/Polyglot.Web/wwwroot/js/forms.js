import { api } from './api.js';
import { h, openModal, icon, iconBtn, toast, errorToast, download } from './ui.js';

/**
 * Универсален генератор на формуляри.
 * field: { name, label, type: text|textarea|select|number|checkbox|list|datalist, required, options, width: 'full'|'half',
 *          cast: 'int' (за select), help, rows, itemFields (за list), addLabel, placeholder, maxlength, list (за datalist) }
 */
function buildControl(f, value) {
  const id = `f_${f.name}_${Math.random().toString(36).slice(2, 8)}`;
  let input;
  let get;

  switch (f.type) {
    case 'textarea':
      input = h('textarea', { id, rows: f.rows || 3, maxlength: f.maxlength, placeholder: f.placeholder });
      input.value = value ?? '';
      get = () => input.value.trim();
      break;

    case 'select':
      input = h('select', { id }, (f.options || []).map(o => h('option', { value: o.value }, o.label)));
      input.value = value ?? '';
      if (input.value !== String(value ?? '')) input.value = '';
      get = () => {
        if (input.value === '') return null;
        return f.cast === 'int' ? parseInt(input.value, 10) : input.value;
      };
      break;

    case 'number':
      input = h('input', { id, type: 'number', min: f.min, max: f.max, step: f.step || 1 });
      input.value = value ?? '';
      get = () => (input.value === '' ? null : Number(input.value));
      break;

    case 'checkbox':
      input = h('input', { id, type: 'checkbox' });
      input.checked = !!value;
      get = () => input.checked;
      break;

    case 'list': {
      const rowsEl = h('div');
      const rows = [];
      const addRow = (v = {}) => {
        const controls = (f.itemFields || []).map(sub => ({ sub, ...buildControl(sub, v[sub.name]) }));
        const row = h('div', { class: 'list-row' },
          controls.map(c => c.wrapper),
          iconBtn('trash', 'Премахни реда', () => {
            row.remove();
            rows.splice(rows.findIndex(r => r.row === row), 1);
          }, 'danger'));
        rows.push({ row, controls });
        rowsEl.append(row);
      };
      (Array.isArray(value) ? value : []).forEach(addRow);
      input = h('div', { class: 'list-field' }, rowsEl,
        h('button', { type: 'button', class: 'btn btn-sm', onClick: () => addRow() }, icon('plus'), f.addLabel || 'Добави ред'));
      get = () => rows
        .map(r => Object.fromEntries(r.controls.map(c => [c.sub.name, c.get()])))
        .filter(o => Object.values(o).some(v => typeof v === 'string' ? v.length > 0 : v !== null && v !== false));
      break;
    }

    default: // text
      input = h('input', { id, type: 'text', maxlength: f.maxlength, placeholder: f.placeholder, list: f.list });
      input.value = value ?? '';
      get = () => input.value.trim();
  }

  const label = h('span', { class: f.required ? 'req' : '' }, f.label);
  const wrapper = f.type === 'checkbox'
    ? h('label', { class: `field check${f.width === 'half' ? '' : ' full'}`, for: id }, input, label)
    : h('label', { class: `field${f.width === 'half' ? '' : ' full'}`, for: id }, label, input, f.help ? h('small', null, f.help) : null);
  return { wrapper, get, input };
}

export function openForm({ title, fields, values = {}, submitLabel = 'Запази', wide = false, onSubmit, extra }) {
  const errorBox = h('div', { class: 'form-error', hidden: true, role: 'alert' });
  const controls = fields.filter(f => !f.hidden).map(f => ({ f, ...buildControl(f, values[f.name]) }));
  let modal;

  const submitBtn = h('button', { type: 'submit', class: 'btn btn-primary' }, submitLabel);
  const form = h('form', { novalidate: true },
    errorBox,
    extra || null,
    h('div', { class: 'form-grid' }, controls.map(c => c.wrapper)),
    h('div', { class: 'modal-foot', style: 'padding:14px 0 0;border:0;margin-top:8px' },
      h('button', { type: 'button', class: 'btn', onClick: () => modal.close() }, 'Отказ'),
      submitBtn));

  form.addEventListener('submit', async e => {
    e.preventDefault();
    errorBox.hidden = true;
    const result = {};
    for (const { f, get } of controls) {
      const v = get();
      if (f.required && (v === null || v === '' || (Array.isArray(v) && v.length === 0))) {
        errorBox.textContent = `Полето „${f.label}“ е задължително.`;
        errorBox.hidden = false;
        return;
      }
      result[f.name] = v;
    }
    submitBtn.disabled = true;
    try {
      await onSubmit(result);
      modal.close();
    } catch (err) {
      errorBox.textContent = err.message || 'Възникна грешка.';
      errorBox.hidden = false;
      submitBtn.disabled = false;
    }
  });

  modal = openModal({ title, content: form, wide });
  return modal;
}

/** Диалог за импорт на CSV: първо валидация (dryRun), показване на грешките и едва след това записване. */
export function openImportDialog({ title, endpoint, params = {}, templateUrl, hint, onDone }) {
  const fileInput = h('input', { type: 'file', accept: '.csv,text/csv,text/plain' });
  const result = h('div', { class: 'stack' });
  const actions = h('div', { class: 'modal-foot', style: 'padding:12px 0 0;border:0' });
  let modal;
  let file = null;

  const checkBtn = h('button', { type: 'button', class: 'btn btn-primary', disabled: true }, 'Провери файла');
  const closeBtn = h('button', { type: 'button', class: 'btn', onClick: () => modal.close() }, 'Затвори');

  const renderResult = r => {
    result.replaceChildren();
    result.append(h('div', { class: `notice${r.errors.length ? ' warn' : ' ok'}` },
      `Редове във файла: ${r.totalRows}. Валидни: ${r.validRows}. С грешки: ${r.errors.length}.`));
    if (r.errors.length) {
      result.append(h('div', { class: 'table-wrap', style: 'max-height:220px;overflow:auto' },
        h('table', null,
          h('thead', null, h('tr', null, h('th', null, 'Ред'), h('th', null, 'Грешка'))),
          h('tbody', null, r.errors.map(e => h('tr', null, h('td', null, e.line), h('td', null, e.message)))))));
    }
    if (r.preview.length) {
      const cols = Object.keys(r.preview[0]);
      result.append(h('h3', null, 'Преглед на валидните редове'),
        h('div', { class: 'table-wrap' }, h('table', null,
          h('thead', null, h('tr', null, cols.map(c => h('th', null, c)))),
          h('tbody', null, r.preview.map(row => h('tr', null, cols.map(c => h('td', null, row[c] ?? ''))))))));
    }
    actions.replaceChildren(closeBtn);
    if (r.validRows > 0) {
      const label = r.errors.length ? `Импортирай само валидните (${r.validRows})` : `Импортирай (${r.validRows})`;
      actions.append(h('button', {
        type: 'button', class: 'btn btn-primary', onClick: async e => {
          e.target.disabled = true;
          try {
            const res = await api.upload(endpoint, file, { ...params, dryRun: false, skipInvalid: r.errors.length > 0 });
            toast(`Импортирани редове: ${res.importedRows}.`, 'success');
            modal.close();
            onDone?.(res);
          } catch (err) {
            errorToast(err);
            e.target.disabled = false;
          }
        }
      }, label));
    }
  };

  fileInput.addEventListener('change', () => {
    file = fileInput.files[0] || null;
    checkBtn.disabled = !file;
    result.replaceChildren();
  });
  checkBtn.addEventListener('click', async () => {
    checkBtn.disabled = true;
    try {
      renderResult(await api.upload(endpoint, file, { ...params, dryRun: true }));
    } catch (err) {
      result.replaceChildren(h('div', { class: 'notice bad' }, err.message));
    }
    checkBtn.disabled = false;
  });
  actions.append(closeBtn);

  const content = h('div', { class: 'stack' },
    hint ? h('p', { class: 'muted small' }, hint) : null,
    templateUrl ? h('button', { type: 'button', class: 'btn btn-sm', onClick: () => download(templateUrl) }, icon('download'), 'Изтегли шаблон (CSV)') : null,
    h('div', { class: 'row' }, fileInput, checkBtn),
    result,
    actions);
  modal = openModal({ title, content, wide: true });
  return modal;
}
