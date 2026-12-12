globalThis.MDPanelLayoutMenu = ({ labels, store, opener, capture, apply, onLockChanged, onVisibilityChanged }) => {
  const element = (tag, text, className) => {
    const node = document.createElement(tag);
    if (text) node.textContent = text;
    if (className) node.className = className;
    return node;
  };
  const backdrop = element('div', '', 'md-layouts-backdrop'); backdrop.hidden = true;
  const dialog = element('section', '', 'md-layouts-dialog');
  dialog.setAttribute('role', 'dialog'); dialog.setAttribute('aria-modal', 'true');
  dialog.setAttribute('aria-labelledby', 'md-layouts-title'); dialog.tabIndex = -1;
  backdrop.appendChild(dialog); document.body.appendChild(backdrop);
  const header = element('header'), title = element('h2', labels.layouts);
  title.id = 'md-layouts-title'; header.appendChild(title);
  const button = (text, action) => {
    const node = element('button', text); node.type = 'button';
    node.addEventListener('click', action); return node;
  };
  const closeButton = button('×', () => close()); closeButton.setAttribute('aria-label', labels.close);
  header.appendChild(closeButton); dialog.appendChild(header);
  const lockLabel = element('label', '', 'md-layouts-lock'), lock = element('input');
  lock.type = 'checkbox'; lockLabel.append(lock, element('span', labels.lockPlacement));
  dialog.append(lockLabel, element('p', labels.lockHint, 'md-layouts-hint'));
  const status = element('p', '', 'md-layouts-status');
  status.setAttribute('role', 'status'); status.setAttribute('aria-live', 'polite');
  const list = element('div', '', 'md-layouts-list');
  dialog.appendChild(list);
  const form = element('form', '', 'md-layouts-form'), nameLabel = element('label', labels.layoutName);
  const name = element('input'); name.id = 'md-layouts-name'; name.maxLength = 40;
  name.autocomplete = 'off'; nameLabel.htmlFor = name.id;
  const save = element('button', labels.saveLayout); save.type = 'submit';
  form.append(nameLabel, name, save); dialog.append(form, status);
  let confirmation = null;
  const run = action => {
    try { action(); }
    catch (error) {
      const errors = { name: labels.layoutNameError, duplicate: labels.layoutDuplicate,
        limit: labels.layoutLimit, storage: labels.layoutStorageError, missing: labels.layoutMissing };
      status.textContent = errors[error.code] || labels.error;
    }
  };
  const announce = (message, layout) => { status.textContent = `${message}: ${layout.name}`; };
  const render = () => {
    const state = store.snapshot(); lock.checked = state.locked; list.replaceChildren();
    if (!state.layouts.length) list.appendChild(element('p', labels.noLayouts, 'md-layouts-hint'));
    for (const layout of state.layouts) {
      const row = element('article', '', 'md-layouts-entry');
      row.appendChild(element('h3', layout.name));
      const actions = element('div', '', 'md-layouts-actions');
      const use = button(labels.useLayout, () => run(() => { apply(layout.placement); close(); }));
      use.setAttribute('aria-label', `${labels.useLayout}: ${layout.name}`);
      actions.appendChild(use);
      const destructive = (kind, text, confirmText, action, done) => {
        const selected = confirmation?.id === layout.id && confirmation.kind === kind;
        const node = button(selected ? confirmText : text, () => run(() => {
          if (confirmation?.id !== layout.id || confirmation.kind !== kind) {
            confirmation = { id: layout.id, kind }; render();
            announce(labels.confirmLayoutChange, layout);
            list.querySelector(`[data-confirm="${kind}"][data-layout-index="${state.layouts.indexOf(layout)}"]`)?.focus();
            return;
          }
          action(); confirmation = null; render(); announce(done, layout);
          closeButton.focus({ preventScroll: true });
        }));
        node.setAttribute('aria-label', `${selected ? confirmText : text}: ${layout.name}`);
        node.dataset.confirm = kind; node.dataset.layoutIndex = state.layouts.indexOf(layout);
        return node;
      };
      actions.appendChild(destructive('replace', labels.updateLayout, labels.confirmUpdate,
        () => store.replace(layout.id, capture()), labels.layoutUpdated));
      actions.appendChild(destructive('remove', labels.removeLayout, labels.confirmRemove,
        () => store.remove(layout.id), labels.layoutRemoved));
      if (confirmation?.id === layout.id) actions.appendChild(button(labels.cancel, () => {
        confirmation = null; render(); status.textContent = ''; closeButton.focus({ preventScroll: true });
      }));
      row.appendChild(actions); list.appendChild(row);
    }
  };
  const close = () => {
    if (backdrop.hidden) return;
    backdrop.hidden = true; confirmation = null;
    onVisibilityChanged(false); opener.focus({ preventScroll: true });
  };
  lock.addEventListener('change', () => run(() => {
    try { store.setLocked(lock.checked); }
    finally { lock.checked = store.snapshot().locked; }
    onLockChanged(); status.textContent = lock.checked ? labels.placementLocked : labels.placementUnlocked;
  }));
  form.addEventListener('submit', event => {
    event.preventDefault(); run(() => {
      const layoutName = name.value.trim(); store.add(layoutName, capture());
      name.value = ''; confirmation = null; render(); announce(labels.layoutSaved, { name: layoutName });
    });
  });
  backdrop.addEventListener('click', event => { if (event.target === backdrop) close(); });
  backdrop.addEventListener('keydown', event => {
    if (event.key === 'Escape') { event.preventDefault(); event.stopPropagation(); close(); }
    if (event.key !== 'Tab') return;
    const focusable = [...dialog.querySelectorAll('button, input')].filter(node => !node.disabled);
    const first = focusable[0], last = focusable.at(-1);
    if (event.shiftKey && (document.activeElement === first || document.activeElement === dialog)) {
      event.preventDefault(); last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault(); first.focus();
    }
  });
  return {
    get isOpen() { return !backdrop.hidden; },
    open() {
      confirmation = null; status.textContent = ''; render(); backdrop.hidden = false;
      onVisibilityChanged(true); closeButton.focus({ preventScroll: true });
    },
  };
};
