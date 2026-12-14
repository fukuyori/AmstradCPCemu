# Amstrad CPC 464, 664 and 6128 (written in Forth)

The Amstrad CPC: the [Z80](../z80/README.md) at 4 MHz with the wait states of the Gate Array, 64 KiB of RAM (128 KiB on the 6128), the ROMs of Amstrad, the Gate Array, the CRTC (6845), the 8255, the AY-3-8912, the keyboard, the tape (.cdt), the disc (µPD765A, .dsk) and snapshots (.sna). The plan is [PLAN.md](../../PLAN.md) (in Japanese). [日本語](README.ja.md)

Stages 1-6 of the plan are done: the machine runs, BASIC starts and reads the keyboard, the picture is drawn character by character as the monitor shows it, the AY makes its sound, tapes, snapshots and ZIP files load, AMSDOS reads and writes discs, and it plays in a window with sound, keys and gamepads. Stage 7 (test programs, speed, games) is under way: 14 games reach their title or game screen, the speed is measured on the M5, and the status register of CRTC type 1 is done (see Games, Speed and Tests below).

## Use

Load it from the repository root. The words are in the vocabulary `CPC`; the CPU is in `Z80`.

```forth
INCLUDE emu/cpc/cpc.fs
ALSO Z80 ALSO CPC
CPC-6128 MACHINE-START        \ or CPC-464, CPC-664
: PICTURES ( n -- ) 0 ?DO FRAME LOOP ;
200 PICTURES                  \ 4 seconds: BASIC is ready
```

| Word | |
|---|---|
| `CPC-464` `CPC-664` `CPC-6128` | the machine of the next `MACHINE-START` (6128 at first) |
| `MACHINE-START` | power on: the ROMs of the machine from `emu/cpc/roms`, the RAM cleared |
| `FRAME` | runs 79,872 T-states (19.968 ms, 312 lines of 64 µs, the picture the firmware sets); its sound is then in `SAMPLES` |
| `SAMPLES` `SAMPLE#` | the sound of the last `FRAME`: `SAMPLE#` samples of 48 kHz, each left then right, 16 bits signed (958 or 959 a picture) |
| `RUN-TO` | `( cycle -- )` runs the CPU and the CRTC up to a T-state |
| `KEY-ROWS` | the 16 rows of the keyboard as the AY reads them, 0 bits pressed; `KEYS-UP` releases all |
| `MEMORY` | the RAM: blocks of 16 KiB, 0-3 the first 64 KiB (the screen), 4-7 the second of the 6128 |
| `PICTURE` | what the monitor shows: 272 lines of 768 dots (`PICTURE-W`, `PICTURE-H`), each a hardware colour 0-31 |
| `PALETTE` `SCREEN-MODE` `HW-RGB` | the colours of the pens and the border, the mode, a hardware colour as $RRGGBB |
| `CRTC-REGS` `CR@` | the CRTC registers |
| `CRTC-TYPE` | the CRTC type of the next power on: 1 (at first) or 0 |
| `LOAD-MEDIA` | `( c-addr u -- )` a .cdt into the tape, a .sna into the machine, a .dsk into drive A, or a .zip with exactly one of them |
| `DISC-INSERT` `DISC-EJECT` `DISC?` | `( c-addr u drive -- )` the bytes of a .dsk into drive 0 (A) or 1 (B); `( drive -- )`; `( drive -- flag )` |
| `TAPE-INSERT` `TAPE-PLAY` `TAPE-REWIND` | `( c-addr u -- )` the bytes of a .cdt into the tape (PLAY pressed); PLAY again after the tape stopped; back to the start |
| `SNA-LOAD` `SNA-SAVE` | `( c-addr u -- )` a snapshot into the machine; `( c-addr -- u )` the machine into a snapshot of version 2 (at most `SNA-MOST` bytes) |

`emu/cpc/tests/boot.fs` runs a machine without a window and writes the last `PICTURE` as a PPM file (each line twice):

```
sigma emu/cpc/tests/boot.fs [--464 | --664 | --6128] [pictures [screen.ppm]]
```

## Playing

```
sigma emu/cpc/play.fs [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] [FILE ...]
```

The 6128 and CRTC type 1 when nothing is chosen. FILE: a .dsk (into drive A), a .cdt (into the recorder, PLAY pressed), a .sna (into the machine), or a .zip with exactly one of them; up to 8. The first goes in at power on; F6 puts in the next (after the last, the first again), for games on more than one disc or tape. Without FILE the machine starts in BASIC. Writes to a disc stay in memory and are lost at the end.

After power on (150 pictures on the 464, 200 on the 664 and the 6128: BASIC is ready) the player types what loads the file, unless `--no-run`:

- a disc: `run"NAME` and RETURN, for the first file of user 0 in the directory whose type is BAS, BIN or none and whose name is letters and digits (a file called DISC goes first). With no such file: `|cpm` on a disc of the SYSTEM format with no files at all, else `cat`. Nothing on the 464, which has no disc drive.
- a tape: `|tape` and RETURN on the 664 and the 6128, then `run"` and RETURN, and after half a second a space (for "press any key").
- a snapshot: nothing.

F5 powers on again and types again; F6 types nothing (the program running asks for the next disc or tape).

| Key | |
|---|---|
| F2 | stop and go on |
| F5 | power on again (the disc and the tape stay in, the tape rewound) |
| F6 | the next FILE |
| F9 | fast, on and off: 8 pictures a round, one shown, no sound and no waiting (to load a tape) |
| Esc, the close button | quit |

The keys of the CPC are where they are on a Japanese keyboard (read by place in the window; in a terminal by character, which cannot tell SHIFT):

| PC | CPC |
|---|---|
| letters, digits, `- ^ @ [ ] , . / \` | the same place |
| `;` and `:` | `:` and `;` (the key beside L is `:` on the CPC) |
| Return | RETURN |
| right Alt, 変換, かな | ENTER (the small one) |
| left Alt, 無変換, 英数 | COPY |
| ¥, Delete | CLR |
| Backspace | DEL |
| Shift, Ctrl, Caps Lock, Tab | SHIFT, CONTROL, CAPS LOCK, TAB |
| 半角/全角, F1 | ESC |
| arrows | the cursor keys |
| keypad 8 2 4 6 (7 9 1 3 both ways), 0 or Enter, `.` | joystick 0: up, down, left, right, fire 1, fire 2 |

The function keys f0-f9 of the CPC are not on the PC. Gamepads: the first is joystick 0, the second joystick 1 (the keys 6 5 R T G F). Of the standard layout: fire 1 the lower or the left button, fire 2 the right or the upper one, the cross and the left stick; others: buttons 0 and 3 fire 1, 1 and 2 fire 2, the hat, and the stick once it was moved. Both ways at once (up and down, left and right) count as neither.

The window shows `PICTURE` with each line twice (768 by 544), as large as fits with its shape. The sound goes to the sound device at 48 kHz in stereo, and the device sets the speed (19.968 ms a picture); without a device the machine keeps to the clock, silent. A slow computer shows at least every third picture.

As a library: `: NO-PLAY-START ;` then `INCLUDE emu/cpc/play.fs` and `ALSO CPC S" game.dsk" CPC-PLAY` (without NO-PLAY-START, loading play.fs starts the player, with BASIC when there is no argument).

`emu/cpc/tests/try.fs` runs a file without a window or sound and reports every 250 pictures (the PC, the dots changed, the lowest and highest sample, the tape motor), with the same options and typing; from picture 1500 it holds SPACE and fire 1 now and then to get past a title:

```
sigma emu/cpc/tests/try.fs [options] FILE [pictures [picture.ppm]]
```

`scripts/build-exe.fs` makes a stand-alone executable of the player with SAVESYS: `dist/cpc` (`dist/cpc.exe` on Windows), or FILE. It takes the same options and files as `play.fs`, and its usage (`--help`) shows its own name; with no argument it starts BASIC. The seven ROMs are kept inside it, so it runs with no other file: `ROM-GET` in `cpc.fs` is deferred: it reads the files of `emu/cpc/roms`, and in the executable it takes the ROMs from memory. It runs only on the same operating system and CPU as the sigma that made it.

```
sigma scripts/build-exe.fs [FILE]
dist/cpc [options] game.dsk
```

## The ROMs

`emu/cpc/roms` holds the OS and BASIC of each machine and AMSDOS 0.5, unchanged, from CPCWiki's "ROM List". The SHA256 of each and Amstrad's permission are in [THIRD_PARTY_NOTICES.md](../../../THIRD_PARTY_NOTICES.md). The lower ROM (OS) is at $0000-$3FFF, the upper ROM at $C000-$FFFF: AMSDOS when ROM 7 is chosen on the 664 and the 6128, BASIC for any other number (and for all numbers on the 464). Writes always go to the RAM under them.

## Wait states

The Gate Array holds /WAIT of the Z80 for 3 T-states of every 4. The Z80 looks at /WAIT in one T-state of each machine cycle that uses the bus (Zilog, Z80 CPU User Manual): the second of an opcode fetch, a memory read or a memory write; the third of an I/O cycle (the second and the wait state it always has); the fourth of the cycle that acknowledges an interrupt (it has two wait states of its own). Here the T-state that the Gate Array lets through is the one at 1 modulo 4, so

- a memory cycle starts at a multiple of 4,
- an I/O cycle at 3 modulo 4,
- an acknowledge at 2 modulo 4,

and a cycle that would start earlier waits. Cycles without the bus are not stretched. The Z80 of `emu/z80` does this with `CONTEND-XT` on pages marked 2 (memory cycles only) and `ACK-XT`; `PORT-IN-XT` and `PORT-OUT-XT` wait for the I/O cycles.

So each instruction takes a whole number of microseconds ("NOPs"), as in the tables of the CPC: NOP 1, LD A,(HL) 2, ADD HL,BC 3, PUSH BC 4, CALL nn 5, EX (SP),HL 6, OUT (n),A 3, OUT (C),A 4, LDIR 6 (5 for the last), BIT 0,(IX+d) 6, SET 0,(IX+d) 7. `emu/cpc/tests/run.fs` checks 65 instructions.

## Ports

A port chooses a device by the low bits of its high byte, and may choose several at once:

| Bit 0 | Device |
|---|---|
| A15 | the Gate Array; on the 6128 also the RAM banking when bits 7-6 of the byte are 11. Write only |
| A14 | the CRTC, by A9 A8: 00 choose a register, 01 write it, 10 the status (type 1; type 0 reads $FF), 11 read the register |
| A13 | write: the number of the upper ROM |
| A11 | the 8255, by A9 A8: port A, port B, port C, control |
| A10 and A7 | the disc controller of the 664 and the 6128: A8 0 the motors (write), A8 1 the main status (A0 0) and the data (A0 1) |

A port is read or written 2 T-states into its I/O cycle. What nothing drives reads $FF.

## The Gate Array

The byte written, by bits 7-6: 00 chooses a pen (bit 4: the border, else bits 3-0); 01 gives it a colour (bits 4-0, a hardware colour); 10 the mode (bits 1-0, taken at the start of the next horizontal sync), the lower ROM off (bit 2), the upper ROM off (bit 3), and bit 4 clears the interrupt counter and the interrupt; 11 the RAM banking of the 6128 (bits 2-0: the blocks at $0000, $4000, $8000, $C000 are 0123, 0127, 4567, 0327, 0423, 0523, 0623, 0723).

The 32 hardware colours are 27 colours of three levels of red, green and blue each (`HW-RGB` gives half as $80).

Interrupts: the Gate Array counts the ends of the horizontal syncs; at 52 it raises the interrupt and starts again at 0 (300 a second with the timings of the firmware). The second end of a horizontal sync after the start of the vertical sync clears the count, and raises the interrupt if the count was 32 or more. The interrupt stays until the Z80 acknowledges it, which also clears bit 5 of the count.

## The CRTC

The counters and the syncs of the 6845, one character every microsecond (4 T-states), starting at multiples of 4. In each character:

- The horizontal sync starts at HCC = R2 and lasts R3 bits 3-0 characters (0: none). Its end is the clock of the interrupts.
- After HCC = R0 a new line; after VLC = R9 a new row (MA of the row goes on by R1); after the row VCC = R4, R5 lines of vertical adjust, then a new picture (MA from R12, R13).
- The vertical sync starts at the start of a line with VCC = R7 and VLC = 0, and lasts 16 lines on type 1, R3 bits 7-4 lines (0: 16) on type 0. It shows in bit 0 of port B of the 8255.
- MA of the next row is taken at HCC = R1 (MA of the row + R1); when HCC never gets to R1 (R1 > R0) the rows repeat the same addresses.
- Type 1 takes R12 and R13 again at the start of each line of row 0, so that a change shows from the next line; type 0 only at the start of a picture. On type 0, R8 bits 5-4 = 11 turn the picture off (border). Not done: the skew of R8 on type 0, the interlace, the cursor, the light pen. The status register of type 1 has only bit 5: 1 in the vertical border (VCC ≥ R6, or the vertical adjust); bits 6 (light pen) and 4-0 read 0. The CRTC type detection of the Amstrad Diagnostics (Rhino's code) tells type 1 from type 2 by bits 4-0.

`RUN-TO` stops the CPU at each end of a horizontal sync, where an interrupt may come, and again after an instruction that wrote to the CRTC or the Gate Array.

## The picture

The Gate Array draws each character of the CRTC when the CRTC gets to it, so changes of the colours, of the mode and of the CRTC registers show from the next character (1 µs, 16 dots) after the write. In each character:

- in the picture (DISPEN), the two bytes of the screen memory at the address MA13-12 → A15-14, RA2-0 → A13-11, MA9-0 → A10-1, A0 the byte, in the colours and the mode of that moment;
- during the horizontal or the vertical sync of the CRTC, black (hardware colour 20);
- else the border (pen 16).

The bytes give their dots, from the left: mode 2, 8 dots of one bit each, bit 7 first; mode 1, 4 dots of 2 dots each, the pen of dot n from bits 7-n (bit 0 of the pen) and 3-n (bit 1); mode 0, 2 dots of 4, the pen of dot n from bits 7-n, 3-n, 5-n and 1-n (bits 0-3); mode 3, as mode 0 with the first two bits only (4 pens). A new mode is taken at the start of the next horizontal sync.

`PICTURE` is the monitor: 272 lines of 48 characters (768 dots, the dots of mode 2). A horizontal sync starts a new line, and the character 14 µs after its start is the first of the line; a vertical sync starts a new picture, and the line 36 lines after its start (counted by the horizontal syncs) is the first. With the timings of the firmware the 40 by 25 characters are in the middle, with 4 characters of border at the sides and 36 lines above and below. Without syncs the monitor runs by itself: a line every 68 µs, a picture every 320 lines (a little slower than the syncs of the firmware, so that those win).

## The 8255 and the keyboard

- Port A: the data bus of the AY-3-8912.
- Port B (input): bit 0 the vertical sync, bits 3-1 the distributor (7, Amstrad), bit 4 1 (50 Hz), bit 5 1 (no expansion), bit 6 1 (no printer), bit 7 the tape (0 until stage 4). So $7E or $7F.
- Port C (output): bits 3-0 the keyboard row, bit 4 the tape motor, bit 5 the tape output, bits 7-6 the bus of the AY: 00 nothing, 01 read, 10 write, 11 choose a register.
- A control word with bit 7 set chooses the directions (bit 4 port A, bit 1 port B, bit 3 the high half of port C, bit 0 the low half; 1 input) and clears the three latches; with bit 7 clear it sets or clears one bit of port C.

The AY keeps its 16 registers (with the bits each has). Register 14 reads the keyboard row chosen by port C (rows 0-9; rows 10-15 read $FF) when the AY's port A is an input (register 7 bit 6 clear).

## The sound

The AY-3-8912 (`emu/cpc/ay.fs`), after the model of `include/zx-spectrum-audio.fs` of ForthSigma, runs at 1 MHz with a step every 8 µs:

- Tones: each counter goes up by one a step and at its period (R0-R5, 12 bits; 0 counts as 1) goes back to 0 and turns its output over: 1 MHz / (16 × period).
- Noise: a step of its counter every second step, period R6 (5 bits; 0 counts as 1); then a shift register of 17 bits moves (the bit put in at the top: bit 0 xor bit 3; the output bit 0; it starts at 1).
- Envelope: 32 steps of R11-R12 steps each (16 bits; 0 counts as 1), the level its step / 2, so a ramp lasts 256 × R11-R12 µs. A write to R13 starts it again: bit 2 up, bit 3 continue, bit 1 alternate, bit 0 hold; shapes 0-7 go once and stay at 0.
- A channel gives its level (R8-R10 bits 3-0, or the envelope when bit 4 is set) when its tone output or its tone-off bit (R7 bits 0-2) is 1 and its noise output or its noise-off bit (R7 bits 3-5) is 1.
- Levels 3 dB apart, as `include/zx-ay-levels.fs` of ForthSigma: 0, 260, 367, 519, 733, 1036, 1463, 2067, 2920, 4125, 5826, 8230, 11626, 16422, 23197, 32767.
- Stereo as the jack: left = (2A + B) / 3, right = (2C + B) / 3. Sample n of 48 kHz is the mean of the steps in it.

## The tape

`emu/cpc/tape.fs` turns a .cdt (the blocks of TZX) into a list of pulses, played on bit 7 of port B while the motor (port C bit 4) runs and PLAY is down. The times of a .cdt are T-states of 3.5 MHz: 8 of them are 7 T-states of the CPC, exactly.

- Each pulse turns the level over and holds it. Blocks: $10 standard speed, $11 turbo, $12 pure tone, $13 pulse sequence, $14 pure data (two pulses a bit, the highest bit first, the used bits of the last byte, 0 counting as 8), $15 direct recording, $20 pause (0 stops the tape; `TAPE-PLAY` goes on), $24-$25 loops, $2B the level. Text and information blocks are passed over, and so are jumps, calls, selections, CSW ($18) and generalized data ($19), which are not done. An unknown block ends the tape there.
- The pause after a block (and block $20) of n ms: the level turns over and holds 1 ms, then is low for the rest. The level starts low; at the end of the list the tape stops. Power on rewinds the tape.
- A .cdt that cannot be read leaves the tape before in place.
- The recorder (`TAPE-RECORD`, `EDGES`, `EDGE#`) keeps the T-state of each change of port C bit 5 while the motor runs; the tests use it (no .cdt is written).

## Snapshots

`emu/cpc/snapshot.fs` reads .sna of versions 1-3 and writes version 2. The header: the registers of the Z80, the Gate Array (pen, colours, mode and ROMs, RAM banking), the CRTC registers, the upper ROM, the 8255, the AY registers, the size of the RAM, and from version 2 the machine (0 464, 1 664, 2 6128; version 1: a 6128 when it holds 128 KiB, else the machine chosen). Version 3 with no RAM after the header has it in chunks MEM0 and MEM1 (packed: $E5 n b is n bytes b, $E5 0 one $E5); other chunks are passed over. What the file does not hold starts again: the counters of the CRTC (at the start of a picture), the interrupt counter (0), the steps of the AY (its envelope starts again), the tape.

## The disc

`emu/cpc/fdc.fs`: the µPD765A of the 664 and the 6128 (the 464 has none: its ports read $FF) with two drives.

- A .dsk ("MV - CPC" standard, or "EXTENDED" with its table of track sizes and the length of each sector) becomes tables of tracks and sectors (C H R N, ST1, ST2, the bytes) over a copy of the file: writes and formats change the copy only, which is lost when the disc is taken out (decision 7 of the plan).
- A drive is ready when it holds a disc (the motor is not looked at); seeks end at once (cylinders 0-84). Drives 2 and 3 are 0 and 1.
- Commands: read data, read deleted, write data, write deleted, read track, read ID, format track, recalibrate, seek, sense interrupt, sense drive status, specify. The scans and unknown codes are invalid (one result byte, $80).
- A sector is found by C H R N on the cylinder under the head and the side of HD; R goes up to EOT (and on to side 1 with MT). The bytes of the execution phase are there at once (no overrun). TC is not wired on the CPC, so a transfer that reaches EOT ends with ST0 $40, ST1 $80 and C+1, R 1. A sector not found: ST0 $40, ST1 $04. Without a disc: ST0 $48. A sector marked with a data error in the file is sent and ends the command with its bits; a deleted sector where data were asked (or the other way) is skipped with SK, else sent and the command ends with ST2 bit 6.
- At most 64 KiB go through the execution phase of one command (a read stops sending there; a write takes the sectors that fit, at most 64, and ends with ST0 $40, ST1 $10, overrun).
- N 0 means DTL bytes; a sector shorter in the file than 128 << N is sent again from its start (copy protections that need more are not done).
- Main status: $80 waiting for a command, $90 in a command, $F0 bytes for the CPU, $B0 bytes from the CPU, $D0 the result.

## Files

`emu/cpc/media.fs`: `LOAD-MEDIA` takes a .cdt, a .sna, a .dsk (into drive A), or a .zip with exactly one of them (macOS's `._` files left out), by the ending, case ignored, at most 4 MiB. Nothing is unpacked to the disk.

## Games

No games are in the repository. 14 games of the user's were run without a window by `emu/cpc/tests/try.fs` for 3000 pictures (the tapes for 30000), on the 6128 with CRTC type 1, and each got to its title or game screen with what the player types:

- discs (11): Advanced Pinball Simulator, Afterburner, Alien 8, Alien Highway, Arkanoid (es), Blade Warrior, Climbit, Lode Runner (fr crack), Prince of Persia (and an fr crack), R-Type;
- tapes (3): Aryan (2022), Galactic Tomb (2018), Zollowers (2022). They load at the real speed, in 2-4 minutes of the machine.

In the window on a Mac (by the user): Alien 8 with joystick chosen (2, then 0) moves with the gamepad and sounds when it starts and as the man walks (it is silent on its title); Zollowers loads with F9 and starts with 1; in BASIC `joy(0)` follows the gamepad and `sound 1`, `2` and `4` sound left, centre and right. A tape's title picture may show while the rest still loads: wait until the border stops changing (Zollowers: about 3 min 40 s at the real speed, about 1 min with F9). Some games use the joystick only when it is chosen on their title. Climbit did not move with the gamepad: it was not looked into.

Cartridge files (.bin for the GX4000 and the Plus, .rom for Dandanator) are not supported: in a .zip they give "not loaded: the ZIP file must hold exactly one .dsk, .cdt or .sna file".

## Speed

`sigma emu/cpc/bench/speed.fs [options] FILE` puts FILE in and types for it as the player does, runs 2000 pictures, then times 600 (12 s of a real machine) without a window, with the sound computed. A real picture lasts 19.968 ms. On the M5 (FORTH/Sigma 0.15.2), with the 14 games: 3.86 to 4.94 ms a picture (Advanced Pinball Simulator 3.86, Afterburner 4.09, Climbit 4.57, Alien 8 4.75, R-Type 4.86, Aryan 4.86 while its tape loads, Zollowers 4.94).

Before, a picture took longer while a tape loaded (Aryan 10.55 ms, Zollowers 9.09, Galactic Tomb 7.73). Each write of the border colour (pen 16) built the colour table `COLOURED` again (256 bytes × 8 dots), which the border does not use, and tape loaders change the border at each edge. Now a write to the border keeps the table.

| Machine | A picture |
|---|---|
| Apple M5 (macOS) | 3.86-4.94 ms |
| Intel Core i7-8700K (Ubuntu 26.04) | 8.71-10.90 ms |
| AMD Ryzen 7 7700 (Windows 11) | 5.98-7.98 ms |

The same 14 games with FORTH/Sigma 0.15.2, each timed once. Against the M5 a picture takes about 2.2 times as long on the i7 and about 1.5 times on the Ryzen (Pinball 8.71 and 5.98 ms, Alien 8 10.44 and 7.21, Aryan 10.70 and 7.54, Zollowers 10.60 and 7.86): about half a real picture at the most. On the Ryzen Arkanoid first took 9.97 ms; timed three times again it took 7.32-7.98 ms, like the others (the 9.97 was not seen again; why is not known). A second time of Pinball on the Ryzen was 6.52 ms against 5.98: one time may differ from the next by about 10%.

## Tests

- `emu/cpc/tests/run.fs`: 271 checks: the NOPs of 65 instructions and of the interrupts, the times of the interrupts with the CRTC of the firmware (every 52 lines, the clear at the vertical sync, the clear by the Gate Array), the vertical sync in port B, the vertical adjust and MA of the CRTC, the status of type 1, the next end of the horizontal sync when R0 is below HCC or R2 past R0, bands of colour made by the CPU in the border (OUT every 4 and 7 µs), the dots of modes 0, 1 and 2 and the place of the picture against values worked out by hand (the model of `compare_cpc.py` uses the same formulas as the Forth code for the dots and the address, so it does not check those), the sound against values worked out by hand (the number of samples, a tone of 625 Hz, envelope ramps of 25.6 ms, the levels and the stereo, noise), the ROMs and the banking, the 8255 and the AY registers, the blocks of a .cdt against lists of pulses worked out by hand and the time of a pulse on the CPC, a round trip of the tape (the 464 saves a program with `save"t"`, its edges become a .cdt of pulse blocks, and `run"` loads and runs it: 42), snapshots (one of version 1 made by hand, one of version 3 with a packed chunk, a 6128 saved, loaded, saved again the same, and its program run), files (a .cdt, a .sna in a .zip made by the test, a .zip with two tapes, a broken .cdt that leaves the tape before, a file of another kind), the disc controller through its ports (no controller on the 464; sense interrupt, invalid commands, specify, recalibrate and drive status without a disc, seek, read ID, read data and its result, a sector not found, write data and read it back, format), a .dsk of the extended format (sides, a track not formatted, a short sector, drive B) and one that is not a .dsk, AMSDOS on a 6128 (`cat` without a disc: "disc missing"; on a blank disc of the DATA format `save"t"`, `cat` showing `T       .BAS` and 177K free, the name in the directory sector, and `run"t"` on a machine powered on again: 42), and the three machines with their ROMs: a 464 shows `Ready` and answers `print 67-25` with 42 (typed on the keyboard rows, read back through the font of the ROM); `print himem` gives 42619 on the 664 and the 6128 (AMSDOS took its memory) and 43903 on the 464.
- `emu/cpc/tests/run-play.fs`: 238 checks of the player with a scripted clock, keyboard, window, gamepads and sound device (no window is opened): every key of the table above by place and the keys by character, focus; the gamepads (standard and other layouts, the cross, the stick, the hat, both ways at once, an unknown pad not yet touched, the second pad as joystick 1); the directory of a disc (which file is run, DISC first, user 1, deleted, names that are not letters and digits, the second extent, hidden files) and what is typed for each kind of file and machine; the typing (BASIC answers `print 67-25` and `print (6+1)*6=42;3/3,`; the typing stands while no picture runs); files run through `CPC-PLAY` from start to end: a program saved by AMSDOS on a disc is loaded and run by the typed `run"DISC` (42), a tape saved by the 464 is loaded on the 6128 by the typed `|tape` and `run"` (42), a snapshot shows its screen, a .zip with the disc runs, and the errors of files; the time (500 pictures in 500 × 19.968 ms with no gap in the sound and nothing lost, a slower and a faster device, the 464, a device that starts late or never, without sound, a slow computer, a clock set back, no device, a device that does not close); F2, F9 (8 pictures a round, no sound, no waiting), F5, F6 (round the files, one that is not there); the close button and errors; the command line (the machines, `--crtc`, `--no-run`, two files, wrong options).
- `emu/cpc/tests/compare_cpc.py` (with `cpc_model.py` and `replay.fs`): the CRTC and the Gate Array against a plain Python model that works one microsecond at a time, on random port accesses without the CPU: random screen memory, the CRTC of the firmware with random changes, random writes to the CRTC and the Gate Array, reads of port B, the CRTC and its status, acknowledges; every fourth scenario keeps the CRTC of the firmware and clears the interrupt counter so that it is 30-33 at the vertical sync. Compared: every picture, the T-state of every interrupt, every value read. Seeds 1-3 with 40 scenarios of 4 pictures and seed 7 with 48 of 20: no difference. Each of 25 faults put on purpose into the Forth code (one at a time, by a script outside the repository) is found. With the status of type 1 read too: seeds 1-3 and 7, no difference, and a fault put into the status is found.
- `emu/cpc/tests/compare_ay.py` (with `ay_model.py` and `replay_ay.fs`): the sound against a Python model that counts the 1 MHz clock of the AY with the dividers as separate counters, on random writes at random times to all registers (tones from 0 to $FFF, all 16 shapes of the envelope, short and long periods). Every sample is compared. Seeds 1-3 with 24 scenarios of 2 s: no difference. Each of 19 faults put on purpose into `ay.fs` is found.
- `emu/cpc/bench/speed.fs`: the time of a picture (see Speed).
- Test programs. Amstrad Diagnostics v1.3 (Noel Llopis, MIT, https://github.com/llopis/amstrad-diagnostics; run from `.work`, not in the repository) told type 2 for CRTC type 1, because the status read $FF. With bit 5 of the status it tells 01 (type 1) and 00 (type 0). On the 6128 (its disc): the lower RAM, the upper RAM, the lower ROM and the upper ROM PASSED, and the ROMs are named OS 6128 EN, 6128 BASIC EN and AMSDOS. On the 464 (its tape, loaded at the real speed): the lower RAM and the ROMs PASSED, and the upper RAM is NOT AVAILABLE, as it should be. Arnold's test suite (Kevin Thacker) can no longer be downloaded (its site is gone). Z80 XCF Flavor (GPL-3) has no built file. WinAPE's plustest (Richard Wilson, no licence stated; the disc of 7 Feb 2002) is used only in `.work`, with the user's permission. On the 6128: the instruction timing test (5) shows every instruction right (main, CB, DD, ED, CPIR/CPDR, FD, DDCB, FDCB). The interrupt wait test (9) shows every case right but IM 0 (ED 46, 4E, 66, 6E): the disc expects 13 there, the value of the Plus, while its newer source expects 2 on a classic CPC, which is what the emulator gives. The Plus tests (1, 3) show rubbish and go back to the menu, as on a classic CPC. Test 2 froze the emulator when R0 was set below the CRTC's count (HCC): `NEXT-HSYNC-END` gave a time before now, so `RUN-TO` went round for ever. It now counts on through 255 (two checks in `run.fs`). Tests 2, 4, 6, 7 and 8 need the pictures of a real CPC to be judged, which the test does not have.
- `emu/z80/tests/run.fs` and `public.py`: the Z80 (61 checks; 3 files of SingleStepTests/z80, 3,000 cases, agree after the changes).

## Decided here

The documents of the CPC (CPCWiki) could not be read by the tools of this work, so these come from the Zilog manual and what is generally known of the CPC; each is to be checked in stage 7 with test programs:

- The T-state at which the Gate Array lets /WAIT go (1 modulo 4), and so the place of the CRTC characters (multiples of 4) against the CPU.
- The acknowledge of an interrupt takes 5 NOPs in IM 1 and 7 in IM 2, from the wait states above (no table was at hand).
- A port is read or written 2 T-states into its I/O cycle.
- At power on: the RAM is 0, the CRTC registers are 0, the Gate Array colours 0 and mode 0, both ROMs on, ROM 0 chosen, the 8255 all inputs ($9B).
- CRTC reads: R12-R17 on type 0, R14-R17 on type 1 (R12 and R13 read 0), the others 0. The status of type 1: bit 5 in the vertical border, the other bits 0 (the light pen is not done); type 0 reads $FF there.
- The picture: a write shows from the next character; black during the syncs of the CRTC (the Gate Array makes its own, shorter syncs for the monitor: not done); the monitor follows each sync at once: a real one catches up with a moved horizontal sync over some lines, and may keep to one vertical sync when a picture has two (plustest tests 2 and 4 show this) — not done; the place of the picture on the monitor (14 µs after the start of the horizontal sync, 36 lines after the start of the vertical sync) and the times of the monitor without syncs (68 µs, 320 lines).
- Type 1 takes R12 and R13 at each line of row 0; MA of the next row at HCC = R1.
- The tape: the pause (1 ms after a turn, then low), the level at the start (low), power on rewinds; the blocks not done ($18 $19, jumps and calls). The polarity of bit 7 (the level as it is).
- The disc: the controller and the .dsk formats from what is generally known of them (no document could be read); ready without the motor, seeks at once, no overrun, the matching of N, the results of the special cases above.
- Snapshots: the offsets of the header and the packing of version 3 come from what is generally known of the format (no document could be read); what is not in the file starts again as above. No .cdt or .sna of others was at hand: the tests use files made by the firmware or by hand.
- The player: the keys by place on a Japanese keyboard (decision 6 of the plan) with ENTER, COPY, CLR and ESC on the keys above; the joystick bits of row 9 (bit 0 up, 1 down, 2 left, 3 right, 4 fire 2, 5 fire 1) and row 6 for joystick 1; what is typed for a disc or a tape and when (150 and 200 pictures); F9 for fast.
- The sound: the steps of the AY at T-states 32, 64, ... from power on, a write at T-state t after the steps at t or before; the levels (3 dB a step, not measured); the stereo mix ((2A + B) / 3, (2C + B) / 3); a sample is the mean of its steps (no other filter). At power on the AY registers are 0, the tones and the noise counters 0, the shift register 1, the envelope stopped at 0.
