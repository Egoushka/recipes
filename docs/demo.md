A real run of the service, kept as it printed. Commands come from the README quickstart (the `mcp` function is defined there).
Run on 2026-12-08 against main at 25aea71, with the seeded oven dial and no embedding service.

$ curl -fsS http://localhost:5000/healthz
{"status":"ok","entries":1}

$ mcp dial_convert '{"celsius":175}'
data: {"result":{"content":[{"type":"text","text":"{\u0022celsius\u0022:175,\u0022position\u0022:3.5,\u0022set\u0022:4,\u0022between\u0022:[3,4],\u0022measured\u0022:false,\u0022dial_id\u0022:\u0022e_oven-dial\u0022}"}]},"id":1,"jsonrpc":"2.0"}

$ mcp dial_convert '{"celsius":400}'
data: {"result":{"content":[{"type":"text","text":"An error occurred invoking \u0027dial_convert\u0027: 400 \u00B0C is outside the marked range 140-240 \u00B0C; the dial is not extrapolated."}],"isError":true},"id":1,"jsonrpc":"2.0"}

$ curl -fsS -H "Authorization: Bearer $Recipes__Token" http://localhost:5000/stats
{"entries":1,"entries_saved":0,"older_lookups":0,"window_start":null,"window_end":null,"required_entries":10,"required_older_lookups":2,"pass":false,"status":"not_started"}

