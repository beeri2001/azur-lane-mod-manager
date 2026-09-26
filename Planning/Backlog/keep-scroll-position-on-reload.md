# Keep the scroll position when the library reloads

- **Status:** Idea (small)
- **Origin:** noted while doing [reload-library-after-sync.md](reload-library-after-sync.md), 2026-09-25

## What

When the library reloads (after a sync), the list is cleared and filled again, so the scroll position is lost. The list
should stay where the user was, or update in place (add, remove and change only the items that differ).
