# AmstradCPCemu

An emulator of the Amstrad CPC 464, 664 and 6128, written in Forth for [FORTH/Sigma](https://github.com/fukuyori/ForthSigma) (0.15.2 or later, the full version). Work in progress: the plan is [docs/PLAN.md](docs/PLAN.md) (in Japanese). [日本語](README.ja.md)

Stages 1-5 of 7 are done: the machine starts and runs BASIC, draws its picture, makes its sound, loads tapes, snapshots and ZIP files, and AMSDOS reads and writes discs (no window yet). From the repository root:

```
sigma emu/cpc/tests/run.fs
sigma emu/cpc/tests/boot.fs --6128 200 screen.ppm
```

The machine: [docs/emu/cpc](docs/emu/cpc/README.md). The Z80 CPU in `emu/z80` comes from ForthSigma (`90aa028`, through SG-1000M3emu) with two small additions for the CPC: [docs/emu/z80](docs/emu/z80/README.md).

The ROMs of Amstrad (OS, BASIC and AMSDOS) are included, with Amstrad's permission for use with emulators: see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). No games are included. MIT License (it does not cover the ROMs).
