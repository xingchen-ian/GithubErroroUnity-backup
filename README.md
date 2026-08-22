# GithubErroroUnity

`GameStructure_SO` is the active Unity project in this repository.

## Project Focus

The current mainline game is `Escape`: an exhibition-oriented art game about a soldier trying to escape a battlefield under drone attacks.

The project uses a ScriptableObject-driven architecture and is evolving from a playable prototype to a formal, stable exhibition experience.

## Active Project Path

- `GameStructure_SO/`

## Documentation Map

- Public page (soldier field diary): `docs/index.html`
- Framework overview: `GameStructure_SO/Assets/README.md`
- Escape (mainline game): `GameStructure_SO/Assets/Scripts/Game/Escape/README_EscapeGame.md`
- Farm (side test/demo): `GameStructure_SO/Assets/Scripts/Game/Farm/README_FarmGame.md`

## Current Development Direction

- Keep and iterate `Escape` as the primary game.
- Strengthen formal gameplay loop: random spawn, boundary-based win, per-run drone variant.
- Integrate contextual battlefield video playback during attacks.
- Improve exhibition reliability: auto-loop, fallback handling, long-running stability.