# ADR 0005: Shared Runtime Target Framework

- **Status:** Accepted for the new shared SDK; loader profiles remain separate.
- **Date:** 2026-11-30

## Context

The existing projects use more than one .NET target. The PEAK BepInEx project and R.E.P.O. BepInEx project target `netstandard2.1`; the Stardew SMAPI project targets `net6.0`. The base SDK should be reusable without forcing existing projects to change.

## Decision

Target the loader-independent shared protocol/runtime library at `netstandard2.1`. Keep game-loader bootstrap projects separate and allow newer loader projects to reference the shared library. The first concrete loader profile will be selected when the first test game is chosen.

The test harness may target a modern .NET runtime independently of the shipping SDK target.

## Consequences

- Unity/BepInEx projects already using .NET Standard 2.1 can consume the shared library.
- .NET 6+ SMAPI projects can reference the same shared library.
- Loader/game API references must not leak into the shared SDK.
- Dependencies must be checked for .NET Standard 2.1 compatibility.
- This decision applies only to new base-mod work; existing PEAK, R.E.P.O. and Stardew projects remain untouched.

## Evidence

- `spectrum-PEAK-mod/src/Spectrum.PEAK/Spectrum.PEAK.csproj` targets `netstandard2.1`.
- `spectrum-REPO-mod/src/SpectrumRepoMod.csproj` targets `netstandard2.1`.
- `spectrum-stardew-mod/SpectrumStardewMod.csproj` targets `net6.0`.
