# Tasks

Technical plans for larger tasks (see [CLAUDE.md](../../CLAUDE.md), "Working on a task"). Each plan is worked out with
the user first, then implemented on its own branch. The first plans were written for Claude Code cloud sessions on
`cloud/*` branches; that process ended on 2026-09-30, and the plans have been implemented locally since. The finished
plans are kept as a record and use the project names of their time.

A task comes from a backlog item in [../Backlog/](../Backlog/README.md); the backlog item links to its task plan.

## Tasks

| Task | Backlog item | Branch | Status |
|---|---|---|---|
| [Tests for Core, Mvvm and Data](tests-core-mvvm-data.md) | [Automated tests in the repository](../Backlog/automated-tests.md) | `cloud/feature/tests-core-mvvm-data` | Done (2026-09-30), reviewed and fixed locally |
| [Integration tests for the Api](tests-api.md) | [Tests for the Api's draft endpoints](../Backlog/api-draft-tests.md) | `cloud/feature/tests-api` | Done (2026-09-30), implemented locally |
| [Tests for the new importer](importer-tests.md) | [Importer: recognize formats by itself](../Backlog/importer-format-detection.md) | `feature/importer` | Done (2026-10-02), implemented locally; they pass since the importer was built |
| [Implement the new importer](importer-implementation.md) | [Importer: recognize formats by itself](../Backlog/importer-format-detection.md) | `feature/importer` (on top of the tests) | Done (2026-10-04), implemented and reviewed locally; merged together with the tests |
| [Tests for the phone's sync](tests-mod-sync.md) | [Automated tests in the repository](../Backlog/automated-tests.md) | `feature/mobile-service-tests` | Done (2026-10-07), implemented locally; the MuMu check found the Android `WebException` |
| [Find mods that are already in the game](find-mods-already-in-the-game.md) | [Find mods that are already in the game](../Backlog/find-mods-already-in-the-game.md) | `feature/find-mods-already-in-the-game` | Built and checked (2026-12-06) on MuMu and in the Sandbox |
| [A Linux release of the mod server that updates itself](linux-release-self-update.md) | [Test the Api on the Raspberry Pi (Linux)](../Backlog/pi-linux-test.md) | `feature/linux-release-files`, then two more | In progress: built, tested and released with 0.1.5 (2026-12-23); the first update from one published release to the next is left |

## Layout of a task file

- **Header:** backlog item, branch, status.
- **Goal:** what the task delivers, in a few sentences.
- **Decisions:** what is settled. The implementing session does not change these; when one turns out not to work, it
  stops and asks.
- **Files:** what to add or change, and the existing code to use.
- **Steps**, then the **cases** or behaviour to build.
- **Out of scope:** what the task must not touch.
- **Done when:** the checks that must pass, with the exact commands.
- **Docs:** which planning and backlog files to update.
