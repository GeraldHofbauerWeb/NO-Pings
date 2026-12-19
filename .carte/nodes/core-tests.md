---
kind: test
title: Core tests
summary: "xunit tests of the Unity-free core: hover rule, distance, bindings and binding lists, ping book, wire format, press tracker, roster, look, contexts and the cockpit pick (154 tests)."
anchors:
  - path: tests/CoreTests.cs
  - path: tests/BindingTests.cs
  - path: tests/PingBookTests.cs
  - path: tests/WireTests.cs
  - path: tests/PressTrackerTests.cs
  - path: tests/RosterTests.cs
  - path: tests/LookTests.cs
  - path: tests/ContextTests.cs
tags: [test]
updated: 2026-12-19T22:55:55Z
author: claude
---

## What
Run with `scripts/build.sh` (through lowcpu). They need no game files, so CI can run them later.
