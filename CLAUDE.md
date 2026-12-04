# Itinerar

Bachelor's thesis project: road-trip planner with cost estimation and expense history (web + Android). The vision, decisions, target architecture and roadmap are in `docs/ITINERAR.md`.

- Talk to the user in **Romanian**. Specs and docs are in Romanian too.
- Feature planning goes through **OpenSpec** (`openspec/`).
- `legacy/` holds the old Travel-Thing code. It is reference only, will be deleted once replaced, and new work does not go there.
- Secrets never go in source code: use `dotnet user-secrets` for the backend and `.env` (ignored) for web/mobile.

## Agent skills

### Issue tracker

Local markdown files under `.scratch/` (feature planning lives in OpenSpec). See `docs/agents/issue-tracker.md`.

### Triage labels

Default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` at the root, ADRs in `docs/adr/`. See `docs/agents/domain.md`.
