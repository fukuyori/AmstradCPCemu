# Amstrad CPC 464, 664 and 6128 (written in Forth)

The Amstrad CPC: the [Z80](../z80/README.md) at 4 MHz with the wait states of the Gate Array, 64 KiB of RAM (128 KiB on the 6128), the ROMs of Amstrad, the Gate Array, the CRTC (6845), the 8255 and the keyboard. The plan is [PLAN.md](../../PLAN.md) (in Japanese). [日本語](README.ja.md)

Stage 1 of the plan is done: the machine runs, BASIC starts and reads the keyboard. The picture line by line (stage 2), the sound (3), tapes and snapshots (4), discs (5) and the window (6) come later.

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
| `FRAME` | runs 79,872 T-states (19.968 ms, 312 lines of 64 µs, the picture the firmware sets) |
| `RUN-TO` | `( cycle -- )` runs the CPU and the CRTC up to a T-state |
| `KEY-ROWS` | the 16 rows of the keyboard as the AY reads them, 0 bits pressed; `KEYS-UP` releases all |
| `MEMORY` | the RAM: blocks of 16 KiB, 0-3 the first 64 KiB (the screen), 4-7 the second of the 6128 |
| `PALETTE` `SCREEN-MODE` `HW-RGB` | the colours of the pens and the border, the mode, a hardware colour as $RRGGBB |
| `CRTC-REGS` `CR@` | the CRTC registers |
| `CRTC-TYPE` | the CRTC type of the next power on: 1 (at first) or 0 |

`emu/cpc/tests/boot.fs` runs a machine without a window and writes the screen as a PPM file, all at once from the registers at the end (not line by line: that is stage 2):

```
sigma emu/cpc/tests/boot.fs [--464 | --664 | --6128] [pictures [screen.ppm]]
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
| A14 | the CRTC, by A9 A8: 00 choose a register, 01 write it, 10 the status (stage 2), 11 read the register |
| A13 | write: the number of the upper ROM |
| A11 | the 8255, by A9 A8: port A, port B, port C, control |
| A10 and A7 | the disc controller (stage 5) |

A port is read or written 2 T-states into its I/O cycle. What nothing drives reads $FF.

## The Gate Array

The byte written, by bits 7-6: 00 chooses a pen (bit 4: the border, else bits 3-0); 01 gives it a colour (bits 4-0, a hardware colour); 10 the mode (bits 1-0, taken at the start of the next horizontal sync), the lower ROM off (bit 2), the upper ROM off (bit 3), and bit 4 clears the interrupt counter and the interrupt; 11 the RAM banking of the 6128 (bits 2-0: the blocks at $0000, $4000, $8000, $C000 are 0123, 0127, 4567, 0327, 0423, 0523, 0623, 0723).

The 32 hardware colours are 27 colours of three levels of red, green and blue each (`HW-RGB` gives half as $80).

Interrupts: the Gate Array counts the ends of the horizontal syncs; at 52 it raises the interrupt and starts again at 0 (300 a second with the timings of the firmware). The second end of a horizontal sync after the start of the vertical sync clears the count, and raises the interrupt if the count was 32 or more. The interrupt stays until the Z80 acknowledges it, which also clears bit 5 of the count.

## The CRTC

Stage 1 has the counters and the syncs of the 6845; the picture comes in stage 2. One character every microsecond (4 T-states), starting at multiples of 4. In each character:

- The horizontal sync starts at HCC = R2 and lasts R3 bits 3-0 characters (0: none). Its end is the clock of the interrupts.
- After HCC = R0 a new line; after VLC = R9 a new row (MA of the row goes on by R1); after the row VCC = R4, R5 lines of vertical adjust, then a new picture (MA from R12, R13).
- The vertical sync starts at the start of a line with VCC = R7 and VLC = 0, and lasts 16 lines on type 1, R3 bits 7-4 lines (0: 16) on type 0. It shows in bit 0 of port B of the 8255.

`RUN-TO` stops the CPU at each end of a horizontal sync, where an interrupt may come, and again after an instruction that wrote to the CRTC or the Gate Array.

## The 8255 and the keyboard

- Port A: the data bus of the AY-3-8912.
- Port B (input): bit 0 the vertical sync, bits 3-1 the distributor (7, Amstrad), bit 4 1 (50 Hz), bit 5 1 (no expansion), bit 6 1 (no printer), bit 7 the tape (0 until stage 4). So $7E or $7F.
- Port C (output): bits 3-0 the keyboard row, bit 4 the tape motor, bit 5 the tape output, bits 7-6 the bus of the AY: 00 nothing, 01 read, 10 write, 11 choose a register.
- A control word with bit 7 set chooses the directions (bit 4 port A, bit 1 port B, bit 3 the high half of port C, bit 0 the low half; 1 input) and clears the three latches; with bit 7 clear it sets or clears one bit of port C.

The AY keeps its 16 registers (with the bits each has); the sound comes in stage 3. Register 14 reads the keyboard row chosen by port C (rows 0-9; rows 10-15 read $FF) when the AY's port A is an input (register 7 bit 6 clear).

## Tests

- `emu/cpc/tests/run.fs`: 124 checks: the NOPs of 65 instructions and of the interrupts, the times of the interrupts with the CRTC of the firmware (every 52 lines, the clear at the vertical sync, the clear by the Gate Array), the vertical sync in port B, the vertical adjust and MA of the CRTC, the ROMs and the banking, the 8255 and the AY registers, and the three machines with their ROMs: a 464 shows `Ready` and answers `print 67-25` with 42 (typed on the keyboard rows, read back through the font of the ROM); `print himem` gives 42619 on the 664 and the 6128 (AMSDOS took its memory) and 43903 on the 464.
- `emu/z80/tests/run.fs` and `public.py`: the Z80 (61 checks; 3 files of SingleStepTests/z80, 3,000 cases, agree after the changes).

## Decided here

The documents of the CPC (CPCWiki) could not be read by the tools of this work, so these come from the Zilog manual and what is generally known of the CPC; each is to be checked in stage 7 with test programs:

- The T-state at which the Gate Array lets /WAIT go (1 modulo 4), and so the place of the CRTC characters (multiples of 4) against the CPU.
- The acknowledge of an interrupt takes 5 NOPs in IM 1 and 7 in IM 2, from the wait states above (no table was at hand).
- A port is read or written 2 T-states into its I/O cycle.
- At power on: the RAM is 0, the CRTC registers are 0, the Gate Array colours 0 and mode 0, both ROMs on, ROM 0 chosen, the 8255 all inputs ($9B).
- CRTC reads: R12-R17 on type 0, R14-R17 on type 1 (R12 and R13 read 0), the others 0. The status of type 1 reads $FF for now.
