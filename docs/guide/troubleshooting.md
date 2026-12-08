---
title: "Troubleshooting"
description: "Fixes for the failures the recipes service can produce, from 401 and 403 to refused saves and missing meaning search."
order: 7
section: "Reference"
---

Each heading is what you see. Responses quoted here come from the service's code.

## Every request to /mcp, /shell or /stats returns 401

The bearer token is missing or wrong. A request with no token or a wrong one gets 401. When `Recipes__Token` is unset or empty, those three paths are closed and refuse every request (the exact status in that case is not verified).

Set `Recipes__Token`, restart, and send `Authorization: Bearer <token>`. `/healthz` needs no token, so it still answers.

## A request with the right token returns 403

The request carries an `Origin` header. The guard refuses it even with a valid token, because browsers add `Origin` and the endpoints are not meant for web pages. Call from a server-side or command-line MCP client, or remove the header.

## A shell action returns 403

Three causes, in this order of likelihood:

- `Shell__ActionKey` is unset or differs from the key in the shell. Every action is refused when it is unset.
- The signature does not match: the shell and the service sign with different rules. The repo keeps the contract's test vectors in `tests/Recipes.Tests/fixtures/signature-vectors.json`.
- The signed time `at` is more than 10 minutes from the server's clock. Fix the clock on the phone or the server.

## A shell action returns 400 "action_id, name (matching the URL), screen, at and context are required."

The body is missing one of those fields, or `name` in the body differs from the name in the URL. `Body must be a JSON object.` means the body was not a JSON object.

## Search by meaning fails with "Meaning search is unavailable"

`mode` was `meaning` and the service has no embedding endpoint (`No embedding service is configured.`) or the endpoint did not answer (`The embedding service did not answer.`).

Set `Embeddings__Url` (and `Embeddings__Model`, `Embeddings__Key` if needed) to an OpenAI-compatible `/v1/embeddings` endpoint and restart. Or use `hybrid`, which falls back to text.

## Hybrid search says mode_used is "text"

The embedding service is not configured or did not answer, so the answer is text only. Check the `Embeddings__*` settings and that the endpoint is reachable from the service. Entries saved while it was down are embedded at the next start; the log line `Embedding reindex finished, N entries still without a vector.` tells you how many are left.

## entry_save fails with "Conflict"

The entry changed after you read it: `Conflict: the entry is at version N, you based this on M. Read it again and redo the edit.` Call `entry_get` again, apply your change to the current text and save with the new `version` as `baseVersion`. In the shell the message is "This entry changed elsewhere", with status 409.

## entry_save fails with "Not saved"

A field broke a rule. The message lists each one as `path: message`:

- `Kind must be one of: recipe, technique, creation, config.`
- `Title must be 1-200 characters.`
- `Body must be at most 20000 characters.`
- `At most 20 tags.` and `A tag is at most 40 characters.`
- `Data must be at most 8192 bytes of JSON.`
- `Source must be an https URL.`
- `Send the version this edit is based on.` when `id` is given without `baseVersion`.
- `No entry has this id.` when `id` does not exist.

Fix the field and save again. For a dial, see the next entry.

## A dial config is refused

`data.marks` must hold at least two marks: `Give at least two marks as an object such as {"1": 140, "2": 150}.` A mark is a whole number from 1 up (`A mark is a whole number from 1 up.`), degrees are whole numbers from 50 to 400, and degrees must rise with the mark (`Degrees must rise with the mark: ...`).

## dial_convert says the temperature is outside the marked range

The dial is not extrapolated. Convert a temperature between the lowest and highest degrees of the marks, or add marks to the dial config with a new version.

## dial_convert says "No dial config exists" or "The dial config is invalid"

No `config` entry with `data.type` `dial` exists, or the newest one breaks the rules above. Save a valid dial entry. The newest one wins.

## The service cannot open its database

The service creates the folder for `Journal__Path` and the SQLite file, so the process needs write access there. In the container image the process runs as uid 1654 and the database lives in `/data/recipes.db`: mount a volume at `/data` that this uid can write. The exact error text is not verified.

## The manifest points to the wrong address

`mcp.url` in `/shell/manifest` is `Shell__PublicUrl` plus `/mcp`. When unset it is `https://recipes.invalid`. Set `Shell__PublicUrl` to the address clients reach.

## Report a problem

If none of the above matches, open an issue at [github.com/Egoushka/recipes/issues/new/choose](https://github.com/Egoushka/recipes/issues/new/choose). Include:

- the version (image tag or commit) and your operating system,
- the request or command and the full response,
- the service log around the failure.

Remove your token and action key from anything you paste.
