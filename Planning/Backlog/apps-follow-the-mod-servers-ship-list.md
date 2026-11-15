# The apps read the ships again when the mod server's ship list changes

- **Status:** Done (2026-11-06): see "Done"
- **Origin:** real import test, 2026-11-06: the desktop app kept an empty ship list after the mod server fetched one
- **Related:** [import-needs-the-ship-list.md](import-needs-the-ship-list.md),
  [announce-mod-changes-like-resources.md](announce-mod-changes-like-resources.md), [../api.md](../api.md)
  ("Fetchable resources", "Ship catalog")

## What

The desktop app read the mod server's ships only when it found the mod server, and the phone copied them only then.
When the mod server got another ship list while an app stayed connected (its first fetch after a fresh install, or a
later refresh), the app kept the old list, here an empty one, until it found the mod server again. The import review
then found no ships for the skins; restarting the app was the only way out.

## Decided (user, 2026-11-06)

- The mod server tells the version of each fetchable resource at a route of its own, for every resource, not only the
  ships; only the ships are followed for now.
- The apps ask it only when needed, never on a timer and never in the background: when the mod server is found, before
  the desktop app plans an import ("Import" and "Import again"), when a ship search box of the desktop app gets the
  focus (the phone has no ship chooser), and when the phone syncs its library. Not when a window is activated or the app
  resumes.
- The version check is the only thing that reads the ships again; finding the mod server reads them through the check.
- Mods changing on the mod server are a later item:
  [announce-mod-changes-like-resources.md](announce-mod-changes-like-resources.md).

## Done (2026-11-06)

- `GET /fetchable-resources/versions` answers the version every `IFetchableResource` holds
  (`IFetchableResource.GetVersionAsync`; the ships' with `ShipCatalogStore.GetVersionAsync`).
- `FetchableResourceVersionService` (`AzurLaneModManager.FetchableResources`) checks the versions and publishes a
  `FetchableResourceChanged` for each resource of another version than it saw last of that mod server; it waits for the
  handlers with the new `IEventBus.PublishAsync`, so the ships are read again when the check returns.
- The desktop app's `FetchAndLoadShipCatalog` and the phone's `ShipSyncService` read the ships on that event instead of on
  finding the mod server.
- The desktop import and "Import again" wait for the check before they plan; the ship search boxes of the import review
  and the details page check when they get the focus; the phone's "Sync library" checks alongside the mods' sync.
