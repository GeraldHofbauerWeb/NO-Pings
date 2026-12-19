---
kind: class
title: PeerRoster
summary: "Which teammates run the mod: hellos with back-off, modded on a hello or ack, silent after the last unanswered hello, leavers reported."
anchors:
  - path: src/Core/PeerRoster.cs
    symbol: PeerRoster
    lines: [22, 111]
    hash: sha256:724966a1970ea0e6
    quote: public sealed class PeerRoster
tags: [core, network]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
Fed the current teammates once a second and what arrives. Hellos at 0, 3, 7, 20 and 60 s, then 10 s for an answer; a silent teammate still counts as modded when he says hello later. A player who leaves and comes back is greeted again.

Also here: `RateLimiter`, a token bucket per sender (burst 20, then 5 per second).
