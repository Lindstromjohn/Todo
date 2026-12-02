# Project brief: a todo-centric app for organizing life and work

## Your role and task

You are a senior software architect and technical lead. Help me produce an **implementation plan** for the application described below. **Do not write application code yet.**

Work in this order, and stop for my input where indicated:

1. **Confirm understanding.** Read the whole brief, then summarize the product in your own words (about one page).
2. **Find gaps and start research.** List the contradictions, gaps and ambiguities you find. Include the items under "Open questions" (section 7). Ask me your most important questions: at most 15, in priority order. In the same turn, start one `tech-researcher` agent per decision in section 8 that depends on current facts (at least: client UI framework, editor component and Vim path, database), running them in parallel. **Stop and wait for my answers.** When I've answered, fold the answers into the docs and run `/checkpoint`.
3. **Challenge me.** If you think a requirement or idea is bad, or isn't worth its effort, say so and propose an alternative. I would rather hear it now than later. Section 6 lists tensions I already know about; address each one explicitly.
4. **Propose options.** For each decision in section 8, write 2–3 options with trade-offs and a recommendation to `docs/architecture-options.md`, using the research in `docs/research/`. Before presenting them, run:
   - the `architecture-reviewer` agent on that file, and
   - the `license-auditor` agent on every dependency named in it.

   Address what they find, and show me their main findings next to your recommendations. **Stop and wait for my decisions.** Record each decision I make with `/adr`, then run `/checkpoint`.
5. **Write the plan** (see section 9). When it's drafted, run the `architecture-reviewer` on the full set of documents and fix its blockers and major findings. Then present the plan to me, and finish with `/checkpoint`.

Agents and skills are defined in `.claude/` and described in `CLAUDE.md`. Use them as stated above, even if you could do the work in the main session.

Principles:

- Prefer the simplest design that meets the requirements. Lean toward flexibility over simplicity only where a concrete need in this brief justifies it. For every abstraction you introduce, name the requirement it serves.
- Label everything as **build now**, **design for now, build later**, or **out of scope for now**.
- Check the licence and current platform support of every library or tool you recommend against up-to-date sources. Don't rely on memory.

---

## 1. Product summary

The app organizes life and work, with the **todo** as its central concept. Notes, workspaces and tags exist to create todos, give them context, and help find them.

It has two main usage modes:

- **Professional (mainly desktop):** I take long notes, for example in meetings, and pull a few todos out of them with inline commands. **The link from a todo back to the note it came from is vital.** A meeting with thousands of words of notes might boil down to three small todos, and I must be able to follow each todo back to the note for context.
- **Personal (mainly mobile):** I capture simple todos with minimal friction and see todos across all workspaces.

At first I am the only user. The design must still support many users, sharing, and a possible commercial launch.

## 2. Domain concepts

### 2.1 Todos

- A todo can be created and marked as completed.
- It can have an optional deadline.
- It can recur.
- It belongs to one workspace. *(This is my assumption. Tell me if multiple workspaces would be better.)*
- It can be annotated with tags (see 2.4) or left unannotated.
- **A todo can be a list.** It can contain child todos, which can contain their own children, to any depth. Each list must be viewable on its own.

```
workspace personal:
- Chores
  - Clean garage
    - Throw out old shoes
    - Yard sale
      - Advertise yard sale
      - Borrow tables
```

### 2.2 Workspaces

- Workspaces form a hierarchy with unlimited nesting. A user owns workspaces, and each workspace contains todos, notes and sub-workspaces.

```
User
- Project
  - Todo 1
  - Note 1
    - Todo n1.1   (created from the note)
  - Subproject 1
    - Todo 1.1
  - Subproject 2
    - Todo 2.1
    - Subproject 2.1
      - Todo 2.1.1
```

- **Sharing:** sharing a workspace shares everything beneath it (sub-workspaces, todos, notes) and nothing above it.
- The user has a **default workspace** for new todos, and changing the target workspace must be quick and easy.
- Real collaboration and synchronization are **not** part of the first iteration. Keep the sharing and sync code modular, so that adding them later needs as little rework as possible.

### 2.3 Notes

- Notes are Markdown files, and each note belongs to a workspace.
- Notes contain inline commands that create todos (see 2.5).
- A todo created from a note stays linked to that note, ideally to the exact position in it, and the link can be followed in both directions.

### 2.4 Tags, categories and annotations

- A tag is either free-standing (e.g. `c#`) or belongs to a **category** (e.g. `people: jenny`).
- Categories are per user and managed by the user. Each category has a short description. Examples: `people`, `restaurants`, `software project a`.
- Tags apply to both todos and notes.
- Required views:
  - **Unannotated todos:** todos without tags. In this view the user can either annotate a todo or accept it as intentionally unannotated, which removes it from the view.
  - **Category view:** all items in a category.
  - **Item view:** all todos and notes tagged with a given item (e.g. everything about `people: jenny`).

### 2.5 Creating todos

- **Quick capture:** creating something like "take out the trash" must take almost no effort. It goes into the default workspace, or a workspace picked quickly.
- **From notes, via inline commands.** The syntax below is only an example; propose a better one:

  `%todo: ask #jenny about delivery schedule -d march 25 14:00`

  This line creates a todo in the note's workspace (or a workspace named in the syntax), tags it `people: jenny`, and sets the deadline to March 25, 14:00.
- **Parser requirements:**
  - It must never make the editor feel slow. Propose an approach, for example incremental, debounced or background parsing.
  - New commands and syntax must be easy to add, for example through a registry of command handlers.

## 3. My current architecture ideas (challenge freely)

### Server

- Written in C#, as a **modular monolith** with clearly separated modules that could later be split into services. Challenge me if you think another starting point is better.
- The server owns users, workspaces, sharing, and the relations between users, notes, todos and tags.
- Note storage sits behind an abstraction: Markdown files on a fileshare, swappable for a local directory on the server host.
- The API must serve desktop, mobile (Android first, iOS later), home-screen widgets and possibly a web app.

### Clients

- **Desktop:** must run on common Linux distributions, Windows and macOS, sharing as much code as possible. Separate apps per OS are acceptable if needed. The desktop app is mainly for professional note-taking.
  - **Editor:** a "normal" editor with standard shortcuts in v1. Optional Vim support comes later (see "Decided so far"). The editor integration must make it possible to add Vim, either by embedding Vim or Neovim or through a Vim emulation layer, within the licensing rules.
- **Mobile:** Android first, iOS later with as little extra work as possible. The focus is seeing todos across all workspaces and creating simple todos very quickly. Mobile is built after desktop.
- **Widgets (future):** one tap on a home-screen widget creates a todo.
- **Web app:** I'm open to one. Tell me whether it should exist, and when.

### Encryption

- Users must be able to enable **end-to-end encryption** for notes, todos and everything else. It won't be built at first, but the architecture must not rule it out. Explain concretely what this means for the design today.

## 4. Non-functional requirements and constraints

- **Language:** mainly C#. Flag any place where another language is clearly justified, such as platform-specific code.
- **Performance:** the clients must be fast and responsive.
- **Customization:** most things are configurable through YAML files with good defaults.
- **Code quality:** high quality, separated by domain, modular and decoupled.
- **GDPR:** compliance must be possible. Identify the design implications, such as data export, erasure (including from backups and shared workspaces), data minimization and hosting location.
- **Licensing:** a dependency's licence must allow building the product with it and distributing the result, closed source, commercially. Strong copyleft such as GPL or AGPL in the distributed product therefore fails. LGPL, MPL and similar licences pass only if their conditions can be met without opening our code; state those conditions for each one. Exception: my own local customizations that are never distributed (e.g. a personal setup using a GPL tool) may use anything. For each dependency you recommend, state its licence and why it passes.
- **Hosting:** host-agnostic. Ship the server as containers and keep it portable; I'll decide where to host later. It must be possible to host in the EU for GDPR.

### Decided so far

These were settled before this brief. Don't reopen them unless you see a strong reason, and if you do, explain it.

- **Notes are app-internal.** The Markdown files don't need to stay editable outside the app; a Markdown export is enough. The database can therefore be the source of truth for todos and for structure.
- **v1 is online-only, but offline-ready.** Clients may require a connection in v1. Use IDs, versioning and anything else needed so that offline use and sync can be added later without a rewrite.
- **Vim comes later.** v1 ships a solid normal editor behind an editor abstraction, so Vim support (e.g. embedded Neovim or a Vim emulation layer) can be added later without reworking the editor integration.
- **Reminders come after v1.** Deadline notifications (mobile push, desktop alerts) aren't in the walking skeleton, but the design must allow adding them.
- **Encryption scope:** once end-to-end encryption exists, the server may still see structure: workspace tree, IDs, deadlines, completion state and tag references. Note and todo text, and tag and category names, are encrypted. Point out where this split leaks more than expected or blocks a feature.

## 5. Phasing

1. **Plan:** this task.
2. **Walking skeleton:** only the absolute core, working end to end. Scope:
   - **In:**
     - A desktop client and the server, talking through the real API.
     - The workspace hierarchy: create, rename and nest workspaces, and pick a default workspace.
     - Quick capture: create a todo in the default workspace or a chosen one, and mark it as completed.
     - Notes: create and edit Markdown notes in a workspace with the normal editor.
     - One inline command, `%todo`, that creates a todo in the note's workspace. The todo links back to its line in the note, and you can navigate from the todo to the note and back.
     - A minimal CI pipeline that builds, tests and lints on every push.
     - A single user is fine, but the data model must already include users and ownership.
   - **Out (later milestones):** tags and categories, list todos, recurrence, deadlines in commands, sharing, mobile, reminders, encryption, Vim, and YAML configuration beyond a minimal settings file.
3. **CI/CD and operations:** packaging and distribution for each desktop OS, container builds for the server, monitoring, and centralized logging.
4. **Feature milestones:** propose an order for the "out" items above, based on value and dependencies.

## 6. Known tensions: address each one explicitly

1. **Linking notes and todos.** The database is the source of truth, so define the link itself. How does a `%todo` line point to its todo (e.g. a stable ID written into the line, like `%todo … ^t-8f3a`)? What happens when the line is edited, moved or deleted, or the todo is completed elsewhere? Should the line then show its status? This is central to the product.
2. **Where parsing and logic run.** Under the encryption scope in "Decided so far", the server can't read note text, so command parsing must run on the client. Full-text search must also run on the client, or use an encrypted index. Should parsing be client-side from day one to avoid a later rewrite? Sharing an encrypted workspace also needs workspace keys shared between members. Sketch how that would work.
3. **Two nested hierarchies.** Workspaces nest, and list todos nest too. I haven't decided how they relate, so propose options. Should something be a sub-workspace or a parent todo, and when? Should one generic tree model cover both, or do they need clear rules? Can a single list be shared?
4. **Note storage.** I suggested a fileshare only to make notes available on all devices. The server API already does that, so I'm open to dropping the fileshare. My current leaning is to store note content in the database, as Markdown text, for these reasons:
   - Notes and their todo links can be saved in one transaction.
   - Backups and GDPR erasure are simpler.
   - With end-to-end encryption, a note is just an encrypted blob either way.
   - Even long meeting notes are only tens of KB.

   Markdown stays the editing format and the export format. Keep a storage abstraction so that object storage (e.g. S3-compatible) can be added later for attachments or large files. Confirm this or argue against it.
5. **Walking skeleton scope.** It is fixed in section 5. If you think anything in it is too large or too small for a first end-to-end slice, say so.
6. **Operational basics in the skeleton.** A minimal CI pipeline is already part of phase 2. Should structured logging, a health endpoint, or a database migration strategy also be there from day one, so phase 3 doesn't mean retrofitting?
7. **Scope of YAML configuration.** YAML suits power users on desktop but works poorly on mobile. Decide what is configurable, how config is validated, whether a settings UI is needed, and how config follows the user across devices.
8. **Per-user categories in shared workspaces.** When I share a workspace, what do others see of my tags and categories (e.g. `people: jenny`)? Are they shared, mapped to their own, or kept private?
9. **Semantics of recurring todos.** Does a todo recur on a fixed schedule or relative to completion? What happens with recurring lists, such as a cleaning list where every child resets? How is completion history kept?
10. **Over-engineering.** I lean toward flexibility, so keep me honest. Point out where an abstraction costs more than it is likely to return.

## 7. Open questions (not yet decided)

- **Reminders:** should they be scheduled by the server, by clients, or both? This affects what the server must store (see "Decided so far").
- **Search:** is full-text search across notes needed, and in which phase?
- **Authentication:** our own accounts or an external identity provider? Are multiple accounts in v1 or only in the data model?
- **Completed todos:** archived, hidden, kept as history?
- **Deadlines:** date only or date and time? How are time zones handled?
- **Ambiguous tags in commands:** what does `#jenny` resolve to if "jenny" exists in several categories, or in none?
- **Views:** what sorting and filtering do the todo views need, and should it be configurable?

## 8. Decisions needed (give options and a recommendation for each)

- **Client UI framework** for desktop, and ideally mobile too. Evaluate current Linux, Windows, macOS, Android and iOS support, for example Avalonia UI, Uno Platform, .NET MAUI (check its Linux support) and Blazor Hybrid or a web client.
- **Editor component** and Vim strategy.
- **Persistence:** a database for structure and metadata, plus note storage. Which database?
- **Linking scheme between notes and todos**, and their source of truth (see 6.1).
- **Command syntax and parser design.**
- **API style** (REST, gRPC, etc.) and authentication.
- **Future sync model**, and what must be in place now so it can be added later (IDs, versioning, change log, etc.).
- **Encryption readiness:** what must be done now.
- **Configuration:** YAML schema, where it is stored, and how it syncs across devices.
- **Solution and repository structure**, and module boundaries.

## 9. Deliverables

Write everything as Markdown under `docs/`:

- `docs/requirements.md`: cleaned-up requirements with IDs (FR-xx, NFR-xx), each labelled build now, later or out of scope.
- `docs/domain-model.md`: entities, relationships and invariants, with a Mermaid diagram.
- `docs/architecture.md`: components, module boundaries, data flow and deployment, with Mermaid diagrams.
- `docs/adr/NNNN-title.md`: one ADR per major decision, including the alternatives considered.
- `docs/implementation-plan.md`: milestones for phases 2 and 3, tasks per milestone, a definition of done, and risks.
- `docs/open-questions.md`: everything still unresolved.
