\ Run from the repository root: sigma emu/cpc/tests/run.fs   Exit code 1 when a check fails.
\ Checks of emu/cpc/cpc.fs: the wait states of the Gate Array (how many NOPs each instruction takes), the
\ interrupts, the memory and the ROMs, the 8255 and the keyboard, and a 464 that types in BASIC.
INCLUDE emu/cpc/cpc.fs
ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK ( actual expected c-addr u -- )
 2SWAP 2DUP = IF 2DROP 2DROP ELSE 2SWAP ." FAIL " TYPE ."  expected " . ." actual " . CR 1 FAILURES +! THEN 1 CHECKS +! ;

\ ---- NOPs. FRESH: a 464 with the ROMs off, NOPs everywhere, PC $4000, SP $8000, interrupts off, CYCLES 0.
\ BYTES puts the instruction at $4000; NOPS runs it alone (RUN to 1) and counts the microseconds up to the start
\ of the next opcode fetch, which waits for the next multiple of 4.
: FRESH ( -- )
 CPC-464 MACHINE-START $8C GA-WRITE MEMORY 65536 ERASE $4000 R.PC ! $8000 R.SP ! 0 CYCLES ! 0 AF! ;
: BYTES ( b1 .. bn n -- ) DUP 0 ?DO DUP I - PICK $4000 I + WRITE LOOP 0 ?DO DROP LOOP ;
: NOPS ( expected c-addr u -- ) 1 RUN CYCLES @ 3 + 4 / -ROT CHECK ;
: TEST-NOPS ( -- )
 FRESH $00 1 BYTES 1 S" NOP" NOPS
 FRESH $41 1 BYTES 1 S" LD B,C" NOPS
 FRESH $3E 5 2 BYTES 2 S" LD A,n" NOPS
 FRESH $7E 1 BYTES 2 S" LD A,(HL)" NOPS
 FRESH $77 1 BYTES 2 S" LD (HL),A" NOPS
 FRESH $36 5 2 BYTES 3 S" LD (HL),n" NOPS
 FRESH $3A 0 $90 3 BYTES 4 S" LD A,(nn)" NOPS
 FRESH $32 0 $90 3 BYTES 4 S" LD (nn),A" NOPS
 FRESH $01 0 $90 3 BYTES 3 S" LD BC,nn" NOPS
 FRESH $2A 0 $90 3 BYTES 5 S" LD HL,(nn)" NOPS
 FRESH $22 0 $90 3 BYTES 5 S" LD (nn),HL" NOPS
 FRESH $F9 1 BYTES 2 S" LD SP,HL" NOPS
 FRESH $C5 1 BYTES 4 S" PUSH BC" NOPS
 FRESH $C1 1 BYTES 3 S" POP BC" NOPS
 FRESH $04 1 BYTES 1 S" INC B" NOPS
 FRESH $03 1 BYTES 2 S" INC BC" NOPS
 FRESH $34 1 BYTES 3 S" INC (HL)" NOPS
 FRESH $09 1 BYTES 3 S" ADD HL,BC" NOPS
 FRESH $C6 5 2 BYTES 2 S" ADD A,n" NOPS
 FRESH $C3 0 $40 3 BYTES 3 S" JP nn" NOPS
 FRESH $18 0 2 BYTES 3 S" JR e" NOPS
 FRESH $40 R.F ! $20 0 2 BYTES 2 S" JR NZ not taken" NOPS
 FRESH $20 0 2 BYTES 3 S" JR NZ taken" NOPS
 FRESH $200 R.BC ! $10 0 2 BYTES 4 S" DJNZ taken" NOPS
 FRESH $100 R.BC ! $10 0 2 BYTES 3 S" DJNZ not taken" NOPS
 FRESH $CD 0 $50 3 BYTES 5 S" CALL nn" NOPS
 FRESH $40 R.F ! $C4 0 $50 3 BYTES 3 S" CALL NZ not taken" NOPS
 FRESH $C9 1 BYTES 3 S" RET" NOPS
 FRESH $C0 1 BYTES 4 S" RET NZ taken" NOPS
 FRESH $40 R.F ! $C0 1 BYTES 2 S" RET NZ not taken" NOPS
 FRESH $FF 1 BYTES 4 S" RST 38" NOPS
 FRESH $E3 1 BYTES 6 S" EX (SP),HL" NOPS
 FRESH $D9 1 BYTES 1 S" EXX" NOPS
 FRESH $E9 1 BYTES 1 S" JP (HL)" NOPS
 FRESH $76 1 BYTES 1 S" HALT" NOPS
 FRESH $ED $56 2 BYTES 2 S" IM 1" NOPS
 FRESH $FF R.A ! $D3 $FF 2 BYTES 3 S" OUT (n),A" NOPS
 FRESH $FF R.A ! $DB $FF 2 BYTES 3 S" IN A,(n)" NOPS
 FRESH $FFFF R.BC ! $ED $79 2 BYTES 4 S" OUT (C),A" NOPS
 FRESH $FFFF R.BC ! $ED $78 2 BYTES 4 S" IN A,(C)" NOPS
 FRESH $ED $A0 2 BYTES 5 S" LDI" NOPS
 FRESH 2 R.BC ! $ED $B0 2 BYTES 6 S" LDIR again" NOPS
 FRESH 1 R.BC ! $ED $B0 2 BYTES 5 S" LDIR last" NOPS
 FRESH $ED $A1 2 BYTES 4 S" CPI" NOPS
 FRESH 2 R.BC ! 1 R.A ! $ED $B1 2 BYTES 6 S" CPIR again" NOPS
 FRESH $FFFF R.BC ! $ED $A3 2 BYTES 5 S" OUTI" NOPS
 FRESH $FFFF R.BC ! $ED $A2 2 BYTES 5 S" INI" NOPS
 FRESH $ED $4A 2 BYTES 4 S" ADC HL,BC" NOPS
 FRESH $ED $44 2 BYTES 2 S" NEG" NOPS
 FRESH $ED $57 2 BYTES 3 S" LD A,I" NOPS
 FRESH $ED $6F 2 BYTES 5 S" RLD" NOPS
 FRESH $ED $43 0 $90 4 BYTES 6 S" LD (nn),BC" NOPS
 FRESH $CB $00 2 BYTES 2 S" RLC B" NOPS
 FRESH $CB $46 2 BYTES 3 S" BIT 0,(HL)" NOPS
 FRESH $CB $C6 2 BYTES 4 S" SET 0,(HL)" NOPS
 FRESH $DD $21 0 $90 4 BYTES 4 S" LD IX,nn" NOPS
 FRESH $DD $7E 5 3 BYTES 5 S" LD A,(IX+d)" NOPS
 FRESH $DD $36 5 7 4 BYTES 6 S" LD (IX+d),n" NOPS
 FRESH $DD $34 5 3 BYTES 6 S" INC (IX+d)" NOPS
 FRESH $DD $E5 2 BYTES 5 S" PUSH IX" NOPS
 FRESH $DD $E1 2 BYTES 4 S" POP IX" NOPS
 FRESH $DD $E3 2 BYTES 7 S" EX (SP),IX" NOPS
 FRESH $DD $09 2 BYTES 4 S" ADD IX,BC" NOPS
 FRESH $DD $CB 5 $46 4 BYTES 6 S" BIT 0,(IX+d)" NOPS
 FRESH $DD $CB 5 $C6 4 BYTES 7 S" SET 0,(IX+d)" NOPS
 \ The acknowledge (decided here, from the wait states of the Z80; no table): IM 1 at once at 0 waits to 2,
 \ 7 T-states to 9, the pushes at 12 and 16, the next fetch at 20: 5. IM 2 reads the vector at 20 and 24: 7.
 FRESH 1 R.IM ! 1 IFF1 ! 0 RAISE 5 S" IM 1 interrupt" NOPS
 R.PC @ $38 S" IM 1 PC" CHECK INT-RAISED @ 0 S" acknowledge clears it" CHECK
 FRESH 2 R.IM ! 1 IFF1 ! $90 R.I ! 0 RAISE 7 S" IM 2 interrupt" NOPS ;

\ ---- Interrupts of the Gate Array with the CRTC of the firmware: 64 characters a line, 312 lines
: CRTC! ( value reg -- ) CRTC-SELECT CRTC-WRITE ;
: FIRMWARE-CRTC ( -- ) \ R0-R9 as the firmware sets them
 63 0 CRTC! 40 1 CRTC! 46 2 CRTC! $8E 3 CRTC! 38 4 CRTC! 0 5 CRTC! 25 6 CRTC! 30 7 CRTC! 0 8 CRTC! 7 9 CRTC! ;
VARIABLE RAISED-AT
: NEXT-RAISE ( -- cycle ) \ runs the CRTC until the Gate Array raises the interrupt, then clears it
 BEGIN INT-RAISED @ 0= WHILE CRTC-AT @ 4 + CRTC-TO REPEAT INT-FROM @ INT-CLEAR ;
: TEST-INTERRUPTS ( -- )
 FRESH FIRMWARE-CRTC CRTC-POWER 0 INT-COUNT ! 2 AFTER-VSYNC !
 \ CRTC-POWER cleared the registers: set them again, the counters at the start of a picture
 FIRMWARE-CRTC
 \ The first end of a horizontal sync: characters 46-59 of line 0 end at 60 * 4
 NEXT-HSYNC-END 240 S" first end of sync" CHECK
 \ VCC 30 starts the vertical sync at line 240; its second end of sync after that clears the count. Interrupts
 \ come every 52 lines: lines 51, 103, 155, 207; the count is 32 at line 240 + 1, so it raises there too and
 \ starts again: lines 241, 293, then at the next picture 312 + 33 ...
 NEXT-RAISE 51 256 * 240 + S" interrupt 1" CHECK
 NEXT-RAISE 103 256 * 240 + S" interrupt 2" CHECK
 NEXT-RAISE DROP NEXT-RAISE 207 256 * 240 + S" interrupt 4" CHECK
 NEXT-RAISE 241 256 * 240 + S" interrupt at the vertical sync" CHECK
 INT-COUNT @ 0 S" count cleared" CHECK
 NEXT-RAISE 293 256 * 240 + S" interrupt after it" CHECK
 NEXT-RAISE 345 256 * 240 + S" interrupt in the next picture" CHECK
 \ Clearing with the Gate Array (bit 4) restarts the count: 52 lines from there
 CRTC-AT @ 0 INT-COUNT ! $9C GA-WRITE DROP NEXT-RAISE 397 256 * 240 + S" next after the clear" CHECK
 \ The vertical sync shows in port B bit 0 during its 16 lines
 FRESH FIRMWARE-CRTC 240 256 * 8 + CRTC-TO PPI-B 1 AND 1 S" vsync in port B" CHECK
 256 256 * 8 + CRTC-TO PPI-B 1 AND 0 S" vsync over" CHECK ;

: VSYNC-START-AT ( -- cycle ) \ runs the CRTC to the next start of a vertical sync
 BEGIN VSYNC? WHILE CRTC-AT @ 4 + CRTC-TO REPEAT BEGIN VSYNC? 0= WHILE CRTC-AT @ 4 + CRTC-TO REPEAT CRTC-AT @ ;
: TEST-CRTC ( -- )
 \ R5 = 4: 39 rows of 8 lines and 4 lines of adjust, 316 lines; the vertical sync starts at line 240 each time
 FRESH FIRMWARE-CRTC 4 5 CRTC! CRTC-POWER FIRMWARE-CRTC 4 5 CRTC!
 VSYNC-START-AT 240 256 * S" first vsync" CHECK VSYNC-START-AT 316 240 + 256 * S" vsync after the adjust" CHECK
 \ MA: at line 8 (row 1) it starts at R12 R13 + R1; at line 7 it is still the row of R12 R13
 $30 12 CRTC! 0 13 CRTC! CRTC-POWER FIRMWARE-CRTC $30 12 CRTC! 0 13 CRTC! 0 CRTC-AT ! NEW-FRAME
 7 256 * CRTC-TO MA-ROW @ $3000 S" MA in row 0" CHECK 8 256 * CRTC-TO MA-ROW @ $3000 40 + S" MA in row 1" CHECK
 VCC @ 1 S" VCC in row 1" CHECK VLC @ 0 S" VLC in row 1" CHECK
 \ The picture ends after row 38: line 312 is row 0 again with MA from R12 R13
 312 256 * CRTC-TO VCC @ 0 S" new picture" CHECK MA-ROW @ $3000 S" MA of the new picture" CHECK ;

\ ---- The picture with the CPU: a loop that changes the border colour, OUT (C),A (4 NOPs), OUT (C),E (4 NOPs),
\ JR (3 NOPs), makes bands of 4 and 7 characters (64 and 112 dots) on the lines of the border.
: PICTURES ( n -- ) 0 ?DO FRAME LOOP ;
CREATE CHANGES 64 CELLS ALLOT VARIABLE CHANGES#
: RUN-LENGTHS ( line -- n1 n2 ) \ the lengths of the 2nd and 3rd runs of one colour in the line
 PICTURE-W * PICTURE + { at } 0 CHANGES# !
 PICTURE-W 1 DO at I + C@ at I 1- + C@ <> CHANGES# @ 64 < AND IF I CHANGES CHANGES# @ CELLS + ! 1 CHANGES# +! THEN LOOP
 CHANGES CELL+ @ CHANGES @ - CHANGES 2 CELLS + @ CHANGES CELL+ @ - ;
: TEST-RASTER ( -- )
 FRESH FIRMWARE-CRTC $10 $7F00 OUT-NOW
 $F3 $01 $10 $7F $3E $54 $1E $4B $ED $79 $ED $59 $18 $FA 14 BYTES \ DI LD BC,7F10 LD A,54 LD E,4B OUT (C),A OUT (C),E JR
 3 PICTURES 10 RUN-LENGTHS 2DUP 64 112 D= >R 112 64 D= R> OR TRUE S" bands of 4 and 7 us" CHECK ;

\ ---- The dots of the modes, against values worked out by hand from the layout of the bytes (not from PEN-OF):
\ pen n in colour n, the border in colour 31; bytes at $0000-$0002 (row 0, line 0) and $0800 (line 1); the CPU halts.
VARIABLE TOP VARIABLE LEFT
: FIND-PICTURE ( -- ) \ the first dot that is not border
 PICTURE-W PICTURE-H * 0 DO PICTURE I + C@ 31 <> IF I PICTURE-W /MOD TOP ! LEFT ! LEAVE THEN LOOP ;
: DOT ( line x -- colour ) SWAP TOP @ + PICTURE-W * SWAP LEFT @ + + PICTURE + C@ ;
: MODE-PICTURE ( b0 b1 b2 b800 mode -- )
 FRESH FIRMWARE-CRTC $80 OR GA-WRITE 16 0 DO I GA-WRITE I $40 OR GA-WRITE LOOP 16 GA-WRITE $5F GA-WRITE
 $0800 WRITE 2 WRITE 1 WRITE 0 WRITE $F3 $76 2 BYTES 3 PICTURES FIND-PICTURE ;
: TEST-MODES ( -- )
 $80 $0A $20 $45 0 MODE-PICTURE
 0 0 DOT 1 S" mode 0: $80 gives pen 1" CHECK 0 3 DOT 1 S" mode 0: 4 dots wide" CHECK 0 4 DOT 0 S" mode 0: then pen 0" CHECK
 0 8 DOT 10 S" mode 0: $0A gives pen 10" CHECK 0 16 DOT 4 S" mode 0: $20 gives pen 4" CHECK
 1 4 DOT 11 S" mode 0: $45 on line 1 gives pen 11 second" CHECK 1 0 DOT 0 S" mode 0: and pen 0 first" CHECK
 $88 $21 0 0 1 MODE-PICTURE
 0 0 DOT 3 S" mode 1: $88 gives pen 3" CHECK 0 1 DOT 3 S" mode 1: 2 dots wide" CHECK 0 2 DOT 0 S" mode 1: then pen 0" CHECK
 0 12 DOT 1 S" mode 1: $21, third dot pen 1" CHECK 0 14 DOT 2 S" mode 1: fourth dot pen 2" CHECK
 $81 0 0 0 2 MODE-PICTURE
 0 0 DOT 1 S" mode 2: bit 7 first" CHECK 0 1 DOT 0 S" mode 2: one dot wide" CHECK 0 7 DOT 1 S" mode 2: bit 0 last" CHECK
 TOP @ 36 S" the picture starts 36 lines down" CHECK LEFT @ 64 S" and 4 characters in" CHECK ;

\ ---- Memory and ROMs
: TEST-MEMORY ( -- )
 CPC-464 MACHINE-START 0 READ OS-ROM C@ S" lower ROM at 0" CHECK $C000 READ BASIC-ROM C@ S" BASIC at C000" CHECK
 $AA 0 WRITE 0 READ OS-ROM C@ S" write under the ROM" CHECK MEMORY C@ $AA S" goes to the RAM" CHECK
 $84 GA-WRITE 0 READ $AA S" lower ROM off" CHECK $C000 READ BASIC-ROM C@ S" upper still on" CHECK
 7 $DF00 OUT-NOW $C000 READ BASIC-ROM C@ S" 464: ROM 7 is BASIC" CHECK
 $C3 GA-WRITE $55 $4000 WRITE $4000 MEMORY + C@ $55 S" 464: no banking" CHECK
 CPC-6128 MACHINE-START 7 $DF00 OUT-NOW $C000 READ AMSDOS-ROM C@ S" 6128: ROM 7 is AMSDOS" CHECK
 AMSDOS-ROM C@ 1 S" AMSDOS is a background ROM" CHECK
 3 $DF00 OUT-NOW $C000 READ BASIC-ROM C@ S" 6128: ROM 3 is BASIC" CHECK
 $8C GA-WRITE $C4 GA-WRITE $66 $4000 WRITE $4000 MEMORY + C@ 0 S" config 4: not block 1" CHECK
 $10000 MEMORY + C@ $66 S" config 4: block 4 at 4000" CHECK
 $C2 GA-WRITE $77 $0000 WRITE $10000 MEMORY + C@ $77 S" config 2: block 4 at 0" CHECK
 $C1 GA-WRITE $88 $C000 WRITE $1C000 MEMORY + C@ $88 S" config 1: block 7 at C000" CHECK
 $C0 GA-WRITE $99 $C000 WRITE $C000 MEMORY + C@ $99 S" config 0" CHECK ;

\ ---- The 8255 and the keyboard through the AY
: AY! ( value reg -- ) \ as the firmware does it: register, then value, through port A and port C
 $F400 OUT-NOW $C0 $F600 OUT-NOW 0 $F600 OUT-NOW $F400 OUT-NOW $80 $F600 OUT-NOW 0 $F600 OUT-NOW ;
: KEY-ROW@ ( row -- byte )
 $82 $F700 OUT-NOW 14 $F400 OUT-NOW $C0 $F600 OUT-NOW 0 $F600 OUT-NOW
 $92 $F700 OUT-NOW $40 OR $F600 OUT-NOW $F400 IN-NOW 0 $F600 OUT-NOW $82 $F700 OUT-NOW ;
: TEST-PPI ( -- )
 CPC-464 MACHINE-START 9 R.BC ! 0 7 AY! $3F 7 AY! 7 AY-REGS + C@ $3F S" AY register 7" CHECK
 $FFF 0 AY! 0 AY-REGS + C@ $FF S" AY register 0" CHECK $FFF 1 AY! 1 AY-REGS + C@ 15 S" AY register 1 has 4 bits" CHECK
 $3F 7 AY! KEYS-UP 5 KEY-ROW@ $FF S" no key" CHECK
 $7F 5 KEY-ROWS + C! 5 KEY-ROW@ $7F S" space" CHECK 4 KEY-ROW@ $FF S" other row" CHECK
 $7F 9 KEY-ROWS + C! 9 KEY-ROW@ $7F S" row 9" CHECK 10 KEY-ROW@ $FF S" row 10" CHECK
 $F500 IN-NOW $FE AND $7E S" port B" CHECK
 $55 $F600 OUT-NOW $F600 IN-NOW $55 S" port C reads its latch" CHECK
 $07 $F700 OUT-NOW $F600 IN-NOW $5D S" set bit 3 of port C" CHECK
 $0F $F700 OUT-NOW $F600 IN-NOW $DD S" set bit 7 of port C" CHECK
 $0E $F700 OUT-NOW $F600 IN-NOW $5D S" clear bit 7 of port C" CHECK ;

\ ---- A 464 that types PRINT 67-25 and shows 42. The screen is read back through the font of the OS ROM
\ ($3800): mode 1, pen 1 on pen 0, 40 by 25 from $C000.
: SCREEN-CHAR ( column row -- char ) \ 0 when no character of the font is there
 { c r } 8 0 DO r 80 * c 2* + I 2048 * + $C000 + MEMORY + DUP C@ $F0 AND SWAP 1+ C@ 4 RSHIFT OR LOOP
 256 0 DO TRUE 8 0 DO OS-ROM $3800 + J 8 * + I + C@ 9 I - PICK = AND LOOP IF 8 0 DO DROP LOOP I UNLOOP EXIT THEN LOOP
 8 0 DO DROP LOOP 0 ;
: SCREEN-HAS? ( c-addr u -- flag ) \ somewhere on a line
 { a u } 25 0 DO 41 u - 0 DO TRUE u 0 DO J I + K SCREEN-CHAR a I + C@ = AND LOOP IF UNLOOP UNLOOP TRUE EXIT THEN LOOP LOOP FALSE ;
: PRESS ( row bit -- ) 1 SWAP LSHIFT INVERT SWAP KEY-ROWS + C! 3 PICTURES KEYS-UP 3 PICTURES ;
: TEST-TYPING ( -- )
 CPC-464 MACHINE-START 150 PICTURES S" Ready" SCREEN-HAS? TRUE S" Ready" CHECK
 3 3 PRESS 6 2 PRESS 4 3 PRESS 5 6 PRESS 6 3 PRESS 5 7 PRESS \ PRINT and a space
 6 0 PRESS 5 1 PRESS 3 1 PRESS 8 1 PRESS 6 1 PRESS 2 2 PRESS 20 PICTURES \ 67-25 and RETURN
 S" print 67-25" SCREEN-HAS? TRUE S" typed (no shift: small letters)" CHECK S" 42" SCREEN-HAS? TRUE S" answer" CHECK ;

: PRINT-HIMEM ( -- ) \ print himem and RETURN
 3 3 PRESS 6 2 PRESS 4 3 PRESS 5 6 PRESS 6 3 PRESS 5 7 PRESS 5 4 PRESS 4 3 PRESS 4 6 PRESS 7 2 PRESS 4 6 PRESS
 2 2 PRESS 20 PICTURES ;
: TEST-AMSDOS ( -- ) \ AMSDOS takes its memory at power on: HIMEM is 42619 on the 6128 and the 664, 43903 on the 464
 CPC-6128 MACHINE-START 200 PICTURES PRINT-HIMEM S" 42619" SCREEN-HAS? TRUE S" 6128 HIMEM" CHECK
 CPC-664 MACHINE-START 200 PICTURES PRINT-HIMEM S" 42619" SCREEN-HAS? TRUE S" 664 HIMEM" CHECK
 CPC-464 MACHINE-START 150 PICTURES PRINT-HIMEM S" 43903" SCREEN-HAS? TRUE S" 464 HIMEM" CHECK ;

\ ---- The sound, against values worked out by hand: 50 pictures are 50 x 79872 T-states = 0.99840 s, 47923 samples
\ (48000 a second); a tone of period 100 is 1000000 / (16 x 100) = 625 Hz, so 624 rises; a falling ramp of the
\ envelope with R11-R12 = 100 lasts 256 x 100 µs = 25.6 ms, so 39 ramps (and 39 jumps up).
VARIABLE SAMPLES-SEEN VARIABLE UPS VARIABLE LAST-LEFT VARIABLE MOST-RIGHT VARIABLE MOST-LEFT
: HEAR ( left right -- ) \ one sample
 MOST-RIGHT @ MAX MOST-RIGHT ! DUP MOST-LEFT @ MAX MOST-LEFT !
 DUP 10000 < 0= LAST-LEFT @ 10000 < AND IF 1 UPS +! THEN LAST-LEFT ! ;
: LISTEN ( pictures -- ) \ counts the samples and the rises of the left channel past 10000, the loudest of each
 0 SAMPLES-SEEN ! 0 UPS ! 0 LAST-LEFT ! 0 MOST-RIGHT ! 0 MOST-LEFT !
 0 ?DO FRAME SAMPLE# @ SAMPLES-SEEN +! SAMPLE# @ 0 ?DO SAMPLES I 4 * + DUP W@ SWAP 2 + W@ HEAR LOOP LOOP ;
: QUIET ( -- ) FRESH $F3 $76 2 BYTES ;
: TEST-SOUND ( -- )
 QUIET 100 0 AY! 0 1 AY! $3E 7 AY! 15 8 AY! 0 9 AY! 0 10 AY!
 50 LISTEN SAMPLES-SEEN @ 47923 S" samples in 50 pictures" CHECK UPS @ 624 S" a tone of 625 Hz" CHECK
 MOST-LEFT @ 32767 2* 3 / S" A at 15 on the left: 2 / 3" CHECK MOST-RIGHT @ 0 S" C off: the right is silent" CHECK
 QUIET $3F 7 AY! 15 9 AY! 50 LISTEN MOST-LEFT @ 32767 3 / S" B without tone and noise: 1 / 3 on the left" CHECK
 MOST-RIGHT @ 32767 3 / S" and 1 / 3 on the right" CHECK
 QUIET $3F 7 AY! 16 8 AY! 100 11 AY! 0 12 AY! 8 13 AY! 50 LISTEN UPS @ 39 S" falling ramps of 25.6 ms" CHECK
 MOST-LEFT @ 32767 2* 3 / S" the ramp starts at 15" CHECK
 QUIET $37 7 AY! 15 8 AY! 50 LISTEN UPS @ 1000 > TRUE S" noise on A" CHECK
 QUIET $2B 7 AY! 15 8 AY! 15 9 AY! 50 LISTEN MOST-RIGHT @ 32767 3 / S" B with noise on the right" CHECK
 MOST-LEFT @ 32767 S" A steady and B with noise: all on the left" CHECK ;

TEST-NOPS TEST-INTERRUPTS TEST-CRTC TEST-RASTER TEST-MODES TEST-SOUND TEST-MEMORY TEST-PPI TEST-TYPING TEST-AMSDOS DEPTH 0 S" data stack" CHECK
CHECKS @ . ." checks, " FAILURES @ . ." failures" CR
FAILURES @ [IF] -4599 THROW [THEN] BYE
