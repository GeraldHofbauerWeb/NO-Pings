# NO-Pings: notes for Claude sessions

NO-Pings is a BepInEx mod for **Nuclear Option**, a commercial combat flight simulator. It adds tactical pings,
wingmen, waypoints and a measuring line to the in-game map. Everything in this repo is game content: words like
"target", "enemy" or "designate" name things inside the video game.

- **Plan and decisions:** `docs/plan.md`. Read it first and keep its decision table current.
- **Language:** English everywhere (code, comments, docs, commits), like NO-Commander. The chat with Gerry about this
  project is English too.
- **Builds and tests:** always through `~/.claude/scripts/lowcpu`, e.g. `~/.claude/scripts/lowcpu scripts/build.sh`.
  `scripts/make-refs.sh` makes `lib/refs/` from the installed game first (and after every game update).
- **No real Steam IDs in the repo:** the tests take theirs from `tests/TestIds.cs`. To run them with real accounts, set
  `NOPINGS_TEST_ID_GERRY` and `NOPINGS_TEST_ID_SEB`; without them they use made-up IDs.
- **carte map:** the repo keeps a carte map in `.carte/` (the `carte` MCP server is registered for this folder). Update
  it when you understand or change a part of the code (see the carte skill).
- **Never call Rider/JetBrains MCP tools** from the terminal.
- **Never send a Mirage message to a server that has not said hello.** An unknown message gets a vanilla server to
  kick, then auto-ban, the client.
- **Untouchable without Gerry's or Seb's go:** Gerry's game install (read files only; don't start the game) and the
  io-main server.
- **NO-Commander** (`../NO-Commander`) uses this mod through `PingApi`; changes to that API need a matching change there.
