# Expression-bodied members for single-line methods

- **Status:** Done (2026-09-26)
- **Origin:** user, 2026-09-26 (code review of new code: "when a pure method is a single line, prefer `Method() => line;` over `Method() { return line; }`")
- **Related:** the C# style rules in the pre-commit review

## What

A method (or local function) whose body is one expression or one statement is written expression-bodied, with the `=>` at the
end of the signature line and the expression on a new line under it, not as a block and not all on one line:

```csharp
Task CloseAsync() =>
    _navigationService.CloseModalAsync<ShizukuViewModel>();
```

The criterion is **one `return` expression, even when the expression runs over several lines** (a LINQ chain, a `switch`
expression or an object initializer keeps its lines, indented under the signature). It applies to void methods whose body is a
single call or assignment as well. A body with two or more statements stays a block. Get-only properties and constructors are
not part of this and stay as they are.

## Done

All existing code was converted in one commit (about 90 members in about 45 files: Core, Data, Mvvm, Api, mobile app, Shizuku
access, desktop app), and the code merged in afterwards (the stale-directory endpoints and the game launcher) was aligned. The
throwaway prototyping project was left out on purpose. New code follows the rule from now on.
