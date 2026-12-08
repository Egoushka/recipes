---
title: "How it works"
description: "The parts of the recipes service, how entries are versioned and how search combines words and meaning."
order: 6
section: "Concepts"
---

recipes is one ASP.NET Core process with one SQLite file. This page names the parts and the rules that decide what you see.

## The parts

- **Storage** keeps entries, their versions, lookups and the answers to shell actions in the SQLite file. On first start it seeds the oven dial entry `e_oven-dial`.
- **Domain** validates input against the limits in [Configuration](configuration.md) and does the dial arithmetic.
- **Search** finds entries by text and by meaning and fuses the two.
- **MCP tools** and **shell endpoints** are thin callers of the same journal code, so a save from an assistant and a save from the phone take the same path.

## Versions

A save with no `id` creates an entry at version 1. A save with an `id` adds a version and needs `baseVersion`, the version the caller read. If the entry has moved on, the save is refused as a conflict. That is optimistic concurrency: two devices never silently overwrite each other. Old versions stay readable through `entry_get`.

## Search

Text search uses SQLite full-text search. Meaning search sends your query and each entry's text (the first 6,000 characters) to the embedding endpoint you configured and compares vectors. Hybrid takes the best 50 from each and merges them with reciprocal rank fusion, a method that rewards entries ranked well in either list.

If an entry is saved while the embedding service is down, it is stored without a vector. The next start embeds the ones that are missing and stops when a round makes no progress, so a service that stays down is not hammered.

## The oven dial

A dial maps marks to degrees. To convert, the service finds the two marks whose degrees surround your temperature and interpolates between them. The position is a decimal such as 3.5, and `set` is the nearest whole mark. Outside the lowest and highest degrees the service refuses instead of guessing. Gas ovens run 10 to 20 degrees off the printed scale, so measure yours with a thermometer and save the result as a new version with `measured` set to `true`.

## Safety of the endpoints

`/mcp`, `/shell/*` and `/stats` go through `Switchknife.McpGuard`: a bearer token is required and a request with an `Origin` header is refused, which keeps a web page in a browser from calling a local service. Shell actions are also signed with HMAC and must be fresh. `/healthz` is open and reveals only the entry count.
