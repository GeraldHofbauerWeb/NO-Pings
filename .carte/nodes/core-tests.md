---
kind: test
title: Core tests
summary: "xunit tests of the Unity-free core: hover rule, distance, bindings, ping book, wire format, press tracker, roster, look (123 tests)."
anchors:
  - path: tests/CoreTests.cs
  - path: tests/PingBookTests.cs
  - path: tests/WireTests.cs
  - path: tests/PressTrackerTests.cs
  - path: tests/RosterTests.cs
  - path: tests/LookTests.cs
tags: [test]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
Run with `scripts/build.sh` (through lowcpu). They need no game files, so CI can run them later.
