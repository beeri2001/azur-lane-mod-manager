# Planning

Design docs for how the three applications in this repo work individually and together. This is a living
set of documents: decisions get updated in place as they're made, and open questions get resolved and
removed rather than left stale.

- [use-cases-and-epics.md](use-cases-and-epics.md) - the general use-case the suite is built around, and a running list of features/epics to track.
- [Backlog/](Backlog/README.md) - the smaller work items, ideas, open bugs and reminders, one file per item, with an index of what is open and what is done.
- [architecture-overview.md](architecture-overview.md) - how `Api`, `DesktopApp` and `MobileApp` fit together: topology, discovery, sync, trust model.
- [domain-model.md](domain-model.md) - the shared entities (`Mod`, `ModFile`, install state) that live in `AzurLaneModManager.Mods`.
- [mobile-api-contract.md](mobile-api-contract.md) - exactly what `MobileApp` needs from `Api` and vice versa: endpoints, local storage, the sync flow.
- [api.md](api.md) - the `Api` project: what it owns, what it exposes.
- [desktop-app.md](desktop-app.md) - the `DesktopApp` project: role, current state, open items.
- [mobile-app.md](mobile-app.md) - the `MobileApp` project: role, what's already built (Shizuku file access), what's next.
- [mobile-app-ui.md](mobile-app-ui.md) - screen/flow planning for `MobileApp`'s real UI.
- [importer.md](importer.md) - the importer: how it recognizes the mods in any directory and proposes them for review.
- [writing-rules.md](writing-rules.md) - the rules for every text a user reads: the apps' texts, the READMEs and `Docs/`.

Read `architecture-overview.md` first; the per-project docs assume it.
