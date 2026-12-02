# Domain model (draft)

Status: draft from brief step 2. The relationship between the workspace tree and the todo tree (brief 6.3) and the anchor format (6.1) are still open and will be settled in step 4 (`docs/architecture-options.md`).

## Diagram

```mermaid
erDiagram
    USER ||--o{ WORKSPACE : owns
    USER ||--o| WORKSPACE : "default workspace"
    WORKSPACE ||--o{ WORKSPACE : "parent of"
    WORKSPACE ||--o{ TODO : contains
    WORKSPACE ||--o{ NOTE : contains
    TODO ||--o{ TODO : "parent of (list)"
    NOTE ||--o{ TODO_SOURCE : "source of"
    TODO ||--o| TODO_SOURCE : "created from"
    USER ||--o{ CATEGORY : manages
    CATEGORY ||--o{ TAG : groups
    USER ||--o{ TAG : owns
    TAG ||--o{ TAGGING : ""
    TODO ||--o{ TAGGING : ""
    NOTE ||--o{ TAGGING : ""
    WORKSPACE ||--o{ MEMBERSHIP : "shared via (later)"
    USER ||--o{ MEMBERSHIP : "member (later)"
```

## Entities

Common to every entity (NFR-09, NFR-11): `id` (UUIDv7, client-generated), `owner_user_id`, `revision` (integer, +1 per write), `created_at` and `updated_at` (UTC), `deleted_at` (tombstone). Every write appends a row to the server change log.

| Entity | Key fields | Scope |
|---|---|---|
| User | id, IdP subject (separate from `id`), default_workspace_id, time zone | Now |
| Workspace | id, parent_id (null = root), name (payload) | Now |
| Todo | id, workspace_id, parent_todo_id, title (payload), completed_at, deadline (date or instant + tz), accepted_unannotated | Now (parent, deadline, flag: Next) |
| Note | id, workspace_id, content (Markdown payload), title (derived on the client, payload) | Now |
| TodoSource | todo_id, note_id, anchor_id, status (`linked` / `source_removed`) | Now |
| Category | id, name (payload), description (payload) | Next |
| Tag | id, category_id (nullable), name (payload) | Next |
| Tagging | tag_id, target (todo or note) | Next |
| Membership | workspace_id, user_id, role | Later |
| Key material | user key bundle, workspace key grants (versioned) | Later (tables reserved) |
| RecurrenceRule, Occurrence | TBD (OQ-05) | Later |

"Payload" means stored in the content envelope (`payload`, `payload_format`, `key_id`, `alg`), so it can become ciphertext under opt-in encryption (ADR-0003).

## Invariants

1. The workspace tree has no cycles. A workspace's owner equals its root's owner.
2. A todo belongs to exactly one workspace (FR-21). Children of a list todo are in the same workspace as their parent (proposal; settled together with 6.3).
3. A user's default workspace is one they can write to.
4. **Link (ADR-0004):**
   - A todo has at most one source (note + anchor).
   - The anchor ID is unique within its note.
   - The todo owns its text and state after creation.
   - Deleting the source line sets status `source_removed`; it never deletes the todo.
   - Moving the todo keeps the link.
   - Readers without access to the note see "source not shared".
5. **Concurrency (ADR-0005):** a write whose `base_revision` is not the current revision is rejected.
6. **Encryption (ADR-0003):** a workspace subtree is either encrypted or plain. Everything inside an encrypted subtree uses its key. Moving an item across that boundary requires client-side re-encryption (OQ-03).
7. The server never parses or logs content payloads (NFR-07, NFR-11). Server-side search indexes only plain subtrees (FR-50).
