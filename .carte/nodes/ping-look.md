---
kind: class
title: PingLook and ScreenEdge
summary: Pulse and fade of a ping over its life, and edge pinning of off-screen points for the cockpit overlay.
anchors:
  - path: src/Core/PingLook.cs
    symbol: PingLook
    lines: [6, 38]
    hash: sha256:b1fecdc6469128dc
    quote: public static class PingLook
  - path: src/Core/PingLook.cs
    symbol: ScreenEdge
    lines: [51, 84]
    hash: sha256:7ca6ef32dd7a794b
    quote: public static class ScreenEdge
tags: [core]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
- `PingLook.Alpha`: 1 when new, down to 0.35 at the end of the lifetime, then to 0 in the last 2 s. `Pulse`: 1.8 times the size when a ping appears, easing to 1 within 0.6 s.
- `ScreenEdge.Pin`: a point in front and inside the margin stays; anything else goes to the inset screen border in its direction, with the angle for an arrow. A point behind the camera is flipped first, because Unity projects it mirrored.
