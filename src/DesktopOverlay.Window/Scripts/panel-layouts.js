// Store only panel geometry here. Web-client credentials stay in its existing profile.
globalThis.MDPanelLayouts = (() => {
  const key = 'desktop-overlay-layouts-v1', limit = 20;
  const clamp = value => Math.max(0, Math.min(1, value));
  const copy = value => JSON.parse(JSON.stringify(value));
  const validPlacement = value => value && ['x', 'y', 'scale'].every(field => Number.isFinite(value[field]))
    && value.x >= 0 && value.x <= 1 && value.y >= 0 && value.y <= 1 && value.scale >= .001 && value.scale <= 3;
  const fail = code => { const error = new Error(code); error.code = code; throw error; };
  return {
    limit,
    capture(rect, width, height, scale) {
      if (![rect.left, rect.top, rect.width, rect.height, width, height, scale].every(Number.isFinite)
        || width <= 0 || height <= 0 || scale < .001 || scale > 3) fail('placement');
      return {
        x: clamp((rect.left - 4) / Math.max(1, width - 8 - rect.width)),
        y: clamp((rect.top - 4) / Math.max(1, height - 8 - rect.height)), scale,
      };
    },
    resolve(placement, rect, width, height) {
      if (!validPlacement(placement)) fail('placement');
      return {
        left: 4 + Math.max(0, width - 8 - rect.width) * placement.x,
        top: 4 + Math.max(0, height - 8 - rect.height) * placement.y,
      };
    },
    createStore(storage, newId = () => `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`) {
      let state = { version: 1, locked: false, layouts: [] };
      try {
        const text = storage.getItem(key);
        const parsed = text?.length <= 65536 ? JSON.parse(text) : null;
        if (parsed?.version === 1 && Array.isArray(parsed.layouts)) {
          const ids = new Set(), names = new Set();
          state.locked = parsed.locked === true;
          state.layouts = parsed.layouts.slice(0, limit).filter(layout => {
            if (!layout || typeof layout.id !== 'string' || layout.id.length > 100 || !layout.id
              || typeof layout.name !== 'string' || !layout.name.trim() || layout.name.length > 40
              || !validPlacement(layout.placement)) return false;
            const name = layout.name.trim().toLowerCase();
            if (ids.has(layout.id) || names.has(name)) return false;
            ids.add(layout.id); names.add(name); return true;
          }).map(layout => ({ id: layout.id, name: layout.name.trim(), placement: copy(layout.placement) }));
        }
      } catch { /* An unreadable profile must still allow the panel to open. */ }
      const commit = next => {
        try { storage.setItem(key, JSON.stringify(next)); }
        catch { fail('storage'); }
        state = next; return copy(state);
      };
      const requireLayout = id => {
        const index = state.layouts.findIndex(layout => layout.id === id);
        if (index < 0) fail('missing');
        return index;
      };
      return {
        snapshot: () => copy(state),
        setLocked: locked => commit({ ...state, locked: locked === true }),
        add(name, placement) {
          name = typeof name === 'string' ? name.trim() : '';
          if (!name || name.length > 40) fail('name');
          if (!validPlacement(placement)) fail('placement');
          if (state.layouts.some(layout => layout.name.toLowerCase() === name.toLowerCase())) fail('duplicate');
          if (state.layouts.length >= limit) fail('limit');
          return commit({ ...state, layouts: [...state.layouts, { id: newId(), name, placement: copy(placement) }] });
        },
        replace(id, placement) {
          const index = requireLayout(id);
          if (!validPlacement(placement)) fail('placement');
          const next = copy(state); next.layouts[index].placement = copy(placement); return commit(next);
        },
        remove(id) {
          requireLayout(id);
          return commit({ ...state, layouts: state.layouts.filter(layout => layout.id !== id) });
        },
      };
    },
  };
})();
if (typeof module !== 'undefined') module.exports = globalThis.MDPanelLayouts;
