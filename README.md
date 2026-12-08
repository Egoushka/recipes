<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/banner-dark.svg">
  <img alt="recipes: A small cooking journal service: save recipes, techniques, your own variations and equipment settings, find them again by words or meaning, from a phone app or an AI assistant." src=".github/readme/banner-light.svg" width="100%">
</picture>

<p>
  <a href="https://github.com/Egoushka/recipes/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/Egoushka/recipes/actions/workflows/ci.yml/badge.svg"></a>
  <a href="https://github.com/Egoushka/recipes/pkgs/container/recipes"><img alt="Container image: ghcr.io/egoushka/recipes" src="https://img.shields.io/badge/image-ghcr.io-5f5a51"></a>
  <a href="LICENSE"><img alt="Licence: MIT" src="https://img.shields.io/badge/licence-MIT-5f5a51"></a>
</p>

A small cooking journal service: save recipes, techniques, your own variations and equipment settings, find them again by words or meaning, from a phone app or an AI assistant.

<!-- readme:status:start -->
**Active**. I work on it this month.
<!-- readme:status:end -->

I started cooking seriously and kept asking the same questions ("what is mark 5 on my oven dial, in degrees?") with nowhere to write my own variations. Recipe managers store recipes; I wanted a place for my own notes that an assistant can also read and write. This service keeps **entries** of four kinds: `recipe`, `technique`, `creation` (something I made up) and `config` (numbers for a tool, such as an oven dial). Each save adds a version; old versions stay readable.

The first entry is the oven dial: marks 1-9 mapped to degrees Celsius, seeded with the generic gas-mark scale and flagged as not measured on my oven.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/readme/demo-dark.svg">
  <img alt="Terminal recording: the oven dial answers 175 °C and refuses 400 °C: one real run from docs/demo.md" src=".github/readme/demo-light.svg">
</picture>

<sub>One real run, kept in <a href="docs/demo.md">docs/demo.md</a>: the seeded oven dial answers 175 °C with a position between marks 3 and 4, and refuses 400 °C because it is outside the marked range.</sub>

## Quickstart

You need the .NET 10 SDK, `git` and `curl`. This clones the repository, starts the service on `localhost:5000` with a
throwaway database and two random keys, and asks it for the oven dial over MCP (the way an assistant would).

```bash
git clone --depth 1 https://github.com/Egoushka/recipes && cd recipes
export Recipes__Token="$(head -c 32 /dev/urandom | base64)"
export Shell__ActionKey="$(head -c 32 /dev/urandom | base64)"
export Shell__PublicUrl="http://localhost:5000"
export Journal__Path="$PWD/recipes.db"
export ASPNETCORE_URLS="http://localhost:5000"
dotnet run --project src/Recipes > recipes.log 2>&1 &
for i in $(seq 1 90); do curl -fs http://localhost:5000/healthz > /dev/null && break; sleep 2; done
curl -fsS http://localhost:5000/healthz
mcp() { curl -fsS -H "Authorization: Bearer $Recipes__Token" -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' http://localhost:5000/mcp -d "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"$1\",\"arguments\":$2}}" | grep '^data:'; }
mcp dial_convert '{"celsius":175}'
```

The last line prints the MCP reply, whose text holds `position` 3.5, `set` 4 and `between` marks 3 and 4 (quotes inside
it are written as `\u0022`). Stop the service with `kill %1`.
The tests are `dotnet test recipes.slnx`; the image is built with `docker build -t recipes .`.

## What it does

- Finds entries by plain text (SQLite full-text search) and by meaning (embeddings from any OpenAI-compatible endpoint), and combines both ranks. With no embedding service it answers with text results and says so.
- Converts degrees to a position on the oven dial by interpolating between the two nearest marks. It refuses temperatures outside the marked range instead of guessing.
- Speaks MCP (Model Context Protocol, the way assistants call tools) at `/mcp`: `entry_search`, `entry_get`, `entry_save`, `dial_convert`, `journal_stats`.
- Serves screens and actions for the [approvals](https://github.com/Egoushka/approvals) phone shell through its integration manifest at `/shell/manifest`.
- Counts its own usefulness: `GET /stats` shows entries saved and lookups of older entries against a 14-day test (at least 10 entries and 2 lookups of an entry more than a day old; both numbers are starting values to calibrate).

```mermaid
flowchart LR
  phone[Phone shell] -->|screens, signed actions| svc[recipes]
  agent[AI assistant] -->|MCP tools| svc
  svc --> db[(SQLite file)]
  svc -.->|optional| emb[Embedding endpoint]
```

## What it does not do

- It does not import a recipe from a link, take photos or voice, or keep a cook log with ratings yet. A cook you want
  to keep is an entry of kind `creation` for now ([spec](docs/specs/2026-11-01-journal-v0.1.md), "Scope").
- It has no accounts. One bearer token (`Recipes__Token`) guards `/mcp`, `/shell` and `/stats`; unset, they are closed.
- It does not guess on the dial: a temperature outside the marked range is refused, not extrapolated.
- It does not compute embeddings itself. Search by meaning needs an OpenAI-compatible endpoint you provide; without one,
  every search answers from text and says so.
- It is not a hosted service: you run the container or the .NET project, and the data is one SQLite file.

## Install

The release is a container image for linux/amd64 and linux/arm64. Try it with a throwaway database:

```bash
docker run -d --name recipes --tmpfs /data:uid=1654 -p 8080:8080 ghcr.io/egoushka/recipes:latest
curl -fsS http://localhost:8080/healthz   # {"status":"ok","entries":1}
```

For a database that survives, mount a volume at `/data` that uid 1654 can write, and set the settings in the table below. `docker run --rm ghcr.io/egoushka/recipes:latest --version` prints the version.

If something does not work, run `docker run --rm ghcr.io/egoushka/recipes:latest doctor` (from a checkout: `dotnet run --project src/Recipes -- doctor`). It prints a markdown report of the version, platform, which settings are set (never their values) and a few checks, with secrets and private addresses removed, and sends nothing anywhere. Paste it into a bug report. It exits 1 when a check fails.

## Configuration

| Setting | Meaning |
|---|---|
| `Recipes__Token` | Bearer token required on `/mcp`, `/shell/*` and `/stats`. Unset closes them. |
| `Shell__ActionKey` | HMAC key shared with the shell; unset refuses every action. |
| `Shell__PublicUrl` | Public base URL; the manifest's `mcp.url` is this plus `/mcp`. |
| `Journal__Path` | SQLite file. The image uses `/data/recipes.db`. |
| `Embeddings__Url`, `Embeddings__Model`, `Embeddings__Key` | Optional. Base URL of an OpenAI-compatible `/v1/embeddings` endpoint. |

## How it works

One ASP.NET Core process, one SQLite file. Storage, validation and search live in `src/Recipes/{Storage,Domain,Search}`; the MCP tools and the shell endpoints are thin callers of the same `JournalService`, so a save from the phone and from an assistant take the same path. The design, acceptance checks and decisions are in [the v0.1 spec](docs/specs/2026-11-01-journal-v0.1.md).

Docs: [hrabovskyi.online/projects/recipes/docs/](https://hrabovskyi.online/projects/recipes/docs/).

Not here yet: import from a link, photos and voice, a cook log with ratings, Native AOT (see decision 3 in the spec).

## Help and feedback

- **Something broke or surprised you:** [open an issue](https://github.com/Egoushka/recipes/issues/new/choose). The bug
  form asks for the output of `recipes doctor`, which names the settings that are set and never their values; read it
  before you paste.
- **A question or an idea:** [Discussions](https://github.com/Egoushka/recipes/discussions), or an issue.
- **A security problem:** follow the [security policy](.github/SECURITY.md), not a public issue.

## Licence

MIT. See [LICENSE](LICENSE).

<!-- readme:footer:start -->
---

<sub>Made by [Yehor Hrabovskyi](https://hrabovskyi.online) · [MIT licence](LICENSE).</sub>
<!-- readme:footer:end -->
