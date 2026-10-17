# Go through the solution for design rule mistakes

- **Status:** To do
- **Origin:** 2026-10-16, when a static address parser was written for the desktop app's connection to the mod server
  and the user set the rule that utilities are instance services
- **Related:** the rules in `CLAUDE.md` ("C# style")

## What

Go through every project for code that breaks a design rule, starting with the one that started this item: **utilities
are instance services** (a class with instance methods, registered and passed in through the constructor), not static
classes. Static classes stay for constants (such as `ApiDiscovery`, `AppIdentity`, `AppPalette`, the texts) and for
the nested `Factory` classes.

On 2026-10-16 the solution had 34 static classes outside the tests. Each one is either constants (fine), a `Factory`
(fine), extension methods (to decide case by case: whether they are a convenience on a type, or a utility in disguise),
or a utility to turn into a service.

**Duplicate code between the apps** (user, 2026-10-16: "Do the mobile app & desktop app reuse everything that they
can & should reuse?"): look for code that exists twice (in the mobile app and the desktop app, in the Api and an app, or
in two test projects) and move what both need into the shared project of its feature. What depends on the platform
(Android's service discovery, the phone's subnet scan, the desktop's start of the shipped Api) stays per app.

While going through the code, also look for the other design rules in `CLAUDE.md` that a build does not check, such as:

- services that report UI text or display decisions instead of facts;
- "only one at a time" logic that does not use one `TryEnter`-style primitive;
- fixed lookups written as switch helper methods instead of dictionary or set fields;
- method names or comments that say which thread they run on.

## Done

- 2026-10-16, with the desktop app's connection to the mod server (user: consolidate what has to do with the current
  changes now): what both apps' searches for the Api share moved out of the phone's discovery into the new
  `AzurLaneModManager.ApiSearch`, as instance services: reading a typed address (`ApiAddressParser`), asking an address
  whether it is the Api (`ApiIdentityChecker`), the saved address (`SavedApiAddress`) and the state of a search
  (`ApiSearchState`). The tests' `InMemorySettingsStore` moved into `Tests.Support`.

## Open

- The list of static classes, sorted into the kinds above, and the ones to change agreed with the user before any is
  changed.
