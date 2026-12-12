// Keep the native canvas on the monitor; move the occupied widget block inside it.
if (window.top === window && window.location.origin === 'http://127.0.0.1:8193') {
  const css = `
    html, body, #app, .wc-root, .wc-deck, .deck-grid {
      background-color: transparent !important; background-image: none !important;
    }
    html, body { overflow: hidden !important; }
    .deck-grid-cell { opacity: 0 !important; pointer-events: none !important; }
    .deck-grid {
      translate: var(--md-panel-x, 0px) var(--md-panel-y, 0px) !important;
      scale: var(--md-panel-scale, 1) !important; transform-origin: 0 0 !important;
      will-change: translate, scale;
    }
    .md-proto-control {
      position: fixed; z-index: 2147483647; display: grid; place-items: center;
      box-sizing: border-box; border: 0; border-radius: 9px; padding: 0;
      color: white; background: rgba(25,25,25,.72); font: 600 16px/1 system-ui,sans-serif;
      touch-action: none; user-select: none; -webkit-user-select: none;
      width: 44px; height: 44px; cursor: pointer;
      will-change: transform;
    }
    .md-proto-control, .wc-client-settings-trigger {
      opacity: 0 !important; transition: opacity 140ms ease !important;
    }
    html.md-proto-controls-visible .md-proto-control,
    html.md-proto-controls-visible .wc-client-settings-trigger,
    .md-proto-control:focus-visible, .wc-client-settings-trigger:focus-visible {
      opacity: 1 !important;
    }
    .md-proto-control:focus-visible { outline: 2px solid white; }
    .md-proto-move { top: 8px; left: calc(50% - 70px); width: 140px; cursor: move; }
    .md-proto-close { top: 8px; right: 8px; }
    .md-proto-resize { bottom: 8px; right: 8px; cursor: nwse-resize; }
    .md-proto-locked .md-proto-move { cursor: default; }
    .md-proto-locked .md-proto-resize { display: none !important; }
    .md-layouts-backdrop {
      position: fixed; inset: 0; z-index: 2147483647; display: grid; place-items: center;
      padding: 12px; box-sizing: border-box; background: rgba(0,0,0,.22);
    }
    .md-layouts-backdrop[hidden] { display: none; }
    .md-layouts-dialog {
      width: min(420px, 100%); max-height: calc(100dvh - 24px); overflow-y: auto;
      box-sizing: border-box; padding: 18px; border-radius: 14px;
      color: #f5f7fa; background: #18232f; box-shadow: 0 8px 32px #0008;
      font: 16px/1.4 system-ui,sans-serif; touch-action: pan-y; color-scheme: dark;
    }
    .md-layouts-dialog header, .md-layouts-actions { display: flex; gap: 8px; align-items: center; }
    .md-layouts-dialog header { justify-content: space-between; }
    .md-layouts-dialog h2 { margin: 0; font-size: 21px; }
    .md-layouts-dialog h3 { margin: 0 0 8px; font-size: 17px; overflow-wrap: anywhere; }
    .md-layouts-dialog button, .md-layouts-dialog input {
      box-sizing: border-box; min-height: 44px; font: inherit; border-radius: 8px;
      border: 1px solid #718096; color: inherit; background: #293b50;
    }
    .md-layouts-dialog button { padding: 8px 12px; cursor: pointer; touch-action: manipulation; }
    .md-layouts-dialog header button { min-width: 44px; font-size: 24px; }
    .md-layouts-dialog :focus-visible { outline: 3px solid #73c6ff; outline-offset: 2px; }
    .md-layouts-lock { display: flex; align-items: center; gap: 12px; min-height: 52px; margin-top: 12px; }
    .md-layouts-lock input { width: 24px; min-height: 24px; height: 24px; }
    .md-layouts-hint { margin: 4px 0 16px; color: #c0ccd9; font-size: 14px; }
    .md-layouts-entry { margin: 12px 0; padding: 12px; border: 1px solid #52657a; border-radius: 10px; }
    .md-layouts-actions { flex-wrap: wrap; }
    .md-layouts-form { display: grid; gap: 8px; margin-top: 18px; }
    .md-layouts-form input { width: 100%; padding: 8px 10px; background: #101b27; }
    .md-layouts-status { min-height: 22px; margin: 12px 0 0; font-size: 14px; overflow-wrap: anywhere; }
    .wc-client-settings-trigger {
      top: var(--md-settings-top, 60px) !important;
      left: var(--md-settings-left, auto) !important; right: 8px !important;
    }
  `;
  const injectStyle = () => {
    if (!document.documentElement || document.getElementById('md-proto-style')) return false;
    const style = document.createElement('style');
    style.id = 'md-proto-style'; style.textContent = css;
    document.documentElement.appendChild(style); return true;
  };
  if (!injectStyle()) {
    const observer = new MutationObserver(() => { if (injectStyle()) observer.disconnect(); });
    observer.observe(document, { childList: true });
  }
  document.addEventListener('DOMContentLoaded', () => {
    const tauri = window.__TAURI__;
    if (!tauri?.window || !document.body) return;
    const win = tauri.window.getCurrentWindow();
    const labels = window.DesktopOverlayLabels;
    const geometry = globalThis.MDPanelGeometry;
    const layouts = globalThis.MDPanelLayouts;
    const layoutStore = layouts.createStore({
      getItem: key => localStorage.getItem(key), setItem: (key, value) => localStorage.setItem(key, value),
    });
    let locked = layoutStore.snapshot().locked;
    const storageKey = 'macrodeck-transparent-prototype-placement-v2';
    const position = { x: 0, y: 0, scale: 1 };
    let saved = null;
    try {
      const value = JSON.parse(localStorage.getItem(storageKey));
      if (value && [value.left, value.top, value.scale].every(Number.isFinite)) {
        saved = value; position.scale = Math.max(.15, Math.min(3, value.scale));
      }
    } catch { /* A blocked/empty profile must not prevent use. */ }
    let gesture = null, frame = 0, updating = false, pending = false;
    let lastRegions = '', group = null;
    const setStyle = (element, property, value) => {
      if (element.style.getPropertyValue(property) !== value) element.style.setProperty(property, value);
    };
    const root = document.documentElement;
    const applyTransform = () => {
      setStyle(root, '--md-panel-x', `${position.x}px`);
      setStyle(root, '--md-panel-y', `${position.y}px`);
      setStyle(root, '--md-panel-scale', String(position.scale));
    };
    const visible = element => {
      const style = getComputedStyle(element), rect = element.getBoundingClientRect();
      return !element.hidden && style.display !== 'none' && style.visibility !== 'hidden'
        && rect.width > 0 && rect.height > 0;
    };
    const control = (label, className, text) => {
      const button = document.createElement('button');
      button.type = 'button'; button.className = `md-proto-control ${className}`;
      button.setAttribute('aria-label', label); button.textContent = text;
      document.body.appendChild(button); return button;
    };
    const move = control(labels.moveLabel, 'md-proto-move', labels.move);
    const close = control(labels.close, 'md-proto-close', '×');
    const resize = control(labels.resize, 'md-proto-resize', '◢');
    const layoutButton = control(labels.layouts, 'md-proto-layouts', '▦');
    layoutButton.title = labels.layouts;
    let layoutMenu = null;
    const updateLock = () => {
      locked = layoutStore.snapshot().locked;
      root.classList.toggle('md-proto-locked', locked);
      move.disabled = locked; resize.disabled = locked;
      move.textContent = locked ? labels.lockedMove : labels.move;
      move.title = locked ? labels.placementLocked : labels.moveLabel;
      scheduleRegions();
    };
    const controlSelector = '.md-proto-control, .wc-client-settings-trigger';
    const surfaceSelector = `${controlSelector}, .deck-grid-tile`;
    let controlsShown = false, hovering = false, hideTimer = 0, touchUntil = 0;
    let revealPointer = null, revealTarget = null, suppressClickUntil = 0;
    const closest = (target, selector) => target instanceof Element ? target.closest(selector) : null;
    const setControlsShown = shown => {
      controlsShown = shown;
      root.classList.toggle('md-proto-controls-visible', shown);
    };
    const scheduleHide = (delay = 450) => {
      clearTimeout(hideTimer);
      hideTimer = setTimeout(() => {
        if (gesture || layoutMenu?.isOpen || hovering || document.activeElement?.matches(
          '.md-proto-control:focus-visible, .wc-client-settings-trigger:focus-visible',
        )) return;
        const remaining = touchUntil - Date.now();
        if (remaining > 0) { scheduleHide(remaining); return; }
        setControlsShown(false);
      }, delay);
    };
    const revealForTouch = () => {
      touchUntil = Date.now() + 4000;
      setControlsShown(true); scheduleHide(4000);
    };
    document.addEventListener('pointerover', event => {
      if (event.pointerType === 'touch' || !closest(event.target, surfaceSelector)) return;
      hovering = true; clearTimeout(hideTimer); setControlsShown(true);
    }, true);
    document.addEventListener('pointerout', event => {
      if (event.pointerType === 'touch' || !closest(event.target, surfaceSelector)) return;
      if (closest(event.relatedTarget, surfaceSelector)) return;
      hovering = false; scheduleHide();
    }, true);
    document.addEventListener('pointerdown', event => {
      if (event.pointerType !== 'touch' || !closest(event.target, surfaceSelector)) return;
      hovering = false;
      const target = closest(event.target, controlSelector);
      const revealOnly = target && !controlsShown;
      revealForTouch();
      if (!revealOnly) { revealTarget = null; suppressClickUntil = 0; }
      // A first touch on an invisible control reveals it without closing or dragging.
      if (revealOnly) {
        revealPointer = event.pointerId; revealTarget = target;
        suppressClickUntil = performance.now() + 1500;
        event.preventDefault(); event.stopImmediatePropagation();
      }
    }, true);
    const finishReveal = event => {
      if (event.pointerId !== revealPointer) return;
      revealPointer = null; suppressClickUntil = performance.now() + 800;
      event.preventDefault(); event.stopImmediatePropagation();
    };
    document.addEventListener('pointerup', finishReveal, true);
    document.addEventListener('pointercancel', finishReveal, true);
    document.addEventListener('click', event => {
      if (revealTarget && closest(event.target, controlSelector) === revealTarget && performance.now() < suppressClickUntil) {
        revealTarget = null; suppressClickUntil = 0;
        event.preventDefault(); event.stopImmediatePropagation();
      }
    }, true);
    document.addEventListener('focusin', event => {
      if (closest(event.target, controlSelector) && event.target.matches(':focus-visible')) {
        clearTimeout(hideTimer); setControlsShown(true);
      }
    });
    document.addEventListener('focusout', event => {
      if (closest(event.target, controlSelector)) scheduleHide();
    });
    window.addEventListener('blur', () => { hovering = false; scheduleHide(); });
    const reportError = error => {
      console.error('Desktop Overlay:', error); move.textContent = labels.error;
    };
    close.addEventListener('click', () => { void win.close().catch(reportError); });
    const tileRects = grid => {
      const gridRect = grid.getBoundingClientRect();
      const sx = gridRect.width / grid.offsetWidth, sy = gridRect.height / grid.offsetHeight;
      return [...grid.querySelectorAll('.deck-grid-tile')].filter(visible).map(tile => {
        // Unpressed layout boxes prevent touch feedback from shifting the entire panel.
        if (tile.offsetParent !== grid) return tile.getBoundingClientRect();
        return {
          left: gridRect.left + tile.offsetLeft * sx,
          top: gridRect.top + tile.offsetTop * sy,
          right: gridRect.left + (tile.offsetLeft + tile.offsetWidth) * sx,
          bottom: gridRect.top + (tile.offsetTop + tile.offsetHeight) * sy,
        };
      });
    };
    const envelope = tiles => ({
      left: tiles.left, top: tiles.top - 52,
      width: Math.max(tiles.width, 296), height: tiles.height + 104,
    });
    const placeControl = (element, left, top) => {
      setStyle(element, 'left', '0px'); setStyle(element, 'top', '0px');
      setStyle(element, 'transform', `translate3d(${Math.round(left)}px, ${Math.round(top)}px, 0)`);
      setStyle(element, 'right', 'auto'); setStyle(element, 'bottom', 'auto');
    };
    const layoutControls = () => {
      placeControl(move, group.left, group.top); placeControl(layoutButton, group.left + 148, group.top);
      placeControl(close, group.left + 252, group.top);
      setStyle(root, '--md-settings-left', `${Math.round(group.left + 200)}px`);
      setStyle(root, '--md-settings-top', `${Math.round(group.top)}px`);
      placeControl(resize, group.left + group.width - 44, group.top + group.height - 44);
    };
    const layout = grid => {
      applyTransform();
      let rects = tileRects(grid), tiles = geometry.union(rects);
      if (!tiles) { group = null; return rects; }
      const fit = Math.min(1, (innerWidth - 8) / tiles.width, (innerHeight - 112) / tiles.height);
      if (fit < 1) {
        position.scale *= Math.max(.01, fit);
        applyTransform(); rects = tileRects(grid); tiles = geometry.union(rects);
      }
      if (saved) {
        const box = envelope(tiles);
        const target = Number.isFinite(saved.x) ? layouts.resolve(saved, box, innerWidth, innerHeight) : saved;
        position.x += target.left - box.left; position.y += target.top - box.top; saved = null;
        applyTransform(); rects = tileRects(grid); tiles = geometry.union(rects);
      }
      const correction = geometry.constrain(envelope(tiles), innerWidth, innerHeight);
      if (correction.x || correction.y) {
        position.x += correction.x; position.y += correction.y;
        applyTransform(); rects = tileRects(grid); tiles = geometry.union(rects);
      }
      group = envelope(tiles);
      layoutControls();
      return rects;
    };
    const renderGesture = () => {
      const start = gesture;
      const ratio = position.scale / start.scale;
      group = {
        left: start.grid.left + position.x - start.x + start.tileOffsetX * ratio,
        top: start.grid.top + position.y - start.y + start.tileOffsetY * ratio - 52,
        width: Math.max(start.tileWidth * ratio, 296), height: start.height * ratio + 104,
      };
      const correction = geometry.constrain(group, innerWidth, innerHeight);
      position.x += correction.x; position.y += correction.y;
      group.left += correction.x; group.top += correction.y;
      applyTransform(); layoutControls();
    };
    const persist = () => {
      if (!group) return;
      try { localStorage.setItem(storageKey, JSON.stringify({left: group.left, top: group.top, scale: position.scale})); }
      catch { /* Placement persistence is optional. */ }
    };
    const syncRegions = async () => {
      if (updating) { pending = true; return; }
      // During capture use the initial geometry, avoiding repeated DOM reads and forced layout.
      if (gesture) {
        renderGesture();
        const payload = { regions: null, viewport: [innerWidth, innerHeight] }, key = JSON.stringify(payload);
        if (key !== lastRegions) {
          await tauri.core.invoke('set_input_regions', payload); lastRegions = key;
        }
        return;
      }
      const grid = document.querySelector('.wc-deck .deck-grid');
      const overlay = [...document.querySelectorAll(
        '[role="dialog"], [aria-modal="true"], .wc-modal-backdrop, .wc-client-settings-backdrop, '
        + '.wc-setup-backdrop, .wc-notification-backdrop, .wc-edge-sidebar-backdrop',
      )].some(visible);
      let regions = null;
      if (grid && visible(grid) && !overlay) {
        const tiles = layout(grid);
        if (!gesture) {
          const controls = [...document.querySelectorAll('.md-proto-control, .wc-client-settings-trigger')]
            .filter(visible).map(element => element.getBoundingClientRect());
          regions = [...tiles, ...controls].map(rect => [rect.left - 2, rect.top - 2, rect.right + 2, rect.bottom + 2]);
        }
      }
      // A complete native surface during capture avoids clipping between drag frames.
      // Holes return on release. Authentication and dialogs also retain a complete surface.
      const payload = { regions, viewport: [innerWidth, innerHeight] }, key = JSON.stringify(payload);
      if (key === lastRegions) return;
      updating = true;
      try { await tauri.core.invoke('set_input_regions', payload); lastRegions = key; }
      catch (error) { reportError(error); }
      finally { updating = false; if (pending) { pending = false; scheduleRegions(); } }
    };
    const scheduleRegions = () => {
      if (frame) return;
      frame = requestAnimationFrame(() => { frame = 0; void syncRegions(); });
    };
    const bindGesture = (button, mode) => {
      button.addEventListener('pointerdown', event => {
        if (event.button !== 0 || locked || layoutMenu?.isOpen || gesture || !group) return;
        event.preventDefault(); event.stopPropagation(); button.setPointerCapture(event.pointerId);
        gesture = {
          id: event.pointerId, mode, startX: event.clientX, startY: event.clientY,
          x: position.x, y: position.y, scale: position.scale,
          width: group.width, height: Math.max(1, group.height - 104),
        };
        const grid = document.querySelector('.wc-deck .deck-grid');
        const gridRect = grid.getBoundingClientRect();
        Object.assign(gesture, {
          grid: { left: gridRect.left, top: gridRect.top }, tileWidth: geometry.union(tileRects(grid))?.width || group.width,
          tileOffsetX: group.left - gridRect.left, tileOffsetY: group.top + 52 - gridRect.top,
        });
        scheduleRegions();
      });
      button.addEventListener('pointermove', event => {
        if (!gesture || gesture.id !== event.pointerId) return;
        event.preventDefault();
        const dx = event.clientX - gesture.startX, dy = event.clientY - gesture.startY;
        if (gesture.mode === 'move') {
          position.x = gesture.x + dx; position.y = gesture.y + dy;
        } else {
          const factor = Math.max(.1, 1 + Math.max(dx / gesture.width, dy / gesture.height));
          const fit = Math.min((innerWidth - 8) / gesture.tileWidth, (innerHeight - 112) / gesture.height);
          position.scale = Math.max(.15, Math.min(3, gesture.scale * Math.min(factor, fit)));
        }
        scheduleRegions();
      });
      const finish = event => {
        if (!gesture || gesture.id !== event.pointerId) return;
        renderGesture();
        gesture = null;
        const grid = document.querySelector('.wc-deck .deck-grid');
        if (grid && visible(grid)) layout(grid);
        persist(); scheduleRegions();
        if (event.pointerType === 'touch') revealForTouch(); else scheduleHide();
        if (button.hasPointerCapture(event.pointerId)) button.releasePointerCapture(event.pointerId);
      };
      button.addEventListener('pointerup', finish); button.addEventListener('pointercancel', finish);
      button.addEventListener('lostpointercapture', finish);
    };
    bindGesture(move, 'move'); bindGesture(resize, 'resize');
    layoutMenu = globalThis.MDPanelLayoutMenu({
      labels, store: layoutStore, opener: layoutButton,
      capture: () => {
        const grid = document.querySelector('.wc-deck .deck-grid');
        if (grid && visible(grid)) layout(grid);
        if (!group) throw new Error('No widget block is available.');
        return layouts.capture(group, innerWidth, innerHeight, position.scale);
      },
      apply: placement => {
        const grid = document.querySelector('.wc-deck .deck-grid');
        if (!grid || !visible(grid)) throw new Error('No widget block is available.');
        position.scale = placement.scale; saved = placement;
        layout(grid); persist(); scheduleRegions();
      },
      onLockChanged: updateLock,
      onVisibilityChanged: shown => {
        if (shown) { clearTimeout(hideTimer); setControlsShown(true); }
        else scheduleHide();
        scheduleRegions();
      },
    });
    layoutButton.addEventListener('click', () => layoutMenu.open());
    updateLock();
    new MutationObserver(records => {
      if (!gesture && records.some(record => !closest(record.target, '.md-proto-control'))) scheduleRegions();
    }).observe(document.body, {
      subtree: true, childList: true, attributes: true,
      attributeFilter: ['style', 'class', 'hidden', 'aria-modal'],
    });
    new ResizeObserver(scheduleRegions).observe(document.body);
    window.addEventListener('resize', scheduleRegions);
    document.addEventListener('transitionend', scheduleRegions);
    scheduleRegions();
  }, { once: true });
}
