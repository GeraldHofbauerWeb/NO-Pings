---
kind: class
title: PingWire
summary: "The wire format: one printable ASCII line with the prefix NOP1 for hello, hello-ack, ping, remove, clear, waypoint, wingman request, answer, unfriend and take-back; strict decoding that never throws."
anchors:
  - path: src/Core/PingWire.cs
    symbol: PingWire
    lines: [118, 557]
    hash: sha256:de0ded75cd6b92e6
    quote: public static class PingWire
tags: [core, network]
updated: 2026-12-21T00:32:53Z
author: claude
---

## What
```
NOP1|H|0.2.0                          hello
NOP1|A|0.2.0                          hello-ack
NOP1|P|sender|id|G|x|z|0|ageMs        ground ping
NOP1|P|sender|id|T|x|z|unitId|ageMs   target designation
NOP1|R|sender|id                      remove
NOP1|C|sender                         clear
```
Rejected with a reason: unknown versions or types, wrong field counts, signs, leading zeros, bad or huge coordinates, a target without a unit, over 1000 bytes, non-printable bytes.

## Why
Pings carry their age, not a time stamp, because clocks differ between clients. The sender is in the payload so a server relay (phase 4) can forward other players' pings; over Steam it must equal the transport's sender.

**0.3.0:** five more lines, strictly decoded: `NOP1|W|sender|id|W or L|number|x|z|G or 0..30000|unit|ageMs` (waypoint or follow; a follow needs a unit, a waypoint must have none), `F|sender` (wingman request), `K|sender|1/0` (answer), `U|sender` (unfriend), `X|sender` (take back my waypoints).

**0.4.0:** lines S (server ping: id, source M/A/O, kind, position, unit, TTL ms, age ms, label), Q (removed), E (clear a source) from the server; M (wingman list), T (Team switch), V (current and done waypoints) from clients; labels cleaned to printable ASCII without '|', at most 48.

## 0.7.0
- `D` line (phase 8): `NOP1|D|sender|id|metres`, whole metres 200 to 20000 (`R` is the remove line). 0.4-0.6 decoders answer "unknown type D".
- `L` (phase 9): still decoded to a waypoint message with `PingKind.Follow` (no error), dropped by the receivers; `Encode` throws for the follow kind, so it is never sent.

## 0.18.0 (phase 29)
`NOP1|O|sender|1..4`, the sender's player colour (`WireType.PlayerColour`, `ColourIndex` 0 to 3); older decoders answer "unknown type O".
