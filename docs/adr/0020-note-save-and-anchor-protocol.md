# 0020. Note save and anchor protocol: atomic snapshots, collision rejection, guarded promotion

- Status: Accepted
- Date: 2026-12-03
- Requirements: FR-32–FR-35, FR-01, NFR-10, NFR-14
- Related: ADR-0009 (this refines it, and supersedes its "server remaps on collision" clause), ADR-0005, ADR-0011, ADR-0019, docs/architecture.md §2.1, §3.1

## Context
The step-5 architecture review found gaps in ADR-0009's mechanism:
- the bridge carried no note text, and the anchor set was not taken from the same document state as the content (a blocker)
- "the server remaps colliding anchors" is impossible, because the server must not rewrite content
- the rules for promoting an occurrence across users were missing
- the interaction between autosave and optimistic concurrency was undefined

## Options considered
### Collision handling
- **Server rewrites the token:** violates "the server never parses or rewrites content" (encryption).
- **Server rejects; client regenerates and resaves** (chosen).
### Snapshot source
- **Separate content and anchor messages:** a race. The anchor set can lag the content.
- **One atomic snapshot from a single editor state** (chosen).

## Decision
1. **Snapshot:**
   - The editor sends `snapshot {docVersion, content, anchors[]}`, built from one CodeMirror state.
   - It is sent on a debounce, on request, and immediately after a commit, blur, note close or app quit.
   - The snapshot is the **only** input to a save and to the local draft file.
2. **Anchor generation:**
   - The TypeScript editor generates anchors at commit time, within the same undo step.
   - `tests/fixtures/anchor-grammar.json` is the authority for the grammar in both languages.
3. **Collisions:**
   - The server rejects the save with **409 `anchor-collision` + `collidedAnchors[]`**, revealing nothing about the other owner.
   - The client generates new anchors, rewrites them through `replaceAnchor` and resaves.
4. **Save serialization:**
   - **One save in flight per note.** Edits made meanwhile are coalesced into the next save.
   - **A retry resends the identical request** (same mutation id).
   - Continuous typing saves at least every 10 s.
   - A 409 whose server content equals the local content counts as success.
   - When `/changes` reports a newer revision of an open note **with no unsaved edits**, the client reloads it silently with `setText`, keeping the cursor.
5. **Authorization:**
   - A note save may only create todos in the note's own workspace. In F3, `@workspace` allows any workspace the user can write to.
   - An occurrence of an anchor whose todo the saver can't read is stored as a **reference only** and is **never eligible for promotion**.
   - Promotion moves `primary_note_id` only to a note the todo's owner can read.
6. **Reverse transition:** `source_removed` → `linked` whenever an occurrence reappears (undo, paste).
7. **Re-commit after undo:** a line that is still a valid `%todo` after undo re-commits with the **same** anchor when the cursor leaves it (spike finding).
8. **Deleting a note in the skeleton** keeps its todos. They follow rules 3 and 6 of ADR-0009 until the FR-36 dialog arrives (F2).

## Consequences
- **Positive:** no save-order or snapshot races. Content is never touched by the server. Links can't be hijacked across users.
- **Negative / accepted trade-offs:** a rare extra round trip on collision. Slightly more client save logic.
- **Follow-ups:** bridge messages `snapshot`, `replaceAnchor`, `setText`, `requestSnapshot`, `reveal` (architecture.md §2.1). Tests in plan 2b.8.
- **Revisit if:** real-time co-editing replaces whole-note saves.
