/* The six emblems as crisp lines, for Korcari (ADR-0067 section 9): the same drawings rig_emblems.py makes in wire. */
const EMBLEM_LINES = {
  home: '<path d="M3 15L16 4.5L19.5 1.7"/><path d="M29 15L16 4.5L12.5 1.7"/><path d="M6.5 12.5L6.5 28L25.5 28L25.5 12.5"/><path d="M13 28L13 21.5L13.23 20.35L13.88 19.38L14.85 18.73L16 18.5L17.15 18.73L18.12 19.38L18.77 20.35L19 21.5L19 28"/>',
  mods: '<path d="M7 4L24 4L24 28L7 28Z"/><path d="M10.5 4L10.5 28"/><path d="M21 14L28 14L28 18L21 18Z"/><path d="M16 12.5L18.8 16L16 19.5L13.2 16Z" fill="currentColor"/>',
  fixes: '<path d="M11 3L21 3L21 8.5L11 8.5Z" fill="currentColor"/><path d="M16 8.5L16 14"/><path d="M3 16.5L27 16.5L28.5 18.5L23 20.5L20.5 24L23.5 28L8.5 28L11.5 24L9 20.5L6 19.5Z" fill="currentColor"/>',
  saves: '<path d="M5 14L5.37 11.15L6.47 8.5L8.22 6.22L10.5 4.47L13.15 3.37L16 3L18.85 3.37L21.5 4.47L23.78 6.22L25.53 8.5L26.63 11.15L27 14L27 27L5 27Z"/><path d="M5 14L27 14"/><path d="M10.5 5.5L10.5 27"/><path d="M21.5 5.5L21.5 27"/><path d="M14 16L18 16L18 21.5L14 21.5Z" fill="currentColor"/>',
  history: '<path d="M7 4L25 4"/><path d="M7 28L25 28"/><path d="M10 4L10 8L15 16L10 24L10 28"/><path d="M22 4L22 8L17 16L22 24L22 28"/><path d="M12.5 26.5L19.5 26.5L16 21.5Z" fill="currentColor"/><path d="M13.5 9.5L18.5 9.5L16 13Z" fill="currentColor"/>',
  settings: '<path d="M25.24 13.78L28.87 14.17L28.87 17.83L25.24 18.22L24.1 20.96L26.4 23.81L23.81 26.4L20.96 24.1L18.22 25.24L17.83 28.87L14.17 28.87L13.78 25.24L11.04 24.1L8.19 26.4L5.6 23.81L7.9 20.96L6.76 18.22L3.13 17.83L3.13 14.17L6.76 13.78L7.9 11.04L5.6 8.19L8.19 5.6L11.04 7.9L13.78 6.76L14.17 3.13L17.83 3.13L18.22 6.76L20.96 7.9L23.81 5.6L26.4 8.19L24.1 11.04Z"/><path d="M19.5 16L19.43 16.68L19.23 17.34L18.91 17.94L18.47 18.47L17.94 18.91L17.34 19.23L16.68 19.43L16 19.5L15.32 19.43L14.66 19.23L14.06 18.91L13.53 18.47L13.09 17.94L12.77 17.34L12.57 16.68L12.5 16L12.57 15.32L12.77 14.66L13.09 14.06L13.53 13.53L14.06 13.09L14.66 12.77L15.32 12.57L16 12.5L16.68 12.57L17.34 12.77L17.94 13.09L18.47 13.53L18.91 14.06L19.23 14.66L19.43 15.32Z"/>',
};

/* The small icons as the same drawing's lines, for Korcari, on 16 px. */
const ICON_LINES = {
  "warning": '<path d="M8 1.5L15 14L1 14Z"/><path d="M8 6L8 9.5"/><circle cx="8" cy="11.8" r="1.08" fill="currentColor" stroke="none"/>',
  "info": '<circle cx="8" cy="8" r="6.5"/><path d="M8 7L8 11.5"/><circle cx="8" cy="4.8" r="1.08" fill="currentColor" stroke="none"/>',
  "ok": '<path d="M3 8.5L6.5 12L13 4.5"/>',
  "search": '<circle cx="6.5" cy="6.5" r="4.5"/><path d="M9.9 9.9L14.5 14.5"/>',
  "undo": '<path d="M5 6L10 6L11 6.16L11.91 6.62L12.63 7.34L13.09 8.25L13.25 9.25L13.09 10.25L12.63 11.16L11.91 11.88L11 12.34L10 12.5L6 12.5"/><path d="M7.5 3.5L5 6L7.5 8.5"/>',
  "folder": '<path d="M1.5 3.5L6 3.5L7.5 5.5L14.5 5.5L14.5 13L1.5 13Z"/>',
  "opens-outside": '<path d="M8.5 2.5L2.5 2.5L2.5 13.5L13.5 13.5L13.5 7.5"/><path d="M7.5 8.5L14 2"/><path d="M10 2L14 2L14 6"/>',
  "close": '<path d="M3.5 3.5L12.5 12.5"/><path d="M12.5 3.5L3.5 12.5"/>',
  "lock": '<path d="M3 7.5L13 7.5L13 14.5L3 14.5Z"/><path d="M5.5 7.5L5.5 5L5.69 4.04L6.23 3.23L7.04 2.69L8 2.5L8.96 2.69L9.77 3.23L10.31 4.04L10.5 5L10.5 7.5"/><circle cx="8" cy="11" r="1.2" fill="currentColor" stroke="none"/>',
  "move": '<path d="M1.5 8L10 8"/><path d="M7 5L10 8L7 11"/><path d="M13.5 3L13.5 13"/>',
};
const icon = (key, tint = "var(--text2)", size = 16) => S.look !== "korcari" ? ink(`icon-${key}`, size, tint)
  : `<svg class="lines" style="width:${size}px;height:${size}px;color:${tint}" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICON_LINES[key]}</svg>`;
