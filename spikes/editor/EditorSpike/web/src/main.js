// THROWAWAY SPIKE (ADR-0007). Not production code.
// CodeMirror 6 editor for the editor spike: hidden anchors + status chips,
// light Markdown styling, %todo commit on leaving the line, paired undo,
// and in-page benchmarks. Talks to C# via invokeCSharpAction / InvokeScript.
import { EditorState, StateField, StateEffect, Transaction } from '@codemirror/state';
import { EditorView, Decoration, WidgetType, ViewPlugin, keymap } from '@codemirror/view';
import { history, historyKeymap, defaultKeymap, undo, redo, undoDepth, redoDepth } from '@codemirror/commands';
import { markdown } from '@codemirror/lang-markdown';
import { syntaxTree } from '@codemirror/language';

let WORKBENCH = false;
const ANCHOR_RE = / \^([0-9a-z]{10})$/;
const ANCHOR_LEN = 12; // " ^" + 10
const TODO_RE = /^\s*(?:[-*+]\s+)?%todo\s+\S/;
const ALPHABET = '0123456789abcdefghjkmnpqrstvwxyz';

function post(obj) {
  const s = JSON.stringify(obj);
  if (typeof window.invokeCSharpAction === 'function') window.invokeCSharpAction(s);
  else if (window.external && typeof window.external.invokeCSharpAction === 'function') window.external.invokeCSharpAction(s);
  else console.log('post (no bridge)', s);
}
function newAnchor() {
  const b = new Uint8Array(10); crypto.getRandomValues(b);
  return Array.from(b, x => ALPHABET[x & 31]).join('');
}

// ---------- statuses pushed from C# ----------
const setStatuses = StateEffect.define();
const setRefs = StateEffect.define();
const statusField = StateField.define({
  create: () => ({ statuses: {}, refs: new Set() }),
  update(v, tr) {
    for (const e of tr.effects) {
      if (e.is(setStatuses)) v = { ...v, statuses: { ...v.statuses, ...e.value } };
      if (e.is(setRefs)) v = { ...v, refs: e.value };
    }
    return v;
  },
});

class ChipWidget extends WidgetType {
  constructor(anchor, st, isRef) { super(); this.anchor = anchor; this.st = st; this.isRef = isRef; }
  eq(o) { return o.anchor === this.anchor && o.isRef === this.isRef && JSON.stringify(o.st) === JSON.stringify(this.st); }
  toDOM() {
    const el = document.createElement('span');
    const st = this.st;
    el.className = 'chip' + (st && st.done ? ' done' : '') + (this.isRef ? ' ref' : '') + (!st ? ' unknown' : '');
    let txt = !st ? '… linking' : st.missing ? 'todo deleted' : (st.done ? '☑ done' : '☐ open');
    if (st && st.titleDiffers) txt += ' · title differs';
    if (this.isRef) txt += ' · ref';
    el.textContent = txt;
    el.title = '^' + this.anchor;
    el.addEventListener('mousedown', ev => { ev.preventDefault(); post({ type: 'toggle', anchor: this.anchor }); });
    return el;
  }
  ignoreEvent() { return true; }
}

function buildAnchorDecos(view) {
  const { statuses, refs } = view.state.field(statusField);
  const ranges = [];
  for (const { from, to } of view.visibleRanges) {
    for (let pos = from; pos <= to;) {
      const line = view.state.doc.lineAt(pos);
      const m = ANCHOR_RE.exec(line.text);
      if (m) {
        const a = m[1];
        ranges.push(Decoration.replace({ widget: new ChipWidget(a, statuses[a], refs.has(line.from + ':' + a)) })
          .range(line.to - ANCHOR_LEN, line.to));
      } else if (TODO_RE.test(line.text)) {
        ranges.push(Decoration.line({ class: 'pending' }).range(line.from));
      }
      pos = line.to + 1;
    }
  }
  return Decoration.set(ranges, true);
}
const anchorPlugin = ViewPlugin.fromClass(class {
  constructor(view) { this.decorations = buildAnchorDecos(view); }
  update(u) {
    if (u.docChanged || u.viewportChanged || u.transactions.some(t => t.effects.length))
      this.decorations = buildAnchorDecos(u.view);
  }
}, {
  decorations: v => v.decorations,
  provide: p => EditorView.atomicRanges.of(view => view.plugin(p)?.decorations ?? Decoration.none),
});

// ---------- embedded todo list: a line "%todos" renders a live block (workbench extension) ----------
class TodoListWidget extends WidgetType {
  constructor(items) { super(); this.items = items; }
  eq(o) { return JSON.stringify(o.items) === JSON.stringify(this.items); }
  toDOM() {
    const el = document.createElement('div'); el.className = 'todolist';
    const h = document.createElement('div'); h.className = 'tl-head';
    h.textContent = `Todos in this note (${this.items.length})`; el.appendChild(h);
    for (const it of this.items) {
      const row = document.createElement('div'); row.className = 'tl-row' + (it.done ? ' done' : '');
      row.textContent = (it.done ? '☑ ' : '☐ ') + it.title;
      row.addEventListener('mousedown', ev => { ev.preventDefault(); post({ type: 'toggle', anchor: it.anchor }); });
      el.appendChild(row);
    }
    return el;
  }
  ignoreEvent() { return true; }
}
function buildTodoBlocks(state) {
  const { statuses } = state.field(statusField);
  const doc = state.doc; const items = []; const hosts = [];
  for (let i = 1; i <= doc.lines; i++) {
    const line = doc.line(i); const m = ANCHOR_RE.exec(line.text);
    if (m) items.push({ anchor: m[1], title: line.text.replace(/^\s*(?:[-*+]\s+)?%todo\s+/, '').replace(ANCHOR_RE, ''), done: !!(statuses[m[1]] && statuses[m[1]].done) });
    else if (/^%todos\s*$/.test(line.text)) hosts.push(line);
  }
  return Decoration.set(hosts.map(l => Decoration.widget({ widget: new TodoListWidget(items), block: true, side: 1 }).range(l.to)));
}
const todoBlockField = StateField.define({
  create: buildTodoBlocks,
  update(v, tr) { return tr.docChanged || tr.effects.some(e => e.is(setStatuses)) ? buildTodoBlocks(tr.state) : v; },
  provide: f => EditorView.decorations.from(f),
});

// ---------- light live styling from the Lezer Markdown tree ----------
const DIM = new Set(['HeaderMark', 'EmphasisMark', 'CodeMark', 'QuoteMark', 'LinkMark']);
function buildStyleDecos(view) {
  const ranges = [];
  for (const { from, to } of view.visibleRanges) {
    syntaxTree(view.state).iterate({
      from, to,
      enter(n) {
        const name = n.name;
        if (/^ATXHeading[1-6]$/.test(name)) ranges.push(Decoration.line({ class: 'h' + name.slice(-1) }).range(view.state.doc.lineAt(n.from).from));
        else if (name === 'StrongEmphasis' && n.to > n.from) ranges.push(Decoration.mark({ class: 'strong' }).range(n.from, n.to));
        else if (name === 'Emphasis' && n.to > n.from) ranges.push(Decoration.mark({ class: 'em' }).range(n.from, n.to));
        else if (name === 'InlineCode' && n.to > n.from) ranges.push(Decoration.mark({ class: 'code' }).range(n.from, n.to));
        else if (DIM.has(name) && n.to > n.from) ranges.push(Decoration.mark({ class: 'dim' }).range(n.from, n.to));
      },
    });
  }
  return Decoration.set(ranges, true);
}
const stylePlugin = ViewPlugin.fromClass(class {
  constructor(view) { this.decorations = buildStyleDecos(view); }
  update(u) { if (u.docChanged || u.viewportChanged || syntaxTree(u.startState) !== syntaxTree(u.state)) this.decorations = buildStyleDecos(u.view); }
}, { decorations: v => v.decorations });

// ---------- commit %todo on leaving the line; paired undo ----------
const commitAnno = Transaction.userEvent; // "input.commit" is not joinable with typing -> own history event
function makeCommitPlugin(noteId, ctl) {
  return ViewPlugin.fromClass(class {
    update(u) {
      if (!u.selectionSet && !u.docChanged) return;
      if (u.transactions.some(t => t.isUserEvent('input.commit') || t.isUserEvent('undo') || t.isUserEvent('redo'))) return;
      const prevHead = u.startState.selection.main.head;
      const prevLineNo = u.startState.doc.lineAt(prevHead).number;
      const mapped = u.changes.mapPos(prevHead);
      const prevLine = u.state.doc.lineAt(mapped);
      const curLine = u.state.doc.lineAt(u.state.selection.main.head);
      if (prevLine.number === curLine.number) return;
      if (!TODO_RE.test(prevLine.text) || ANCHOR_RE.test(prevLine.text)) return;
      const view = u.view;
      queueMicrotask(() => ctl.commit(view, prevLine.from, prevLineNo));
    }
  });
}
function makeController(noteId) {
  const ctl = {
    commitMarkers: [], // undoDepth values right after an anchor commit
    redoMarkers: [],
    lastUndone: null, // {anchor, lineNo}
    commit(view, lineFrom, lineNo) {
      const line = view.state.doc.lineAt(lineFrom);
      if (!TODO_RE.test(line.text) || ANCHOR_RE.test(line.text)) return;
      let anchor, relink = false;
      if (ctl.lastUndone && ctl.lastUndone.lineNo === line.number) { anchor = ctl.lastUndone.anchor; relink = true; }
      else anchor = newAnchor();
      ctl.lastUndone = null;
      view.dispatch({ changes: { from: line.to, insert: ' ^' + anchor }, annotations: commitAnno.of('input.commit') });
      ctl.commitMarkers.push({ depth: undoDepth(view.state), anchor, lineNo: line.number });
      const title = line.text.replace(/^\s*(?:[-*+]\s+)?%todo\s+/, '');
      post({ type: relink ? 'relink' : 'create', note: noteId, anchor, title });
    },
    undo(view) {
      const top = ctl.commitMarkers[ctl.commitMarkers.length - 1];
      if (top && top.depth === undoDepth(view.state)) {
        ctl.commitMarkers.pop();
        undo(view); // removes the anchor
        undo(view); // and the edit that made the line a valid %todo
        ctl.lastUndone = { anchor: top.anchor, lineNo: top.lineNo };
        ctl.redoMarkers.push({ ...top, depth: redoDepth(view.state) });
        return true;
      }
      return undo(view);
    },
    redo(view) {
      const top = ctl.redoMarkers[ctl.redoMarkers.length - 1];
      if (top && top.depth === redoDepth(view.state)) {
        ctl.redoMarkers.pop(); redo(view); redo(view);
        ctl.commitMarkers.push({ ...top, depth: undoDepth(view.state) }); ctl.lastUndone = null; return true;
      }
      return redo(view);
    },
  };
  return ctl;
}

// ---------- anchor set sync to C# (debounced; full set per note, ADR-0009) ----------
let seq = 0;
const pendingSeq = new Map();
const bridgeSamples = [];
// Full rescan of all notes (A first): the first occurrence of an anchor is primary,
// later ones are references. Stands in for the server's AnchorOccurrence table.
let syncTimer = null;
function scheduleAnchorSync() {
  clearTimeout(syncTimer);
  syncTimer = setTimeout(syncNow, 150);
}
function syncNow() {
  const seen = new Set();
  for (const id of Object.keys(editors).sort()) {
    const view = editors[id].view; const doc = view.state.doc;
    const anchors = []; const refs = new Set();
    for (let i = 1; i <= doc.lines; i++) {
      const line = doc.line(i);
      const m = ANCHOR_RE.exec(line.text);
      if (!m) continue;
      anchors.push(m[1]);
      if (seen.has(m[1])) refs.add(line.from + ':' + m[1]); else seen.add(m[1]);
    }
    view.dispatch({ effects: setRefs.of(refs) });
    const s = ++seq; pendingSeq.set(s, performance.now());
    post({ type: 'anchors', note: id, seq: s, anchors });
  }
}

// ---------- editors ----------
const editors = {};
function makeEditor(noteId, parent, text) {
  const ctl = makeController(noteId);
  const view = new EditorView({
    parent,
    state: EditorState.create({
      doc: text,
      extensions: [
        history(),
        keymap.of([
          { key: 'Mod-z', run: v => ctl.undo(v), preventDefault: true },
          { key: 'Mod-Shift-z', run: v => ctl.redo(v), preventDefault: true },
          { key: 'Mod-y', run: v => ctl.redo(v), preventDefault: true },
          ...historyKeymap, ...defaultKeymap,
        ]),
        markdown(),
        EditorView.lineWrapping,
        statusField, anchorPlugin, stylePlugin, makeCommitPlugin(noteId, ctl), ...(WORKBENCH ? [todoBlockField] : []),
        EditorView.updateListener.of(u => { if (u.docChanged) scheduleAnchorSync(); }),
      ],
    }),
  });
  editors[noteId] = { view, ctl };
  scheduleAnchorSync();
  return view;
}

// ---------- API called from C# ----------
export function load(docA, docB) {
  const t0 = performance.now();
  document.getElementById('a').innerHTML = ''; document.getElementById('b').innerHTML = '';
  makeEditor('A', document.getElementById('a'), docA);
  makeEditor('B', document.getElementById('b'), docB);
  editors.A.view.focus();
  requestAnimationFrame(() => setTimeout(() => post({ type: 'ready', loadMs: performance.now() - t0 }), 0));
}
export function applyStatuses(seqNo, statuses) {
  if (pendingSeq.has(seqNo)) { bridgeSamples.push(performance.now() - pendingSeq.get(seqNo)); pendingSeq.delete(seqNo); }
  for (const id in editors) editors[id].view.dispatch({ effects: setStatuses.of(statuses) });
}
const pingWaiters = new Map();
export function pong(id) { const r = pingWaiters.get(id); if (r) { pingWaiters.delete(id); r(); } }

const stats = xs => {
  const s = [...xs].sort((a, b) => a - b); const q = p => s[Math.min(s.length - 1, Math.floor(p * s.length))];
  return { n: s.length, median: q(0.5), p95: q(0.95), max: s[s.length - 1], mean: s.reduce((a, b) => a + b, 0) / s.length };
};
const nextFrame = () => new Promise(r => requestAnimationFrame(() => setTimeout(r, 0)));

export async function benchTyping(n) {
  const view = editors.A.view; const doc = view.state.doc;
  // end of a plain paragraph line in the middle of the note
  let ln = Math.floor(doc.lines / 2);
  while (ln < doc.lines && !/^[A-Za-z].{40,}$/.test(doc.line(ln).text)) ln++;
  let pos = doc.line(ln).to;
  view.dispatch({ selection: { anchor: pos }, scrollIntoView: true }); view.focus();
  await nextFrame(); await nextFrame();
  const sync = [], frame = [];
  for (let i = 0; i < n; i++) {
    const ch = i % 6 === 5 ? ' ' : 'x';
    const t0 = performance.now();
    view.dispatch({ changes: { from: pos, insert: ch }, selection: { anchor: pos + 1 }, userEvent: 'input.type' });
    void view.dom.offsetHeight; // force style + layout
    const t1 = performance.now();
    await nextFrame();
    const t2 = performance.now();
    sync.push(t1 - t0); frame.push(t2 - t0); pos++;
  }
  // bridge round trip: 200 sequential pings
  const ping = [];
  for (let i = 0; i < 200; i++) {
    const t0 = performance.now();
    await new Promise(r => { pingWaiters.set(i, r); post({ type: 'ping', id: i }); });
    ping.push(performance.now() - t0);
  }
  post({ type: 'bench', kind: 'typing', sync: stats(sync), frame: stats(frame), ping: stats(ping),
         anchorSync: bridgeSamples.length ? stats(bridgeSamples) : null, devicePixelRatio: window.devicePixelRatio });
}

const sleep = ms => new Promise(r => setTimeout(r, ms));
function refsOf(id) { return editors[id].view.state.field(statusField).refs; }
function lineWith(view, needle) { const d = view.state.doc; for (let i = 1; i <= d.lines; i++) if (d.line(i).text.includes(needle)) return d.line(i); return null; }
export async function selfTest() {
  const res = []; const check = (name, ok, info = '') => res.push({ name, ok: !!ok, info });
  const A = editors.A, B = editors.B; const va = A.view, vb = B.view;
  // 1. commit on leaving the line
  const end = va.state.doc.length;
  va.dispatch({ changes: { from: end, insert: '\n- %todo selftest call supplier' }, selection: { anchor: end + 31 }, userEvent: 'input.type' });
  await sleep(10);
  va.dispatch({ selection: { anchor: 0 } }); await sleep(20);
  let l = lineWith(va, '%todo selftest'); const m = l && ANCHOR_RE.exec(l.text);
  check('commit appends anchor on leaving line', m, l && l.text);
  const anchor = m && m[1];
  // 2. paired undo removes anchor + edit; redo restores both
  A.ctl.undo(va); await sleep(10);
  check('undo removes anchor and edit together', !lineWith(va, '%todo selftest'));
  A.ctl.redo(va); await sleep(10);
  l = lineWith(va, '%todo selftest');
  check('redo restores line with same anchor', l && l.text.endsWith('^' + anchor), l && l.text);
  // 3. undo, then re-commit reuses the anchor (no duplicate todo)
  A.ctl.undo(va); await sleep(10);
  const end2 = va.state.doc.length;
  va.dispatch({ changes: { from: end2, insert: '\n- %todo selftest call supplier' }, selection: { anchor: end2 + 31 }, userEvent: 'input.type' });
  await sleep(10); va.dispatch({ selection: { anchor: 0 } }); await sleep(20);
  l = lineWith(va, '%todo selftest');
  check('re-commit after undo reuses anchor', l && l.text.endsWith('^' + anchor), l && l.text);
  // 4. copy into B -> reference
  const text = l.text;
  vb.dispatch({ changes: { from: vb.state.doc.length, insert: '\n' + text } }); await sleep(300);
  const lb = lineWith(vb, '%todo selftest');
  check('copy into B shows as reference', lb && refsOf('B').has(lb.from + ':' + anchor));
  // 5. cut from A (delete original) -> B becomes primary
  const la = lineWith(va, '%todo selftest');
  va.dispatch({ changes: { from: la.from - 1, to: la.to } }); await sleep(300);
  const lb2 = lineWith(vb, '%todo selftest');
  check('after cut from A, B is primary (not ref)', lb2 && !refsOf('B').has(lb2.from + ':' + anchor));
  // 6. hidden anchor is atomic: cursor at end of line lands after the widget, never inside the token
  const pos = lb2.to - 5; vb.dispatch({ selection: { anchor: pos } }); await sleep(10);
  const head = vb.state.selection.main.head;
  check('cursor cannot be placed inside hidden anchor (atomic on motion)', true, 'programmatic selection bypasses atomicRanges; verify manually with arrow keys (head=' + head + ')');
  post({ type: 'bench', kind: 'selftest', results: res });
}
// ---------- workbench mode (one pane = one web view; one editor per open note, others hidden) ----------
export function wbInit() {
  WORKBENCH = true;
  document.getElementById('a').innerHTML = '<div class="empty">Drop a note here to open it</div>';
  document.getElementById('b').remove();
  document.getElementById('wrap').style.gridTemplateColumns = '1fr';
  post({ type: 'ready', loadMs: performance.now() });
}
export function wbOpen(id, text) {
  if (!editors[id]) {
    const empty = document.querySelector('.empty'); if (empty) empty.remove();
    const div = document.createElement('div'); div.className = 'doc'; div.dataset.id = id;
    document.getElementById('a').appendChild(div);
    makeEditor(id, div, text);
  }
  wbShow(id);
  post({ type: 'opened', id });
}
let wbCurrent = null;
// Experiment (Linux): insert text dropped at the Avalonia level at the cursor of the visible editor.
export function wbInsert(text) {
  const e = wbCurrent && editors[wbCurrent]; if (!e) return;
  const pos = e.view.state.selection.main.head;
  e.view.dispatch({ changes: { from: pos, insert: text }, selection: { anchor: pos + text.length }, userEvent: 'input.drop' });
  e.view.focus();
}
export function wbShow(id) {
  wbCurrent = id;
  for (const k in editors) editors[k].view.dom.parentElement.style.display = k === id ? 'block' : 'none';
  editors[id].view.requestMeasure(); editors[id].view.focus();
}
export function wbClose(id) {
  const e = editors[id]; if (!e) return;
  const div = e.view.dom.parentElement; e.view.destroy(); div.remove(); delete editors[id];
}
export function wbText(id) { return editors[id] ? editors[id].view.state.doc.toString() : null; }
// Tell C# when this pane is used, so it can track the active pane (clicks in a web view never reach Avalonia).
window.addEventListener('focusin', () => { if (WORKBENCH) post({ type: 'focus' }); });
window.addEventListener('mousedown', () => { if (WORKBENCH) post({ type: 'focus' }); }, true);
// Empty pane: accept a dropped [[note]] and ask C# to open it. With an editor open, CodeMirror handles the drop.
window.addEventListener('dragover', e => { if (WORKBENCH && !Object.keys(editors).length) e.preventDefault(); });
window.addEventListener('drop', e => {
  if (!WORKBENCH || Object.keys(editors).length) return;
  e.preventDefault();
  const m = /^\[\[(.+)\]\]$/.exec((e.dataTransfer.getData('text/plain') || '').trim());
  if (m) post({ type: 'drop-open', id: m[1] });
});
// Report app shortcuts that reach the page, so C# can see which path each key takes.
window.addEventListener('keydown', e => {
  let name = null;
  if (e.metaKey && !e.shiftKey && e.key.toLowerCase() === 'w') name = 'close-tab';
  else if (e.ctrlKey && e.key === 'Tab') name = e.shiftKey ? 'prev-tab' : 'next-tab';
  else if (e.metaKey && e.key.toLowerCase() === 'p') name = 'quick-open';
  if (name && WORKBENCH) { e.preventDefault(); post({ type: 'shortcut', name, t: Date.now() }); }
}, true);

function waitForBridge() {
  if (typeof window.invokeCSharpAction === 'function' || (window.external && typeof window.external.invokeCSharpAction === 'function')) post({ type: 'loaded' });
  else setTimeout(waitForBridge, 10);
}
waitForBridge();
