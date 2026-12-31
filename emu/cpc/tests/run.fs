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
: TEST-DISPLAY ( -- )
 \ Each write changes the next character on the same monitor line.
 0 CRTC-TYPE ! FRESH FIRMWARE-CRTC 16 GA-WRITE $5F GA-WRITE
 4 CRTC-TO 1 1 CRTC! 8 CRTC-TO 40 1 CRTC! 12 CRTC-TO
 0 6 CRTC! 16 CRTC-TO 25 6 CRTC! 20 CRTC-TO
 $30 8 CRTC! 24 CRTC-TO 0 8 CRTC! 28 CRTC-TO
 7 0 DO PICTURE I 16 * + C@ I 1 AND 31 * S" display and border after R1/R6/R8 writes" CHECK LOOP
 1 CRTC-TYPE ! FRESH FIRMWARE-CRTC $30 8 CRTC! DISPEN? TRUE S" type 1 ignores R8 blanking" CHECK
 \ Without horizontal sync the monitor wraps after x=53, independently of R0.
 0 3 CRTC! 16 GA-WRITE $5F GA-WRITE 0 6 CRTC!
 68 4 * CRTC-TO PICTURE PICTURE-W + C@ 20 S" negative beam X does not draw" CHECK
 69 4 * CRTC-TO PICTURE PICTURE-W + C@ 31 S" first dot after monitor wrap" CHECK
 VSYNC-START 0 BEAM-X ! BEAM-Y @ VOFF NEGATE S" vertical sync resets monitor" CHECK
 0 6 CRTC! 16 GA-WRITE $41 GA-WRITE DRAW PICTURE C@ 31 S" vertical blank leaves picture intact" CHECK
 FRESH FIRMWARE-CRTC 4 CRTC-TO PICTURE C@ 0 S" power resets the picture row" CHECK ;
: TEST-CRTC ( -- )
 \ R5 = 4: 39 rows of 8 lines and 4 lines of adjust, 316 lines; the vertical sync starts at line 240 each time
 FRESH FIRMWARE-CRTC 4 5 CRTC! CRTC-POWER FIRMWARE-CRTC 4 5 CRTC!
 VSYNC-START-AT 240 256 * S" first vsync" CHECK VSYNC-START-AT 316 240 + 256 * S" vsync after the adjust" CHECK
 \ MA: at line 8 (row 1) it starts at R12 R13 + R1; at line 7 it is still the row of R12 R13
 $30 12 CRTC! 0 13 CRTC! CRTC-POWER FIRMWARE-CRTC $30 12 CRTC! 0 13 CRTC! 0 CRTC-AT ! NEW-FRAME
 7 256 * CRTC-TO MA-ROW @ $3000 S" MA in row 0" CHECK 8 256 * CRTC-TO MA-ROW @ $3000 40 + S" MA in row 1" CHECK
 VCC @ 1 S" VCC in row 1" CHECK VLC @ 0 S" VLC in row 1" CHECK
 \ The picture ends after row 38: line 312 is row 0 again with MA from R12 R13
 312 256 * CRTC-TO VCC @ 0 S" new picture" CHECK MA-ROW @ $3000 S" MA of the new picture" CHECK
 \ The status of type 1: bit 5 in the vertical border (rows 25-38 here, lines 200-311), 0 in the picture; type 0 $FF
 FRESH FIRMWARE-CRTC CRTC-POWER FIRMWARE-CRTC 0 CRTC-AT ! NEW-FRAME
 100 256 * CRTC-TO CRTC-STATUS 0 S" type 1 status in the picture" CHECK
 210 256 * CRTC-TO CRTC-STATUS $20 S" type 1 status in the border" CHECK
 0 CRTC-KIND ! CRTC-STATUS $FF S" type 0 status" CHECK 1 CRTC-KIND !
 \ R0 set below HCC (plustest test 2): HCC counts on through 255 to R0 = 63; the sync at R2 = 46 comes first,
 \ (46 - 125) mod 256 = 177 characters on, and lasts 14
 FRESH FIRMWARE-CRTC 125 HCC ! 0 HSYNC-LEFT ! NEXT-HSYNC-END CRTC-AT @ - 177 14 + 4 * S" next sync end, HCC past R0" CHECK
 \ R2 past R0: no sync in this line, and the next line has none either; the bound is the end of this line
 70 2 CRTC! 10 HCC ! NEXT-HSYNC-END CRTC-AT @ - 63 10 - 1+ 4 * S" next sync end, R2 past R0" CHECK ;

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
: TEST-INK ( -- )
 FRESH COLOURS
 15 GA-WRITE $5F GA-WRITE $7F GA-WRITE
 COLOURS-OLD @ TRUE S" same ink preserves pending update" CHECK
 COLOURS $7F GA-WRITE COLOURS-OLD @ 0 S" same masked ink reuses table" CHECK
 16 GA-WRITE $45 GA-WRITE 16 PALETTE + C@ 5 S" border colour changes" CHECK
 COLOURS-OLD @ 0 S" border leaves table valid" CHECK
 $8D GA-WRITE HSYNC-START 0 GA-WRITE $40 GA-WRITE
 COLOURS-OLD @ TRUE S" same ink preserves mode change" CHECK ;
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
: TEST-AY-PERIODS ( -- )
 AY-POWER TONE-PERIODS @ 1 S" power: tone zero counts as one" CHECK
 NOISE-PERIOD @ 1 S" power: noise zero counts as one" CHECK
 ENV-PERIOD @ 1 S" power: envelope zero counts as one" CHECK
 $F2 5 0 AY-STORE 3 4 0 AY-STORE TONE-PERIODS 2 CELLS + @ $203 S" tone C masked pair" CHECK
 $E5 6 0 AY-STORE NOISE-PERIOD @ 5 S" noise mask" CHECK
 1 12 0 AY-STORE 3 11 0 AY-STORE ENV-PERIOD @ 259 S" envelope pair" CHECK
 8 13 0 AY-STORE 8320 AY-NOW ENV-STEP @ 30 S" envelope advanced" CHECK
 8 13 8320 AY-STORE ENV-STEP @ 31 S" same shape restarts envelope" CHECK
 ENV-COUNT @ 0 S" same shape clears counter" CHECK ;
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

\ ---- The tape, round trip: the firmware of the 464 saves a program; the edges it writes become a .cdt of pulse
\ blocks ($13), which the firmware loads and runs.
CREATE KEYS 128 CELLS ALLOT KEYS 128 CELLS ERASE \ row * 16 + bit, + 256 with shift
: KEY: ( row bit char -- ) >R SWAP 16 * + R> CELLS KEYS + ! ;
8 5 CHAR a KEY: 6 6 CHAR b KEY: 7 6 CHAR c KEY: 7 5 CHAR d KEY: 7 2 CHAR e KEY: 6 5 CHAR f KEY: 6 4 CHAR g KEY:
5 4 CHAR h KEY: 4 3 CHAR i KEY: 5 5 CHAR j KEY: 4 5 CHAR k KEY: 4 4 CHAR l KEY: 4 6 CHAR m KEY: 5 6 CHAR n KEY:
4 2 CHAR o KEY: 3 3 CHAR p KEY: 8 3 CHAR q KEY: 6 2 CHAR r KEY: 7 4 CHAR s KEY: 6 3 CHAR t KEY: 5 2 CHAR u KEY:
6 7 CHAR v KEY: 7 3 CHAR w KEY: 7 7 CHAR x KEY: 5 3 CHAR y KEY: 8 7 CHAR z KEY:
4 0 CHAR 0 KEY: 8 0 CHAR 1 KEY: 8 1 CHAR 2 KEY: 7 1 CHAR 3 KEY: 7 0 CHAR 4 KEY: 6 1 CHAR 5 KEY: 6 0 CHAR 6 KEY:
5 1 CHAR 7 KEY: 5 0 CHAR 8 KEY: 4 1 CHAR 9 KEY: 5 7 BL KEY: 3 1 CHAR - KEY: 2 2 13 KEY: 8 1 CHAR " KEY:
CHAR " CELLS KEYS + 256 SWAP +!
: TYPE-KEYS ( c-addr u -- ) \ each key down for 3 pictures, then up for 3
 0 ?DO DUP I + C@ CELLS KEYS + @ { k } k 256 AND IF KEY-ROWS 2 + DUP C@ 32 INVERT AND SWAP C! THEN
  k 4 RSHIFT 15 AND KEY-ROWS + DUP C@ 1 k 15 AND LSHIFT INVERT AND SWAP C! 3 PICTURES KEYS-UP 3 PICTURES LOOP DROP ;
: ENTER ( -- ) S\" \r" TYPE-KEYS ;
CREATE CDT 400000 ALLOT VARIABLE CDT#
: CDT, ( byte -- ) CDT CDT# @ + C! 1 CDT# +! ;
: CDT2, ( n -- ) DUP 255 AND CDT, 8 RSHIFT CDT, ;
: EDGE ( i -- t ) CELLS EDGES + @ ;
: PULSE-LENGTH ( i -- n ) \ from edge i to the next, in T-states of 3.5 MHz
 DUP 1+ EDGE# @ < IF DUP 1+ EDGE SWAP EDGE - 7 8 */ 65535 MIN ELSE DROP 3500 THEN ;
: EDGES>CDT ( -- )
 0 CDT# ! S\" ZXTape!\x1A\x01\x14" 0 ?DO DUP I + C@ CDT, LOOP DROP
 EDGE# @ 0 ?DO $13 CDT, EDGE# @ I - 255 MIN DUP CDT, 0 ?DO J I + PULSE-LENGTH CDT2, LOOP 255 +LOOP ;
VARIABLE SAVE-TIME
\ ---- The blocks of a .cdt, against lists of pulses worked out by hand (time * 4 + kind: 0 turn over, 1 low,
\ 2 high, 3 stop), and the time of a pulse on the CPC (8 T-states of 3.5 MHz make 7 of 4 MHz).
CREATE WANT 64 CELLS ALLOT VARIABLE WANT#
: WANT, ( time kind -- ) SWAP 4 * + WANT WANT# @ CELLS + ! 1 WANT# +! ;
: BYTES, ( b1 .. bn n -- ) 0 CDT# ! DUP 0 ?DO DUP I - PICK CDT, LOOP 0 ?DO DROP LOOP ;
VARIABLE MARK : [[ ( -- ) DEPTH MARK ! ; : ]]CDT ( b1 .. bn -- ) DEPTH MARK @ - BYTES, CDT CDT# @ TAPE-INSERT ;
: CDT-HEADER ( -- ) [CHAR] Z [CHAR] X [CHAR] T [CHAR] a [CHAR] p [CHAR] e [CHAR] ! $1A 1 20 ;
: SAME-PULSES ( c-addr u -- ) \ the list of the tape against WANT
 TAPE# @ WANT# @ = TAPE @ WANT# @ CELLS WANT OVER COMPARE 0= AND TRUE 2SWAP CHECK ;
: TEST-CDT ( -- )
 0 WANT# ! [[ CDT-HEADER $12 $E8 $03 3 0 $13 2 100 0 200 0 $14 $F4 1 $E8 3 4 2 0 1 0 0 $A0 ]]CDT
 1000 0 WANT, 1000 0 WANT, 1000 0 WANT, 100 0 WANT, 200 0 WANT, 1000 0 WANT, 1000 0 WANT, 500 0 WANT, 500 0 WANT, 1000 0 WANT, 1000 0 WANT,
 500 0 WANT, 500 0 WANT, 3500 0 WANT, 3500 1 WANT, S" tone, pulses, data of 4 bits, pause of 2 ms" SAME-PULSES
 0 WANT# ! [[ CDT-HEADER $21 2 [CHAR] a [CHAR] b $24 2 0 $12 50 0 1 0 $25 $30 1 [CHAR] c $2B 1 0 0 0 1 $20 0 0 $22 ]]CDT
 50 0 WANT, 50 0 WANT, 0 2 WANT, 0 3 WANT, S" group, loop of 2, text, level, stop" SAME-PULSES
 0 WANT# ! [[ CDT-HEADER $15 10 0 0 0 6 2 0 0 $F0 $C0 ]]CDT 40 2 WANT, 40 1 WANT, 20 2 WANT, 40 1 WANT, S" direct recording: runs of a level" SAME-PULSES
 [[ CDT-HEADER $10 0 0 1 0 $FF ]]CDT
 TAPE# @ 3223 2 + 16 + S" standard speed: 3223 pilot pulses after a flag of $FF" CHECK
 TAPE @ @ 2168 4 * S" pilot 2168" CHECK TAPE @ 3224 CELLS + @ 735 4 * S" second sync 735" CHECK
 TAPE @ 3225 CELLS + @ 1710 4 * S" a 1 bit is 1710" CHECK
 [[ CDT-HEADER $12 $58 $1B 2 0 ]]CDT \ two pulses of 7000: 8000 T-states each on the CPC
 1 MOTOR ! 0 TAPE-AT ! 1 TAPE-TO TAPE-LEVEL @ 1 S" the first pulse turns the level over at once" CHECK
 7999 TAPE-TO TAPE-LEVEL @ 1 S" and holds it for 8000 T-states" CHECK 8000 TAPE-TO TAPE-LEVEL @ 0 S" then the second" CHECK
 0 MOTOR ! 100000 TAPE-TO 1 MOTOR ! 107999 TAPE-TO TAPE-LEVEL @ 0 S" the tape stands while the motor is off" CHECK
 108000 TAPE-TO TAPE-PLAYING @ FALSE S" and stops at its end" CHECK 0 MOTOR ! ;

: TEST-TAPE ( -- )
 CPC-464 MACHINE-START 150 PICTURES S" 10 print 67-25" TYPE-KEYS ENTER S\" save\"t\"" TYPE-KEYS ENTER 10 PICTURES
 S" Press REC and PLAY then any key:" SCREEN-HAS? TRUE S" save asks for the tape" CHECK
 TAPE-RECORD S"  " TYPE-KEYS 0 BEGIN FRAME 1+ DUP 3000 = MOTOR @ 0= FRAMES @ 300 > AND OR UNTIL SAVE-TIME !
 FALSE TAPE-RECORDING ! MOTOR @ 0 S" the motor stops after the save" CHECK EDGE# @ 2000 > TRUE S" edges written" CHECK
 EDGES>CDT CPC-464 MACHINE-START CDT CDT# @ TAPE-INSERT 150 PICTURES S\" run\"" TYPE-KEYS ENTER 10 PICTURES
 S" Press PLAY then any key:" SCREEN-HAS? TRUE S" load asks for the tape" CHECK
 S"  " TYPE-KEYS SAVE-TIME @ 200 + PICTURES S" 42" SCREEN-HAS? TRUE S" the program came back and ran" CHECK ;

\ ---- Snapshots: one of version 1 built by hand, one of version 3 with a packed chunk, and a 6128 saved and loaded.
CREATE SNAP SNA-MOST 2* ALLOT
: SNAP! ( byte offset -- ) SNAP + C! ;
: SNAP-HEADER ( version -- )
 SNAP SNA-MOST ERASE S" MV - SNA" SNAP SWAP MOVE $10 SNAP! ;
: TEST-SNAPSHOT ( -- )
 CPC-464 MACHINE-START 1 SNAP-HEADER $12 $12 SNAP! $56 $13 SNAP! $34 $14 SNAP! $C0 $22 SNAP! $40 $24 SNAP! 1 $25 SNAP!
 $AB $27 SNAP! 1 $2E SNAP! 3 $30 SNAP! $8D $40 SNAP! 64 $6B SNAP!
 $78 $4100 SNAP! $32 $4101 SNAP! $00 $4102 SNAP! $80 $4103 SNAP! $76 $4104 SNAP! \ at $4000: LD A,B LD ($8000),A HALT
 SNAP 256 65536 + SNA-LOAD
 R.A @ $12 S" A" CHECK R.BC @ $3456 S" BC" CHECK R.SP @ $C000 S" SP" CHECK R.IM @ 1 S" IM" CHECK
 R.AF' @ $AB00 S" AF'" CHECK PALETTE 1 + C@ 3 S" colour of pen 1" CHECK SCREEN-MODE @ 1 S" mode 1" CHECK
 ROM-FLAGS @ 12 S" both ROMs off" CHECK MODEL @ 0 S" the machine chosen (464)" CHECK
 FRAME $8000 MEMORY + C@ $34 S" the program ran from PC $4000" CHECK
 3 SNAP-HEADER 2 $6D SNAP! S" MEM0" $100 SNAP + SWAP MOVE 9 $104 SNAP!
 $E5 $108 SNAP! 0 $109 SNAP! 7 $10A SNAP! $E5 $10B SNAP! 16 $10C SNAP! $AA $10D SNAP! 9 $10E SNAP! $77 $10F SNAP! $88 $110 SNAP!
 SNAP $111 SNA-LOAD MODEL @ 2 S" version 3: the 6128 of byte $6D" CHECK
 MEMORY C@ $E5 S" $E5 0 is one $E5" CHECK MEMORY 1+ C@ 7 S" a byte as it is" CHECK
 MEMORY 2 + C@ $AA S" $E5 16 $AA" CHECK MEMORY 17 + C@ $AA S" 16 of them" CHECK MEMORY 18 + C@ 9 S" then 9" CHECK
 MEMORY 20 + C@ $88 S" chunk to its end" CHECK MEMORY 21 + C@ 0 S" and no further" CHECK
 5 $104 SNAP! SNAP $10D ['] SNA-LOAD CATCH DUP IF NIP NIP THEN BAD-SNAPSHOT S" a chunk that ends in $E5 16" CHECK
 [[ CDT-HEADER $14 $F4 1 $E8 3 0 0 0 1 0 0 $80 ]]CDT TAPE# @ 16 S" 0 used bits count as 8" CHECK
 CPC-6128 MACHINE-START 200 PICTURES S" 10 print 67-25" TYPE-KEYS ENTER SNAP SNA-SAVE { n }
 n 256 131072 + S" a 6128 saves 128 KiB" CHECK
 CPC-464 MACHINE-START SNAP n SNA-LOAD MODEL @ 2 S" and loads as a 6128" CHECK
 SNAP n + SNA-SAVE n S" saved again" CHECK SNAP n SNAP n + n COMPARE 0 S" the same snapshot" CHECK
 S" run" TYPE-KEYS ENTER 20 PICTURES S" 42" SCREEN-HAS? TRUE S" the program came back and ran" CHECK ;

\ ---- Files: a .cdt, a .zip (stored, made here) with a snapshot, and the errors. The files are made in the current
\ directory and deleted.
CREATE ZIPPED 300000 ALLOT VARIABLE ZIPPED#
: Z, ( byte -- ) ZIPPED ZIPPED# @ + C! 1 ZIPPED# +! ;
: Z2, ( n -- ) DUP 255 AND Z, 8 RSHIFT 255 AND Z, ;
: Z4, ( n -- ) DUP Z2, 16 RSHIFT Z2, ;
: ZS, ( c-addr u -- ) 0 ?DO DUP I + C@ Z, LOOP DROP ;
: CRC32 ( c-addr u -- crc )
 $FFFFFFFF -ROT 0 ?DO DUP I + C@ ROT XOR 8 0 DO DUP 1 AND IF 1 RSHIFT $EDB88320 XOR ELSE 1 RSHIFT THEN LOOP SWAP LOOP
 DROP $FFFFFFFF XOR ;
CREATE ENTRIES 4 CELLS 4 * ALLOT VARIABLE ENTRY# \ name address, name length, crc, size, offset of each
: ENTRY ( i -- a ) 5 * CELLS ENTRIES + ;
: ZIP-START ( -- ) 0 ZIPPED# ! 0 ENTRY# ! ;
: ZIP-ADD ( data u name n -- )
 ENTRY# @ ENTRY { e } e 2! 2DUP CRC32 e 2 CELLS + ! DUP e 3 CELLS + ! ZIPPED# @ e 4 CELLS + ! 1 ENTRY# +!
 $04034B50 Z4, 20 Z2, 0 Z2, 0 Z2, 0 Z2, $21 Z2, e 2 CELLS + @ Z4, DUP Z4, DUP Z4, e 2@ NIP Z2, 0 Z2, e 2@ ZS, ZS, ;
: ZIP-END ( c-addr u -- ) \ writes the file
 ZIPPED# @ { cd } ENTRY# @ 0 ?DO I ENTRY { e }
  $02014B50 Z4, 20 Z2, 20 Z2, 0 Z2, 0 Z2, 0 Z2, $21 Z2, e 2 CELLS + @ Z4, e 3 CELLS + @ DUP Z4, Z4,
  e 2@ NIP Z2, 0 Z2, 0 Z2, 0 Z2, 0 Z2, 0 Z4, e 4 CELLS + @ Z4, e 2@ ZS, LOOP
 ZIPPED# @ cd - { size } $06054B50 Z4, 0 Z2, 0 Z2, ENTRY# @ Z2, ENTRY# @ Z2, size Z4, cd Z4, 0 Z2,
 W/O BIN CREATE-FILE THROW >R ZIPPED ZIPPED# @ R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
: WRITE-BYTES ( data u c-addr u -- ) W/O BIN CREATE-FILE THROW >R R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
: SMALL-SNAPSHOT ( -- ) 1 SNAP-HEADER $77 $12 SNAP! $34 $22 SNAP! $12 $21 SNAP! 64 $6B SNAP! ;
: TEST-MEDIA ( -- )
 CPC-464 MACHINE-START [[ CDT-HEADER $12 $58 $1B 2 0 ]]CDT 0 TAPE# !
 CDT CDT# @ S" cpc-test.cdt" WRITE-BYTES S" cpc-test.cdt" LOAD-MEDIA TAPE# @ 2 S" a .cdt into the tape" CHECK
 SMALL-SNAPSHOT ZIP-START SNAP 65792 S" game/TEST.SNA" ZIP-ADD S" readme.txt" S" notes.txt" ZIP-ADD S" cpc-test.zip" ZIP-END
 CPC-6128 S" cpc-test.zip" LOAD-MEDIA R.A @ $77 S" a .sna in a .zip" CHECK R.SP @ $3412 S" its SP" CHECK
 MODEL @ 2 S" on the machine chosen" CHECK
 ZIP-START CDT CDT# @ S" one.cdt" ZIP-ADD CDT CDT# @ S" two.CDT" ZIP-ADD S" cpc-test.zip" ZIP-END
 S" cpc-test.zip" ['] LOAD-MEDIA CATCH DUP IF NIP NIP THEN NOT-ONE-MEDIUM S" a .zip with two tapes" CHECK
 ZIP-START CDT CDT# @ S" __MACOSX/._one.cdt" ZIP-ADD CDT 9 S" one.cdt" ZIP-ADD S" cpc-test.zip" ZIP-END
 S" cpc-test.zip" ['] LOAD-MEDIA CATCH DUP IF NIP NIP THEN BAD-TAPE S" ._ files left out; a broken .cdt" CHECK
 TAPE# @ 2 S" and the tape before stays" CHECK
 S" text" S" cpc-test.txt" WRITE-BYTES
 S" cpc-test.txt" ['] LOAD-MEDIA CATCH DUP IF NIP NIP THEN NOT-MEDIA S" not a medium" CHECK
 S" cpc-test.cdt" DELETE-FILE THROW S" cpc-test.zip" DELETE-FILE THROW S" cpc-test.txt" DELETE-FILE THROW ;

\ ---- The disc: a .dsk of the DATA format made here (40 tracks, 9 sectors $C1-$C9 of 512 bytes, all $E5), the
\ commands of the controller through its ports, and AMSDOS on a 6128 saving, listing and loading a program.
CREATE DSK 200000 ALLOT VARIABLE DSK#
: D! ( byte offset -- ) DSK + C! ;
: D-TEXT ( c-addr u offset -- ) DSK + SWAP MOVE ;
: DATA-DISC ( -- ) \ standard .dsk
 DSK 200000 ERASE S\" MV - CPCEMU Disk-File\r\nDisk-Info\r\n" 0 D-TEXT 40 $30 D! 1 $31 D! 4864 256 /MOD $33 D! $32 D!
 40 0 DO 256 I 4864 * + { t } S\" Track-Info\r\n" t D-TEXT I t $10 + D! 2 t $14 + D! 9 t $15 + D! $4E t $16 + D! $E5 t $17 + D!
  9 0 DO J t $18 + I 8 * + D! $C1 I + t $1A + I 8 * + D! 2 t $1B + I 8 * + D! LOOP
  DSK t + 256 + 4608 $E5 FILL LOOP 256 40 4864 * + DSK# ! ;
: FDC! ( byte -- ) $FB7F OUT-NOW ;
: FDC@ ( -- byte ) $FB7F IN-NOW ;
: MSR ( -- byte ) $FB7E IN-NOW ;
: TEST-FDC ( -- )
 CPC-464 MACHINE-START MSR 255 S" the 464 has no controller" CHECK
 CPC-6128 MACHINE-START 0 DISC-EJECT 1 DISC-EJECT MSR $80 S" idle: ready for a command" CHECK
 8 FDC! MSR $D0 S" a sense interrupt with nothing to sense: a result" CHECK FDC@ $80 S" which is $80" CHECK
 MSR $80 S" then idle" CHECK
 $1F FDC! FDC@ $80 S" an invalid command" CHECK
 3 FDC! MSR $90 S" a command under way" CHECK $A1 FDC! 3 FDC! MSR $80 S" specify: no result" CHECK
 7 FDC! 0 FDC! 8 FDC! FDC@ $68 S" recalibrate without a disc: not ready" CHECK FDC@ 0 S" cylinder 0" CHECK
 4 FDC! 0 FDC! FDC@ $10 S" drive status: track 0, not ready" CHECK
 DATA-DISC DSK DSK# @ 0 DISC-INSERT 0 DISC? TRUE S" a disc in A" CHECK
 4 FDC! 0 FDC! FDC@ $30 S" ready now" CHECK
 $0F FDC! 0 FDC! 5 FDC! 8 FDC! FDC@ $20 S" seek: ended" CHECK FDC@ 5 S" at cylinder 5" CHECK
 $0A FDC! 0 FDC! MSR $D0 S" read ID: a result" CHECK FDC@ 0 S" ST0" CHECK FDC@ DROP FDC@ DROP FDC@ 5 S" C" CHECK
 FDC@ 0 S" H" CHECK FDC@ $C1 S" R: the first sector" CHECK FDC@ 2 S" N" CHECK
 $0A FDC! 0 FDC! 7 0 DO FDC@ LOOP DROP $C2 S" read ID again: the next" CHECK 2DROP 2DROP DROP
 $AB 256 5 4864 * + 256 + 512 + 7 + D! \ in the file: byte 7 of sector $C2, track 5; the copy in the drive is already made
 DSK DSK# @ 0 DISC-INSERT $46 FDC! 0 FDC! 5 FDC! 0 FDC! $C2 FDC! 2 FDC! $C2 FDC! $2A FDC! $FF FDC!
 MSR $F0 S" read data: bytes for the CPU" CHECK 0 512 0 DO FDC@ I 7 = IF $AB ELSE $E5 THEN = + LOOP -512 S" the sector" CHECK
 MSR $D0 S" then the result" CHECK FDC@ $40 S" ST0: ended without TC" CHECK FDC@ $80 S" ST1: end of cylinder" CHECK
 FDC@ 0 S" ST2" CHECK FDC@ 6 S" C + 1" CHECK FDC@ 0 S" H" CHECK FDC@ 1 S" R 1" CHECK FDC@ 2 S" N" CHECK
 $46 FDC! 0 FDC! 5 FDC! 0 FDC! $D1 FDC! 2 FDC! $D1 FDC! $2A FDC! $FF FDC!
 FDC@ $40 S" no such sector" CHECK FDC@ 4 S" ST1: no data" CHECK 5 0 DO FDC@ DROP LOOP
 $45 FDC! 0 FDC! 5 FDC! 0 FDC! $C8 FDC! 2 FDC! $C9 FDC! $2A FDC! $FF FDC! MSR $B0 S" write data: bytes from the CPU" CHECK
 1024 0 DO I 255 AND FDC! LOOP FDC@ $40 S" two sectors written" CHECK 6 0 DO FDC@ DROP LOOP
 $46 FDC! 0 FDC! 5 FDC! 0 FDC! $C9 FDC! 2 FDC! $C9 FDC! $2A FDC! $FF FDC! FDC@ 0 S" and read back" CHECK FDC@ 1 S" the second byte" CHECK
 510 0 DO FDC@ DROP LOOP 7 0 DO FDC@ DROP LOOP
 $0F FDC! 0 FDC! 6 FDC! 8 FDC! FDC@ DROP FDC@ DROP $4D FDC! 0 FDC! 7 FDC! 5 FDC! $52 FDC! 0 FDC!
 5 0 DO 6 FDC! 0 FDC! I 1+ FDC! 7 FDC! LOOP 7 0 DO FDC@ DROP LOOP \ cylinder 6: 5 sectors of 16 KiB
 $45 FDC! 0 FDC! 6 FDC! 0 FDC! 1 FDC! 7 FDC! 5 FDC! $2A FDC! $FF FDC! 65536 0 DO I 14 RSHIFT 1+ FDC! LOOP
 MSR $D0 S" a write of 80 KiB: 64 KiB taken" CHECK FDC@ $40 S" then it ends" CHECK FDC@ $10 S" as an overrun" CHECK
 5 0 DO FDC@ DROP LOOP 0 6 0 TRACK-CELL @ 3 SECTOR 7 CELLS + @ C@ 4 S" the fourth sector written" CHECK
 0 6 0 TRACK-CELL @ 4 SECTOR 7 CELLS + @ C@ 0 S" not the fifth" CHECK
 $0F FDC! 0 FDC! 5 FDC! 8 FDC! FDC@ DROP FDC@ DROP
 $4D FDC! 0 FDC! 1 FDC! 2 FDC! $52 FDC! $77 FDC! 5 FDC! 0 FDC! 1 FDC! 1 FDC! 5 FDC! 0 FDC! 2 FDC! 1 FDC!
 7 0 DO FDC@ DROP LOOP $46 FDC! 0 FDC! 5 FDC! 0 FDC! 2 FDC! 1 FDC! 2 FDC! $2A FDC! $FF FDC!
 FDC@ $77 S" format: two sectors of 256 filled" CHECK 255 0 DO FDC@ DROP LOOP 7 0 DO FDC@ DROP LOOP ;
: EXTENDED-DISC ( -- ) \ 2 tracks, 2 sides; side 1 not formatted; track 0: $41 (512 bytes) and $42 (N 1, 100 in the file)
 DSK 200000 ERASE S\" EXTENDED CPC DSK File\r\nDisk-Info\r\n" 0 D-TEXT 2 $30 D! 2 $31 D! 4 $34 D! 2 $36 D!
 S\" Track-Info\r\n" 256 D-TEXT 2 256 $15 + D! $41 256 $1A + D! 2 256 $1B + D! 512 256 $1E + 2DUP D! NIP 1+ 2 SWAP D!
 $42 256 $22 + D! 1 256 $23 + D! 100 256 $26 + D! DSK 512 + 512 $11 FILL DSK 1024 + 100 $22 FILL $33 1024 D!
 S\" Track-Info\r\n" 1280 D-TEXT 1 1280 $10 + D! 1 1280 $15 + D! 1 1280 $18 + D! $43 1280 $1A + D! 128 1280 $1E + D!
 1280 512 + DSK# ! ;
: TEST-DSK ( -- )
 CPC-6128 MACHINE-START EXTENDED-DISC DSK DSK# @ 1 DISC-INSERT
 1 CELLS DISC-SIDES + @ 2 S" extended: two sides" CHECK 1 0 0 TRACK-CELL @ @ 2 S" two sectors on track 0" CHECK
 1 0 1 TRACK-CELL @ 0 S" side 1 not formatted" CHECK 1 1 0 TRACK-CELL @ @ 1 S" one sector on track 1" CHECK
 1 0 0 TRACK-CELL @ 1 SECTOR 6 CELLS + @ 100 S" the length in the file" CHECK
 $46 FDC! 1 FDC! 0 FDC! 0 FDC! $42 FDC! 1 FDC! $42 FDC! $2A FDC! $FF FDC!
 FDC@ $33 S" a short sector" CHECK 99 0 DO FDC@ DROP LOOP FDC@ $33 S" is sent again from its start" CHECK
 155 0 DO FDC@ DROP LOOP FDC@ $41 S" ST0 of drive B" CHECK 6 0 DO FDC@ DROP LOOP
 $0A FDC! 5 FDC! FDC@ $45 S" read ID of side 1, not formatted" CHECK FDC@ 1 S" no address mark" CHECK 5 0 DO FDC@ DROP LOOP
 S" MV - CPX" 0 D-TEXT DSK DSK# @ 1 ['] DISC-INSERT CATCH DUP IF NIP NIP NIP THEN BAD-DISC S" not a .dsk" CHECK
 1 DISC? FALSE S" and the drive is empty" CHECK
 DATA-DISC DSK DSK# @ S" cpc-test.dsk" WRITE-BYTES 0 DISC-EJECT S" cpc-test.dsk" LOAD-MEDIA 0 DISC? TRUE S" a .dsk into A" CHECK
 S" cpc-test.dsk" DELETE-FILE THROW ;

: TEST-AMSDOS-DISC ( -- )
 CPC-6128 MACHINE-START 0 DISC-EJECT 200 PICTURES S" cat" TYPE-KEYS ENTER 150 PICTURES
 S" Drive A: disc missing" SCREEN-HAS? TRUE S" cat without a disc" CHECK
 DATA-DISC DSK DSK# @ 0 DISC-INSERT CPC-6128 MACHINE-START 200 PICTURES S" 10 print 67-25" TYPE-KEYS ENTER
 S\" save\"t\"" TYPE-KEYS ENTER 150 PICTURES S" cat" TYPE-KEYS ENTER 150 PICTURES
 S" T       .BAS" SCREEN-HAS? TRUE S" save and cat" CHECK S" 177K free" SCREEN-HAS? TRUE S" 177K free" CHECK
 0 0 0 TRACK-CELL @ 0 SECTOR 7 CELLS + @ \ the sector $C1 of the copy in the drive: the directory
 DUP C@ 0 S" user 0" CHECK 1+ 11 S" T       BAS" COMPARE 0 S" in the directory" CHECK
 CPC-6128 MACHINE-START 200 PICTURES S\" run\"t\"" TYPE-KEYS ENTER 150 PICTURES
 S" 42" SCREEN-HAS? TRUE S" loaded from the disc and run" CHECK ;

TEST-NOPS TEST-INTERRUPTS TEST-CRTC TEST-DISPLAY TEST-RASTER TEST-INK TEST-MODES TEST-AY-PERIODS TEST-SOUND TEST-MEMORY TEST-PPI TEST-TYPING TEST-CDT TEST-TAPE TEST-SNAPSHOT TEST-MEDIA TEST-FDC TEST-DSK TEST-AMSDOS-DISC TEST-AMSDOS DEPTH 0 S" data stack" CHECK
CHECKS @ . ." checks, " FAILURES @ . ." failures" CR
FAILURES @ [IF] -4599 THROW [THEN] BYE
