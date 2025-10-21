# `T1InvRec.Tests` — xUnit project

This **project** is the only test assembly. It references `Sim`, `Data`, `Net`, `Platform`.

`TestPaths` points at the repo’s `content/T1InvRec` so tests use the same pack as the game.

If a test needs rendering or a window, that’s a sign the logic belongs in Sim/Data instead — or it isn’t a unit test yet.
