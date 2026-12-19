---
kind: test
title: Core tests
summary: "xunit tests of the Unity-free core: rules, distance, bindings (lists, Mod, direct), ping book and limits, wire, press tracker, roster, look, contexts, cockpit pick, ping list and steppers (189 tests)."
anchors:
  - path: tests/CoreTests.cs
  - path: tests/BindingTests.cs
  - path: tests/PingBookTests.cs
  - path: tests/WireTests.cs
  - path: tests/PressTrackerTests.cs
  - path: tests/RosterTests.cs
  - path: tests/LookTests.cs
  - path: tests/ContextTests.cs
  - path: tests/TabTests.cs
tags: [test]
updated: 2026-12-19T23:24:02Z
author: claude
---

## What
Run with `scripts/build.sh` (through lowcpu). They need no game files, so CI can run them later.
