# AmstradCPCemu

An emulator of the Amstrad CPC 464, 664 and 6128, written in Forth for [FORTH/Sigma](https://github.com/fukuyori/ForthSigma) (0.15.2 or later, the full version). Work in progress: the plan is [docs/PLAN.md](docs/PLAN.md) (in Japanese). [日本語](README.ja.md)

Stages 1-6 of 7 are done: the machine starts and runs BASIC, draws its picture, makes its sound, loads tapes, snapshots and ZIP files, AMSDOS reads and writes discs, and it plays in a window with sound, keys and gamepads. Stage 7 (checks and documents) is under way: 14 games reach their title or game screen, and a picture takes 3.9-4.9 ms on an Apple M5 (a real one lasts 20 ms). From the repository root:

```
sigma emu/cpc/play.fs game.dsk
sigma emu/cpc/play.fs --464 game.cdt
sigma emu/cpc/tests/run.fs
sigma emu/cpc/tests/run-play.fs
sigma emu/cpc/tests/boot.fs --6128 200 screen.ppm
sigma emu/cpc/bench/speed.fs game.dsk
```

To make a stand-alone executable with SAVESYS, run the commands below. The result is `dist/cpc` (`dist/cpc.exe` on Windows). The seven ROMs are inside it, so it needs no other file. It runs only on the same operating system and CPU as the sigma that made it.

```
sigma scripts/build-exe.fs [FILE]
dist/cpc game.dsk
```

The keys, the options and the machine: [docs/emu/cpc](docs/emu/cpc/README.md) (F2 stop, F5 power on again, F6 next disc or tape, F9 fast, Esc quit; the joystick on the keypad and gamepads). The Z80 CPU in `emu/z80` comes from ForthSigma (`90aa028`, through SG-1000M3emu) with two small additions for the CPC: [docs/emu/z80](docs/emu/z80/README.md).

The ROMs of Amstrad (OS, BASIC and AMSDOS) are included, with Amstrad's permission for use with emulators: see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). No games are included. MIT License (it does not cover the ROMs).
