# Expression-bodied members for single-line methods

- **Status:** To do (mechanical cleanup)
- **Origin:** user, 2026-09-26 (code review of new code: "when a pure method is a single line, prefer `Method() => line;` over `Method() { return line; }`")
- **Related:** the C# style rules in the pre-commit review

## What

A pure method (or local function) that just returns one expression on one line should be written expression-bodied, with the
expression on a new line under the signature, not as a block with a `return` and not with the `=>` on the signature's line:

```csharp
Task CloseAsync()
    => _navigationService.CloseModalAsync<ShizukuViewModel>();
```

The criterion is **one `return` expression, even when the expression runs over several lines** (a LINQ chain or an object
initializer keeps its lines, indented under the `=>` line). A body with two or more statements stays a block. Get-only
properties are not part of this remark and stay as they are.

## Size

A search for a block that holds a single one-line `return` finds about 55 places in 29 files (the Mvvm project, Core, the Api,
the mobile app and its Shizuku access project, the desktop app template, the prototyping project). That is a lower bound:
methods whose single `return` expression runs over several lines count as well, so search for those too.

## How

One mechanical change on its own branch, one commit, checked with a full build (warnings are errors). New code follows the
rule from now on, so this only concerns code written before 2026-09-26.
