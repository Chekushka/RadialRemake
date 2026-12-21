@AGENTS.md

# Claude-specific notes

- `AGENTS.md` is the single source of project context (shared with Codex). Edit it there, not here.
- Model: Opus 5.5. Skills worth loading: `unity-dev` (C# / Unity style), `unity-cli` (drive the
  Editor, run tests, screenshots), `ai-project-management` (keeping `TASKS.md` current).
- Ask decisions with the `AskUserQuestion` tool (user preference), not in prose.
- Language: user prompts are Ukrainian → translate to English and work in English; reply in Ukrainian.
