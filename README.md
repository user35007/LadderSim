# LadderSim

An original Unity (4.5.4f1) recreation of the classic LogixPro-500 PLC
simulator training environment: a pure-C# SLC-500 ladder-logic engine,
animated process simulations, and a LogixPro-style graphical ladder
editor with 1:1-matched Win9x-era chrome.

## What is in here

- `Assets/Scripts/Engine/` — pure C# PLC engine: SLC addresses, memory,
  ladder model, RSLogix 500 `.rsl` ASCII codec (parse + write), scan
  executor (BST/NXB/BND branches, TIM/RTO/TOF, CTU/CTD/RES, CMP/LIM,
  MCR, JMP/LBL/JSR), and built-in lab programs.
- `Assets/Scripts/Sim/` — process physics (silo belt/fill/level,
  sliding door with limit switches), coupled to PLC I/O.
- `Assets/Scripts/Unity/` — IMGUI glue: Win9x-style menu/toolbar/MDI
  chrome, graphical ladder canvas, silo and door process canvases.
- `tests/LadderSim.Tests/` — dotnet unit harness for the engine (83 tests).
- `Build/` — the built Windows standalone player.

## Building

Requires Unity 4.5.4f1 (toolchain the project targets; conservative
C# only — no string interpolation, no null-conditional operators).

```
Unity.exe -quit -batchmode -projectPath . -executeMethod PlayerBuild.BuildWindows
```

The build step also re-imports the sim artwork (uncompressed, no mips,
point filter) and patches the player manifest to declare DPI awareness,
so the window renders 1:1 on scaled displays instead of being
bitmap-stretched by the desktop compositor.

## Tests

```
dotnet run --project tests/LadderSim.Tests -c Release
```

## Notes

- UI chrome metrics and process artwork were measured from reference
  captures of the original application for pixel-level parity; the
  door/silo artwork frames are converted from the documentation GIFs
  shipped with the original simulator and are used here for a personal
  recreation.
- Runtime debug flags for headless verification: `-autostart`,
  `-doordemo`, `-silolab`, `-telemetry`, `-capture`.
