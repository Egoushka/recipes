---
title: "Quickstart"
description: "Build recipes from a clone or run the container image, then check that it answers and call one MCP tool."
order: 2
section: "Get started"
---

This page takes you from nothing to a running service that has answered a request.

## Requirements

- The .NET 10 SDK (the project targets `net10.0`), or Docker.
- `openssl` and `curl`, only for the commands below.
- An optional OpenAI-compatible embeddings endpoint, for search by meaning. You can add it later.

## Install

No NuGet package or binary download exists. Pick one of two routes.

### Run from a clone

```bash
git clone https://github.com/Egoushka/recipes.git
cd recipes
```

### Build the container image

```bash
git clone https://github.com/Egoushka/recipes.git
cd recipes
docker build -t recipes .
```

The release workflow also publishes `ghcr.io/egoushka/recipes` on version tags (`0.1.0` and `0.1`) for `linux/amd64` and `linux/arm64`. Whether that package is public is not verified; building the image yourself always works.

## First run

Create two secrets and tell the service where to keep its database.

```bash
export Recipes__Token="$(openssl rand -hex 32)"
export Shell__ActionKey="$(openssl rand -hex 32)"
export Shell__PublicUrl="https://recipes.example.org"
export Journal__Path="$PWD/recipes.db"
dotnet run --project src/Recipes
```

With Docker, mount a volume for the database. The image runs as a non-root user with uid 1654, so the volume must be writable by that uid.

```bash
docker run --rm -p 8080:8080 \
  -e Recipes__Token -e Shell__ActionKey -e Shell__PublicUrl \
  -v recipes-data:/data recipes
```

`dotnet run` listens on the ASP.NET Core default, `http://localhost:5000`, unless you set `ASPNETCORE_URLS`. The image listens on port 8080.

## Check that it worked

In a second terminal (use port 8080 for the container):

```bash
curl -fsS http://localhost:5000/healthz
```

You should see `{"status":"ok","entries":1}`. The one entry is the seeded oven dial.

Now call a guarded endpoint with your token:

```bash
curl -fsS -H "Authorization: Bearer $Recipes__Token" http://localhost:5000/stats
```

The answer is a JSON object with `entries`, `entries_saved`, `older_lookups`, `required_entries`, `required_older_lookups`, `pass` and `status`. The same request without the header returns 401.

To call a tool, point an MCP client at `http://localhost:5000/mcp` with the same bearer header and call `dial_convert` with `celsius` set to `175`. The seeded dial answers with a position between marks 3 and 4. See [MCP tools](mcp.md).

## Next steps

- Set the embeddings variables to turn on search by meaning: [Configuration](configuration.md).
- Connect it to the phone shell: [Phone shell](shell.md).
