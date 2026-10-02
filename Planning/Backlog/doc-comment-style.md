# Doc comments: references instead of code markup

- **Status:** To do; new code follows the rule already (the importer's plan types, 2026-10-02)
- **Origin:** user, 2026-10-02 ("Don't use `<c>` and `&gt;` / `&lt;` in comment summaries. Use `<see cref="" />` where
  possible. Use `<paramref ... />`. Create a backlog item to check for this retroactively.")
- **Related:** [exceptions-in-doc-comments.md](exceptions-in-doc-comments.md), [explicit-enum-values.md](explicit-enum-values.md)

## What

Doc comments refer to code elements with `<see cref="..."/>` and to parameters with `<paramref name="..."/>`. They do
not use `<c>...</c>`, and no escaped angle brackets (`&lt;`, `&gt;`) for placeholders such as a path pattern: describe
the pattern in words instead.

## To do

Check every existing doc comment for `<c>`, `&lt;`/`&gt;`, and code names written as plain text that could be a `cref`
or a `paramref`, and change them.
