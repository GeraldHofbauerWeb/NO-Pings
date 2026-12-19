---
kind: class
title: PingWire
summary: "The wire format: one printable ASCII line with the prefix NOP1 for hello, hello-ack, ping, remove and clear; strict decoding that never throws."
anchors:
  - path: src/Core/PingWire.cs
    symbol: PingWire
    lines: [50, 257]
    hash: sha256:6e775e61a4f65eaf
    quote: public static class PingWire
tags: [core, network]
updated: 2026-12-19T22:26:13Z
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
