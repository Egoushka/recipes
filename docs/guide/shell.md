---
title: "Phone shell"
description: "Connect recipes to the approvals phone shell: manifest, screens, signed actions and what each does."
order: 5
section: "Guides"
---

The [approvals](https://github.com/Egoushka/approvals) app is a phone shell that renders screens a service describes. recipes is one such service. You do not need the shell to use the MCP tools.

## Connect

1. Set `Recipes__Token`, `Shell__ActionKey` and `Shell__PublicUrl` as in [Configuration](configuration.md). The shell and recipes must share the same action key.
2. Check the manifest:

```bash
curl -fsS -H "Authorization: Bearer $Recipes__Token" https://recipes.example.org/shell/manifest
```

The answer has `"id": "recipes"`, the four screens, the three actions and `mcp.url`, your public URL plus `/mcp`.

Register the service in the shell by following the shell's own documentation; this repo does not cover that side.

## Screens

| Screen | What it shows |
|---|---|
| `home` | The journal: a search box, recent entries, buttons for a new entry and the oven dial |
| `entry` | One entry. Needs the `entry_id` parameter. Opening it counts as a lookup |
| `entry-new` | A form to write an entry. With `entry_id` it edits that entry |
| `oven` | A form to convert degrees to a dial position |

Screens carry an `ETag` and the service answers `304` to a matching `If-None-Match`. An unknown parameter gives 400. An unknown screen or entry gives 404.

## Actions

| Action | Does |
|---|---|
| `entry.save` | Saves a new entry or a new version. The shell can queue it offline |
| `entry.search` | Searches by hybrid mode, up to 20 entries. An empty query returns the most recent entries |
| `dial.convert` | Converts degrees from the form and writes the answer back to the oven screen |

Each action is a signed POST. The body has `action_id`, `name` (the same as in the URL), `screen`, `at`, `context` and `sig`. The service checks the signature with `Shell__ActionKey`, accepts a time `at` within 10 minutes of its own clock, and answers a repeated `action_id` with the first answer and an `Idempotent-Replay: true` header.

A form edit that sends no `data` or `source` keeps what the stored entry has, so editing a dial from the phone does not drop its marks.

The signature code must match the shell's contract; the repo keeps a copy of the contract's test vectors in `tests/Recipes.Tests/fixtures/`. Screen documents are not validated against the shell's schema in this repo's tests, so check a new component with the shell's own checker before relying on it.
