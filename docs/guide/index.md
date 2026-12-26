---
title: "recipes"
description: "A cooking journal service with versioned entries, text and meaning search, an MCP endpoint and a phone-shell integration."
order: 1
section: "Get started"
---

recipes is a small service that keeps a cooking journal: recipes, techniques, things you made up, and numbers for a tool such as an oven dial. You reach it from an AI assistant over MCP (Model Context Protocol, the way assistants call tools) or from a phone shell app that reads its manifest (the one I use is not published).

## Who it is for

Someone who cooks, wants their own notes in one place, and wants an assistant to read and write that place. It runs as one process with one SQLite file, so you host it yourself.

## What it keeps

An **entry** has a kind, a title, a Markdown body, tags, optional JSON data and an optional source URL. The kinds are `recipe`, `technique`, `creation` (something you made up) and `config` (numbers for a tool). Every save adds a **version**; old versions stay readable.

The first entry is `e_oven-dial`: marks 1 to 9 on a gas oven dial mapped to degrees Celsius. It is the generic gas-mark scale, flagged `measured: false` because it is not measured on your oven.

## How it works

One ASP.NET Core process (.NET 10) and one SQLite file. The MCP tools and the shell endpoints call the same journal code, so a save from the phone and a save from an assistant take the same path. Search runs by words (SQLite full-text search) and by meaning (embeddings from an OpenAI-compatible endpoint you configure), and combines both rankings. See [How it works](how-it-works.md).

## What it is not

- Not a recipe importer: there is no import from a link, no photos or voice, and no cook log with ratings.
- Not multi-user: one bearer token guards the whole service.
- Not a built-in embedding service: meaning search needs one you provide. Without it, search answers by text and says so.
- Not Native AOT: it runs as a normal .NET process.

## Where to go next

- [Quickstart](quickstart.md): run it and save your first entry.
- [Configuration](configuration.md): every setting and endpoint.
- [MCP tools](mcp.md): the five tools an assistant can call.
- [Troubleshooting](troubleshooting.md): the failures the code can produce.

## Report a problem

Open an issue at [github.com/Egoushka/recipes/issues/new/choose](https://github.com/Egoushka/recipes/issues/new/choose). Include the version (the image tag or commit), your operating system, the exact request or command, and the full response or log output. Remove your token and action key first.
