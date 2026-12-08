---
title: "Configuration"
description: "Every setting, HTTP endpoint, limit and default of the recipes service."
order: 3
section: "Reference"
---

recipes reads standard ASP.NET Core configuration. Use environment variables with a double underscore for the colon (`Recipes__Token` is `Recipes:Token`), or the same keys in `appsettings.json`.

## Settings

| Setting | Default | Meaning |
|---|---|---|
| `Recipes__Token` | none | Bearer token required on `/mcp`, `/shell/*` and `/stats`. Unset or empty closes all three. |
| `Shell__ActionKey` | none | HMAC key shared with the phone shell. Unset refuses every shell action with 403. |
| `Shell__PublicUrl` | `https://recipes.invalid` | Public base URL. The manifest's `mcp.url` is this plus `/mcp`. |
| `Journal__Path` | `/data/recipes.db` | SQLite file. The directory is created if missing. `:memory:` keeps the journal in memory only. |
| `Embeddings__Url` | none | Base URL of an OpenAI-compatible `/v1/embeddings` endpoint. Unset turns meaning search off. |
| `Embeddings__Model` | `default` | Model name sent to the endpoint. |
| `Embeddings__Key` | none | Optional key for the endpoint. |
| `ASPNETCORE_URLS` | ASP.NET default; `http://+:8080` in the image | Where the service listens. |

The service has no TLS of its own. Put it behind a reverse proxy that terminates TLS and set `Shell__PublicUrl` to the public address.

## Endpoints

| Endpoint | Auth | Purpose |
|---|---|---|
| `GET /healthz` | none | `{"status":"ok","entries":N}` |
| `GET /stats` | bearer | Progress of the 14-day test (see below) |
| `/mcp` | bearer | MCP over HTTP, stateless. See [MCP tools](mcp.md) |
| `GET /shell/manifest` | bearer | Integration manifest for the phone shell |
| `GET /shell/screens/{id}` | bearer | A screen: `home`, `oven`, `entry`, `entry-new` |
| `POST /shell/actions/{name}` | bearer and signature | An action: `entry.save`, `entry.search`, `dial.convert` |

A request that carries an `Origin` header is refused with 403, even with the right token. A missing or wrong token gets 401. Both come from the `Switchknife.McpGuard` package.

## Limits on entries

| Field | Rule |
|---|---|
| `kind` | `recipe`, `technique`, `creation` or `config` |
| `title` | 1 to 200 characters |
| `body` | up to 20,000 characters |
| `tags` | up to 20, each up to 40 characters; stored lower-case |
| `data` | a JSON object, up to 8,192 bytes |
| `source` | an `https` URL |

## The oven dial

A `config` entry whose `data.type` is `dial` holds `data.marks`, an object from mark to degrees Celsius, for example `{"1": 140, "2": 150}`. At least two marks. A mark is a whole number from 1 up. Degrees are whole numbers from 50 to 400 and must rise with the mark. `data.measured` says whether you measured them on your oven. The newest dial entry is used for conversion.

## The 14-day test

`GET /stats` and the `journal_stats` tool report whether the journal is being used. The window starts when you save your first entry (the seeded oven dial does not count) and lasts 14 days. It passes when at least 10 entries are saved in the window and at least 2 lookups in the window hit an entry that was at least 24 hours old at the time. A lookup is an `entry_get` call or opening an entry screen in the shell. `status` is `not_started`, `running`, `passed` or `failed`. The README calls both numbers starting values to calibrate.

## Search

`mode` is `hybrid` (default), `text` or `meaning`. `limit` is clamped to 1 to 50. Hybrid fuses the text and meaning rankings with reciprocal rank fusion. With no embedding service, hybrid answers by text and reports `mode_used` as `text`. On start the service embeds entries that have no vector yet and logs how many are still missing.

## Build and test

```bash
dotnet build recipes.slnx -c Release
dotnet test recipes.slnx -c Release --no-build
dotnet format recipes.slnx --verify-no-changes
```
