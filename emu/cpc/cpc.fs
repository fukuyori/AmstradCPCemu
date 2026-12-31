\ Amstrad CPC 464, 664 and 6128: the Z80 of emu/z80 at 4 MHz with the wait states of the Gate Array, the RAM
\ (64 KiB, 128 KiB on the 6128), the ROMs of emu/cpc/roms, the Gate Array, the CRTC (crtc.fs), the 8255 (PPI),
\ the AY-3-8912 (ay.fs), the tape (tape.fs), the disc (fdc.fs), the keyboard, snapshots (snapshot.fs) and
\ the loading of files (media.fs). INCLUDE emu/cpc/cpc.fs loads the words into the vocabulary
\ CPC. CPC-464, CPC-664 or CPC-6128 choose the machine of the next MACHINE-START.
\
\ Wait states. The Gate Array holds /WAIT of the Z80 for 3 T-states of every 4, and the Z80 looks at /WAIT in
\ one T-state of each machine cycle that uses the bus (Zilog Z80 CPU User Manual): the second T-state of an
\ opcode fetch, a memory read or a memory write; the third of an I/O cycle (the second plus the wait state it
\ always has); the fourth of the cycle that acknowledges an interrupt (two wait states of its own). Here the
\ T-state that the Gate Array lets through is the one at 1 modulo 4, so a memory cycle starts at a multiple of 4,
\ an I/O cycle at 3 modulo 4, and an acknowledge at 2 modulo 4; a cycle that would start earlier waits.
\ Cycles without the bus are not stretched. So NOP takes 4 T-states, LD A,(HL) 8, ADD HL,BC 12, PUSH BC 16,
\ OUT (n),A 12, OUT (C),A 16 (the "NOPs" of the CPC: 1, 2, 3, 4, 3, 4).
\
\ Ports, decoded by the low bits of the high byte (a port may choose several devices at once):
\ - A15 0: the Gate Array (and on the 6128 the RAM banking when the bits 7-6 of the byte are 11). Write only.
\ - A14 0: the CRTC, by A9 A8: 00 choose a register, 01 write it, 10 read the status, 11 read the register.
\ - A13 0: write: the upper ROM.
\ - A11 0: the 8255, by A9 A8: port A, port B, port C, control.
\ - A10 and A7 0: the floppy disc controller of the 664 and the 6128 (fdc.fs).
\ A port is read or written 2 T-states into its cycle. What nothing drives reads $FF.
\
\ The Gate Array (byte bits 7-6): 00 choose a pen (bit 4: the border, else bits 3-0), 01 its colour (bits 4-0,
\ the hardware colour), 10 the mode (bits 1-0, taken at the start of the next horizontal sync), the lower ROM off
\ (bit 2), the upper ROM off (bit 3), and bit 4 clears the interrupt counter and the interrupt. 11: the RAM
\ banking of the 6128 (bits 2-0; the 464 and the 664 have no banking).
\ Interrupts: the Gate Array counts the ends of the horizontal syncs; at 52 it raises the interrupt and starts
\ again at 0. The second end of a horizontal sync after the start of a vertical sync clears the count, and raises
\ the interrupt if the count was 32 or more. The interrupt stays until the Z80 acknowledges it, which also clears
\ bit 5 of the count.
\
\ The 8255: port A to the data of the AY; port B input: bit 0 the vertical sync, bits 3-1 the distributor (7,
\ Amstrad), bit 4 1 (50 Hz), bit 5 1 (no expansion), bit 6 1 (no printer), bit 7 the tape (tape.fs); port C output:
\ bits 3-0 the keyboard row, bit 4 the tape motor, bit 5 the tape output, bits 7-6 the AY bus (00 nothing, 01
\ read, 10 write, 11 choose a register). A control word with bit 7 set chooses the directions (bit 4 port A,
\ bit 1 port B, bit 3 the high half of C, bit 0 the low half; 1 input) and clears the latches; with bit 7 clear it
\ sets or clears one bit of port C.
\ The AY register 14 reads the keyboard row of port C (rows 0-9, the others $FF) when its port A is an input
\ (register 7 bit 6 clear). Keys read 0 when pressed.
INCLUDE emu/z80/z80.fs
BASE @ DECIMAL
VOCABULARY CPC
ALSO Z80 ALSO CPC DEFINITIONS
INCLUDE emu/cpc/crtc.fs

VARIABLE KIND 2 KIND ! \ the machine of the next MACHINE-START: 0 the 464, 1 the 664, 2 the 6128
: CPC-464 ( -- ) 0 KIND ! ;
: CPC-664 ( -- ) 1 KIND ! ;
: CPC-6128 ( -- ) 2 KIND ! ;
VARIABLE MODEL \ the machine running
4000000 CONSTANT CPU-HZ
79872 CONSTANT FRAME-T \ 20 ms less 128 T: 312 lines of 64 us, the picture of the firmware

\ ---- The ROMs, in emu/cpc/roms next to this file
CREATE ROM-NAME 256 ALLOT VARIABLE ROM-NAME#
: DIRECTORY ( c-addr u -- c-addr u' ) \ up to the last / or \
 BEGIN DUP WHILE 2DUP + 1- C@ DUP [CHAR] / = SWAP [CHAR] \ = OR 0= WHILE 1- REPEAT THEN ;
CREATE ROMS-DIR 256 ALLOT VARIABLE ROMS-DIR#
SOURCEFILENAME DIRECTORY DUP ROMS-DIR# ! ROMS-DIR SWAP MOVE
S" roms/" ROMS-DIR ROMS-DIR# @ + SWAP DUP ROMS-DIR# +! MOVE
CREATE OS-ROM 16384 ALLOT CREATE BASIC-ROM 16384 ALLOT CREATE AMSDOS-ROM 16384 ALLOT
: ROM-LOAD ( c-addr u host -- ) \ 16 KiB from emu/cpc/roms; error -4591 if the file has another size
 >R ROMS-DIR ROM-NAME ROMS-DIR# @ MOVE ROMS-DIR# @ ROM-NAME# !
 DUP >R ROM-NAME ROM-NAME# @ + SWAP MOVE R> ROM-NAME# +!
 ROM-NAME ROM-NAME# @ R/O BIN OPEN-FILE THROW R> SWAP >R
 16385 R@ READ-FILE R> CLOSE-FILE THROW THROW 16384 <> IF -4591 THROW THEN ;
: ROM-FILE ( i -- c-addr u ) \ the seven ROMs: the OS and BASIC of the 464, 664 and 6128, then AMSDOS
 CASE 0 OF S" OS_464.ROM" ENDOF 1 OF S" BASIC_1.0.ROM" ENDOF 2 OF S" OS_664.ROM" ENDOF 3 OF S" BASIC_664.ROM" ENDOF
 4 OF S" OS_6128.ROM" ENDOF 5 OF S" BASIC_1.1.ROM" ENDOF S" AMSDOS_0.5.ROM" ROT ENDCASE ;
: ROM-READ ( i host -- ) >R ROM-FILE R> ROM-LOAD ;
DEFER ROM-GET ( i host -- ) ' ROM-READ IS ROM-GET \ an executable takes them from memory instead (scripts/build-exe.fs)
: ROMS-LOAD ( -- )
 MODEL @ 2* DUP OS-ROM ROM-GET 1+ BASIC-ROM ROM-GET MODEL @ IF 6 AMSDOS-ROM ROM-GET THEN ;

\ ---- Memory. MEMORY holds the RAM blocks of 16 KiB: 0-3 the 64 KiB that the screen uses, 4-7 the second 64 KiB
\ of the 6128. The banking of the 6128 (the PAL) puts these blocks at $0000, $4000, $8000 and $C000:
CREATE MEMORY 131072 ALLOT
CREATE BANKING 0 C, 1 C, 2 C, 3 C,  0 C, 1 C, 2 C, 7 C,  4 C, 5 C, 6 C, 7 C,  0 C, 3 C, 2 C, 7 C,
 0 C, 4 C, 2 C, 3 C,  0 C, 5 C, 2 C, 3 C,  0 C, 6 C, 2 C, 3 C,  0 C, 7 C, 2 C, 3 C,
VARIABLE RAM-CONFIG \ 0-7
VARIABLE ROM-FLAGS \ the Gate Array: bit 2 the lower ROM off, bit 3 the upper ROM off
VARIABLE UPPER-ROM \ the number written to $DFxx
: RAM-BLOCK ( slot -- host ) RAM-CONFIG @ 4 * + BANKING + C@ 14 LSHIFT MEMORY + ;
: UPPER ( -- host ) \ the ROM at $C000: AMSDOS as ROM 7 on the 664 and the 6128, BASIC for any other number
 MODEL @ IF UPPER-ROM @ 7 = IF AMSDOS-ROM EXIT THEN THEN BASIC-ROM ;
: MAP-SLOT ( slot -- ) \ writes go to the RAM always; reads to the ROM where it is on
 DUP RAM-BLOCK OVER 64 * 64 MAP-RAM
 DUP 0= ROM-FLAGS @ 4 AND 0= AND IF 64 0 DO OS-ROM I 256 * + I MAP-READ LOOP THEN
 3 = ROM-FLAGS @ 8 AND 0= AND IF UPPER 64 0 DO DUP I 256 * + 192 I + MAP-READ LOOP DROP THEN ;
: MAP-ROMS ( -- ) 0 MAP-SLOT 3 MAP-SLOT ;
: MAP-ALL ( -- ) 4 0 DO I MAP-SLOT LOOP ;

\ ---- Wait states
: MEMORY-WAIT ( address -- ) DROP CYCLES @ NEGATE 3 AND CYCLES +! ;
: IO-WAIT ( -- ) 3 CYCLES @ - 3 AND CYCLES +! ;
: ACK-WAIT ( -- ) 2 CYCLES @ - 3 AND CYCLES +! ;

\ ---- The Gate Array
\ The 32 hardware colours (27 different): the levels of red, green and blue, 0 (none), 1 (half), 2 (full).
CREATE HW-LEVELS
 1 C, 1 C, 1 C,  1 C, 1 C, 1 C,  0 C, 2 C, 1 C,  2 C, 2 C, 1 C,  0 C, 0 C, 1 C,  2 C, 0 C, 1 C,  0 C, 1 C, 1 C,  2 C, 1 C, 1 C,
 2 C, 0 C, 1 C,  2 C, 2 C, 1 C,  2 C, 2 C, 0 C,  2 C, 2 C, 2 C,  2 C, 0 C, 0 C,  2 C, 0 C, 2 C,  2 C, 1 C, 0 C,  2 C, 1 C, 2 C,
 0 C, 0 C, 1 C,  0 C, 2 C, 1 C,  0 C, 2 C, 0 C,  0 C, 2 C, 2 C,  0 C, 0 C, 0 C,  0 C, 0 C, 2 C,  0 C, 1 C, 0 C,  0 C, 1 C, 2 C,
 1 C, 0 C, 1 C,  1 C, 2 C, 1 C,  1 C, 2 C, 0 C,  1 C, 2 C, 2 C,  1 C, 0 C, 0 C,  1 C, 0 C, 2 C,  1 C, 1 C, 0 C,  1 C, 1 C, 2 C,
CREATE LEVEL-VALUES 0 C, 128 C, 255 C,
: HW-RGB ( colour -- rgb ) \ $RRGGBB
 3 * HW-LEVELS + { a } 0 3 0 DO 8 LSHIFT a I + C@ LEVEL-VALUES + C@ OR LOOP ;
CREATE PALETTE 17 ALLOT \ the hardware colours of pens 0-15 and of the border (16)
VARIABLE PEN VARIABLE SCREEN-MODE VARIABLE NEXT-MODE
VARIABLE INT-COUNT \ the counter of horizontal syncs, 0-63
VARIABLE AFTER-VSYNC \ ends of horizontal syncs since the start of the vertical sync, 2 when done
VARIABLE INT-RAISED \ -1 while the interrupt waits for the acknowledge
DEFER RAISED ( cycle -- ) ' DROP IS RAISED \ told of each interrupt raised (for the tests)
: RAISE ( cycle -- ) DUP RAISED -1 INT-RAISED ! NEVER INT-SET ;
: INT-CLEAR ( -- ) 0 INT-RAISED ! NEVER NEVER INT-SET ;
: GA-HSYNC-END ( cycle -- )
 1 INT-COUNT +! INT-COUNT @ 52 = IF 0 INT-COUNT ! DUP RAISE THEN
 AFTER-VSYNC @ 2 < IF 1 AFTER-VSYNC +! AFTER-VSYNC @ 2 = IF
   INT-COUNT @ 32 < 0= IF DUP RAISE THEN 0 INT-COUNT ! THEN THEN DROP ;
' GA-HSYNC-END IS HSYNC-END

\ ---- The picture. PICTURE is what the monitor shows: 272 lines of 768 dots (48 microseconds of 16 dots, the dots of
\ mode 2), each a hardware colour (0-31). The Gate Array draws each character of the CRTC (DRAW): in the picture
\ (DISPEN) the two bytes of the screen at MA and RA, in the colours and the mode of that moment; during a sync
\ black (colour 20); else the border. The monitor follows the syncs: a horizontal sync starts its line again
\ (BEAM-X, in characters, is -HOFF then) and goes to the next line; a vertical sync starts its picture again (BEAM-Y
\ is -VOFF then). With the timings of the firmware the 40 by 25 characters are in the middle: 4 characters of
\ border at the sides, 36 lines above, 36 below. Without syncs the monitor runs on by itself: lines of 68
\ characters, pictures of 320 lines (a little longer than the syncs of the firmware, so that those win).
768 CONSTANT PICTURE-W 272 CONSTANT PICTURE-H
CREATE PICTURE PICTURE-W PICTURE-H * ALLOT
14 CONSTANT HOFF 36 CONSTANT VOFF
VARIABLE BEAM-X VARIABLE BEAM-Y
\ The address of the Gate Array: MA13-12 to A15-14, RA2-0 to A13-11, MA9-0 to A10-1, and A0 the byte.
: SCREEN-ADDRESS ( -- address ) MA DUP $3000 AND 2 LSHIFT SWAP $3FF AND 2* OR VLC @ 7 AND 11 LSHIFT OR ;
\ COLOURED: for each byte, the 8 dots it makes in the mode and the colours of now (rebuilt when they change)
CREATE COLOURED 256 CELLS ALLOT VARIABLE COLOURS-OLD
: PEN-OF ( byte dot mode -- pen ) \ dot 0-7, in mode 2 dots
 { b d m } m 2 = IF b 7 d - RSHIFT 1 AND EXIT THEN
 m 1 = IF d 2/ { n } b 7 n - RSHIFT 1 AND b 3 n - RSHIFT 1 AND 2* OR EXIT THEN
 d 4 / { n } b 7 n - RSHIFT 1 AND b 3 n - RSHIFT 1 AND 2* OR
 m 0= IF b 5 n - RSHIFT 1 AND 2 LSHIFT OR b 1 n - RSHIFT 1 AND 3 LSHIFT OR THEN ;
: COLOURS ( -- )
 256 0 DO 0 8 0 DO J I SCREEN-MODE @ PEN-OF PALETTE + C@ I 8 * LSHIFT OR LOOP COLOURED I CELLS + ! LOOP
 0 COLOURS-OLD ! ;
: COLOURS-CHANGED ( -- ) -1 COLOURS-OLD ! ;
: EIGHT ( byte -- cell ) $0101010101010101 * ;
\ Monitor lines need not coincide with CRTC lines. Cache only the output
\ address; the two bytes in video RAM are still read at the character clock.
VARIABLE PICTURE-ROW VARIABLE ROW-WIDTH
: BEAM-Y! ( y -- )
 DUP BEAM-Y ! DUP PICTURE-H U< IF
  PICTURE-W * PICTURE + PICTURE-ROW ! 48 ROW-WIDTH !
 ELSE DROP 0 ROW-WIDTH ! THEN ;
: NEXT-LINE ( -- )
 HOFF NEGATE BEAM-X ! BEAM-Y @ 1+ DUP 320 VOFF - = IF DROP VOFF NEGATE THEN BEAM-Y! ;
: DRAW-CHARACTER ( -- )
 BEAM-X @ DUP ROW-WIDTH @ U< IF
  16 * PICTURE-ROW @ + { at }
  HSYNC-LEFT @ VSYNC-LEFT @ OR IF 20 EIGHT DUP at ! at 8 + ! ELSE
  DISPEN? IF COLOURS-OLD @ IF COLOURS THEN SCREEN-ADDRESS MEMORY + DUP C@ CELLS COLOURED + @ at !
   1+ C@ CELLS COLOURED + @ at 8 + !
  ELSE 16 PALETTE + C@ EIGHT DUP at ! at 8 + ! THEN THEN
 ELSE DROP THEN
 1 BEAM-X +! BEAM-X @ 68 HOFF - = IF NEXT-LINE THEN ;
' DRAW-CHARACTER IS DRAW
:NONAME 0 AFTER-VSYNC ! VOFF NEGATE BEAM-Y! ; IS VSYNC-START
:NONAME NEXT-MODE @ DUP SCREEN-MODE @ <> IF COLOURS-CHANGED THEN SCREEN-MODE ! NEXT-LINE ; IS HSYNC-START
: ACKNOWLEDGED ( -- ) INT-CLEAR INT-COUNT @ 31 AND INT-COUNT ! ;
: ACKNOWLEDGE ( -- ) ACK-WAIT ACKNOWLEDGED ;
: SET-INK ( colour -- )
 PALETTE PEN @ + { ink }
 DUP ink C@ = IF DROP EXIT THEN
 ink C! PEN @ 16 < IF COLOURS-CHANGED THEN ; \ the border is not in COLOURED
: GA-WRITE ( byte -- )
 DUP 6 RSHIFT CASE
  0 OF DUP 16 AND IF DROP 16 ELSE 15 AND THEN PEN ! ENDOF
  1 OF 31 AND SET-INK ENDOF
  2 OF DUP 3 AND NEXT-MODE ! DUP 12 AND ROM-FLAGS @ <> IF DUP 12 AND ROM-FLAGS ! MAP-ROMS THEN
   16 AND IF 0 INT-COUNT ! INT-CLEAR THEN ENDOF
  3 OF MODEL @ 2 = IF 7 AND RAM-CONFIG ! MAP-ALL ELSE DROP THEN ENDOF ENDCASE ;

\ ---- The AY-3-8912 (ay.fs)
INCLUDE emu/cpc/ay.fs
CREATE KEY-ROWS 16 ALLOT \ 0 bits: pressed
: KEYS-UP ( -- ) KEY-ROWS 16 255 FILL ;
VARIABLE PORT-A VARIABLE PORT-B VARIABLE PORT-C VARIABLE PPI-MODE \ the output latches, the last mode word
: AY-READ ( -- byte )
 AY-CHOSEN @ DUP 14 = IF DROP 7 AY-REGS + C@ 64 AND IF 14 AY-REGS + C@ ELSE PORT-C @ 15 AND KEY-ROWS + C@ THEN EXIT THEN
 DUP 16 < IF AY-REGS + C@ ELSE DROP 255 THEN ;
: AY-WRITE ( byte -- ) AY-CHOSEN @ DUP 16 < IF CYCLES @ AY-STORE ELSE 2DROP THEN ;
: AY-BUS ( -- ) \ what the AY does with the levels of port C and the latch of port A
 PORT-C @ 6 RSHIFT CASE 2 OF PORT-A @ AY-WRITE ENDOF 3 OF PORT-A @ DUP 16 < IF AY-CHOSEN ! ELSE DROP THEN ENDOF ENDCASE ;

\ ---- The tape (tape.fs) and the 8255
INCLUDE emu/cpc/tape.fs
: PPI-A ( -- byte ) PPI-MODE @ 16 AND IF PORT-C @ 6 RSHIFT 1 = IF AY-READ ELSE 255 THEN ELSE PORT-A @ THEN ;
: PPI-B ( -- byte ) PPI-MODE @ 2 AND IF CYCLES @ TAPE-TO $7E VSYNC? 1 AND OR TAPE-LEVEL @ 7 LSHIFT OR ELSE PORT-B @ THEN ;
: PPI-C ( -- byte ) PORT-C @ PPI-MODE @ DUP 8 AND IF $F0 ELSE 0 THEN SWAP 1 AND IF $0F OR THEN OR ;
: PPI-CONTROL ( byte -- )
 DUP 128 AND IF PPI-MODE ! 0 PORT-A ! 0 PORT-B ! 0 PORT-C ! AY-BUS EXIT THEN
 DUP 2/ 7 AND 1 SWAP LSHIFT SWAP 1 AND IF PORT-C @ OR ELSE INVERT PORT-C @ AND THEN PORT-C ! AY-BUS ;

\ ---- The disc (fdc.fs)
INCLUDE emu/cpc/fdc.fs
: FDC? ( port -- flag ) $0480 AND 0= MODEL @ 0<> AND ; \ the 464 has none

\ ---- Ports
\ A write that may move the next interrupt: RUN stops after this instruction, and RUN-TO looks again.
: CHANGED ( -- ) CYCLES @ RUN-LIMIT! ;
: IN-NOW ( port -- byte )
 CYCLES @ CRTC-TO 255 SWAP
 DUP $4000 AND 0= IF DUP 8 RSHIFT 3 AND CASE 2 OF CRTC-STATUS ENDOF 3 OF CRTC-READ ENDOF 255 SWAP ENDCASE ROT AND SWAP THEN
 DUP $0800 AND 0= IF DUP 8 RSHIFT 3 AND CASE 0 OF PPI-A ENDOF 1 OF PPI-B ENDOF 2 OF PPI-C ENDOF 255 SWAP ENDCASE ROT AND SWAP THEN
 DUP FDC? IF DUP $0100 AND IF DUP 1 AND IF FDC-READ ELSE FDC-STATUS THEN ROT AND SWAP THEN THEN
 DROP ;
: OUT-NOW ( byte port -- )
 CYCLES @ CRTC-TO
 DUP $8000 AND 0= IF OVER GA-WRITE CHANGED THEN
 DUP $4000 AND 0= IF DUP 8 RSHIFT 3 AND CASE 0 OF OVER CRTC-SELECT ENDOF 1 OF OVER CRTC-WRITE CHANGED ENDOF ENDCASE THEN
 DUP $2000 AND 0= IF OVER UPPER-ROM ! MAP-ROMS THEN
 DUP $0800 AND 0= IF CYCLES @ TAPE-TO DUP 8 RSHIFT 3 AND CASE
   0 OF OVER PORT-A ! AY-BUS ENDOF 1 OF OVER PORT-B ! ENDOF 2 OF OVER PORT-C ! AY-BUS ENDOF 3 OF OVER PPI-CONTROL ENDOF
  ENDCASE PORT-C @ TAPE-PORT THEN
 DUP FDC? IF DUP $0100 AND IF DUP 1 AND IF OVER FDC-WRITE THEN ELSE OVER 1 AND FDC-MOTOR ! THEN THEN 2DROP ;
: CPC-IN ( port -- byte ) IO-WAIT 2 CYCLES +! IN-NOW -2 CYCLES +! ;
: CPC-OUT ( byte port -- ) IO-WAIT 2 CYCLES +! OUT-NOW -2 CYCLES +! ;

\ ---- The machine
VARIABLE FRAMES \ pictures since MACHINE-START
VARIABLE FRAME-END \ the T-state at which the picture now running ends
: MACHINE-START ( -- ) \ power on
 KIND @ MODEL ! ROMS-LOAD MEMORY 131072 ERASE 0 RAM-CONFIG ! 0 ROM-FLAGS ! 0 UPPER-ROM !
 BUS-RESET MAP-ALL PORTS-RESET CONTEND-PAGES 256 2 FILL ['] MEMORY-WAIT CONTEND-XT !
 ['] CPC-IN PORT-IN-XT ! ['] CPC-OUT PORT-OUT-XT ! ['] ACKNOWLEDGE ACK-XT !
 PALETTE 17 ERASE 0 PEN ! 0 SCREEN-MODE ! 0 NEXT-MODE ! COLOURS-CHANGED PICTURE PICTURE-W PICTURE-H * 20 FILL
 0 BEAM-X ! 0 BEAM-Y! 0 INT-COUNT ! 2 AFTER-VSYNC ! 0 INT-RAISED !
 AY-POWER KEYS-UP 0 PORT-A ! 0 PORT-B ! 0 PORT-C ! $9B PPI-MODE !
 TAPE-POWER FDC-POWER CRTC-POWER POWER-ON 255 BUS-BYTE ! 0 FRAMES ! FRAME-T FRAME-END ! ;
: RUN-TO ( cycle -- ) \ the CPU and the CRTC; stops at the end of each horizontal sync, where interrupts come
 BEGIN DUP CYCLES @ > WHILE DUP NEXT-HSYNC-END MIN RUN CYCLES @ CRTC-TO REPEAT DROP ;
: FRAME ( -- ) \ one picture; its sound in SAMPLES
 AY-SAMPLES-START FRAME-END @ DUP RUN-TO AY-NOW FRAME-T FRAME-END +! 1 FRAMES +! ;

\ ---- Snapshots (snapshot.fs)
INCLUDE emu/cpc/snapshot.fs

\ ---- Files (media.fs)
INCLUDE emu/cpc/media.fs

PREVIOUS PREVIOUS DEFINITIONS BASE !
