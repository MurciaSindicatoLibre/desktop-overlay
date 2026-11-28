// Shared with the regression checks for keeping the occupied widget block visible.
globalThis.MDPanelGeometry = {
  union(rects) {
    if (!rects.length) return null;
    const left = Math.min(...rects.map(r => r.left));
    const top = Math.min(...rects.map(r => r.top));
    const right = Math.max(...rects.map(r => r.right));
    const bottom = Math.max(...rects.map(r => r.bottom));
    return { left, top, right, bottom, width: right - left, height: bottom - top };
  },
  constrain(rect, width, height, margin = 4) {
    const left = Math.min(Math.max(rect.left, margin), Math.max(margin, width - margin - rect.width));
    const top = Math.min(Math.max(rect.top, margin), Math.max(margin, height - margin - rect.height));
    return { x: left - rect.left, y: top - rect.top };
  },
};
