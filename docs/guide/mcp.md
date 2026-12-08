---
title: "MCP tools"
description: "The five tools the recipes MCP endpoint offers, their arguments, answers and errors."
order: 4
section: "Reference"
---

The service speaks MCP over HTTP at `/mcp` in stateless mode. Send `Authorization: Bearer <Recipes__Token>` and no `Origin` header. In an MCP client that supports HTTP servers, set the URL to your public address plus `/mcp` and the bearer header to your token.

Every tool answers with one JSON text. A failure comes back as an MCP tool error with a message. Time stamps are ISO 8601.

| Tool | Reads or writes | Purpose |
|---|---|---|
| `entry_search` | reads | Find entries by words and meaning |
| `entry_get` | reads | One entry and its version list |
| `entry_save` | writes | Create an entry or add a version |
| `dial_convert` | reads | Degrees Celsius to a dial position |
| `journal_stats` | reads | Progress of the 14-day test |

## entry_search

Finds entries and returns the best first.

| Argument | Type | Default | Meaning |
|---|---|---|---|
| `query` | string | required | What to look for, in plain words |
| `kind` | string | none | Only `recipe`, `technique`, `creation` or `config` |
| `mode` | string | `hybrid` | `hybrid`, `text` or `meaning` |
| `limit` | integer | 10 | How many hits, clamped to 1 to 50 |

The answer has `mode_used` and `hits`. `hybrid` falls back to `text` when no embedding service answers, and `mode_used` then says `text`.

Errors:

- `mode must be hybrid, text or meaning.`
- `Meaning search is unavailable: ...` when `mode` is `meaning` and the embedding service is not configured or did not answer.

## entry_get

| Argument | Type | Meaning |
|---|---|---|
| `id` | string | Entry id, for example `e_oven-dial` |

The answer has `entry` and `versions`, a list of `version`, `title` and `saved_at`. A call counts as a lookup in the 14-day test. An unknown id gives `No entry has id '<id>'.`

## entry_save

Creates an entry, or adds a version to an existing one.

| Argument | Type | Meaning |
|---|---|---|
| `kind` | string | `recipe`, `technique`, `creation` or `config` |
| `title` | string | 1 to 200 characters |
| `body` | string | Markdown, up to 20,000 characters |
| `tags` | string list | Up to 20, stored lower-case |
| `data` | JSON object | Up to 8 KB. A `config` with `type` `dial` holds `marks`, for example `{"1": 140}` |
| `source` | string | An `https` URL the entry came from |
| `id` | string | Entry to add a version to. Leave out to create |
| `baseVersion` | integer | The version you read. Required with `id` |

To edit, call `entry_get`, change what you need, and pass the entry's `id` and the `version` you read as `baseVersion`. If someone saved in between, the save is refused so two devices never overwrite each other.

Errors:

- `Conflict: the entry is at version N, you based this on M. Read it again and redo the edit.`
- `Not saved: <path>: <message>; ...` for invalid fields, such as `title: Title must be 1-200 characters.` or `version: Send the version this edit is based on.`
- `id: No entry has this id.` (inside the `Not saved` message) when `id` does not exist.

## dial_convert

Turns degrees Celsius into a position on the newest dial config, or the one named.

| Argument | Type | Default | Meaning |
|---|---|---|---|
| `celsius` | number | required | Temperature in degrees Celsius |
| `dialId` | string | newest dial | Id of a dial config entry |

The answer has `celsius`, `position` (interpolated between the two nearest marks), `set` (the nearest whole mark), `between` (the two marks), `measured` and `dial_id`. For example, 175 on the seeded dial gives a position between marks 3 and 4, because they are 170 and 180 degrees.

Errors:

- `<n> °C is outside the marked range <low>-<high> °C; the dial is not extrapolated.`
- `No dial config exists.`
- `The dial config is invalid: ...`

## journal_stats

Takes no arguments. Returns the same JSON as `GET /stats`; see [the 14-day test](configuration.md#the-14-day-test).
