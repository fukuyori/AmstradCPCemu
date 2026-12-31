\ Snapshots: .sna files (versions 1 to 3). Loaded by emu/cpc/cpc.fs.
\ - SNA-LOAD ( c-addr u -- ) powers on the machine the snapshot names (version 2 and later: byte $6D, 0 464,
\   1 664, 2 6128; else a 6128 when it holds 128 KiB, else the machine chosen) and puts back its state.
\ - SNA-SAVE ( c-addr -- u ) writes a snapshot of version 2 (256 bytes and the RAM: 64 KiB, 128 KiB on the
\   6128) to c-addr: at most SNA-MOST bytes.
\ The header (256 bytes, little-endian): "MV - SNA" at 0; the version at $10; F A C B E D L H R I IFF1 IFF2 at
\ $11-$1C; IX IY SP PC at $1D-$24; the interrupt mode at $25; AF' BC' DE' HL' at $26-$2D (F' first); the Gate
\ Array: the pen at $2E, the colours of the 16 pens and the border at $2F-$3F (hardware colours), the mode and the
\ ROM bits at $40 (as written to the Gate Array), the RAM banking at $41; the CRTC: the register chosen at $42,
\ R0-R17 at $43-$54; the upper ROM at $55; the 8255: ports A, B, C and the control word at $56-$59; the AY: the
\ register chosen at $5A, R0-R15 at $5B-$6A; the size of the RAM in the file in KiB at $6B-$6C.
\ Version 3: when $6B-$6C is 0 the RAM is in chunks after the header: a name of 4 letters, a size of 4 bytes, the
\ bytes. MEM0 (the first 64 KiB) and MEM1 (the second) are read: 65536 bytes as they are, or fewer, packed: $E5 n
\ b is n bytes b, $E5 0 is one $E5. Other chunks are passed over.
\ Not in the file, and so started again: the counters of the CRTC (at the start of a picture), the interrupt
\ counter of the Gate Array (0, no interrupt waiting), the steps of the AY (its envelope starts again), the tape.

-4630 CONSTANT BAD-SNAPSHOT
256 131072 + CONSTANT SNA-MOST
VARIABLE SNA
: S@ ( offset -- byte ) SNA @ + C@ ;
: S2@ ( offset -- n ) DUP S@ SWAP 1+ S@ 8 LSHIFT OR ;
: S4@ ( offset -- n ) DUP S2@ SWAP 2 + S2@ 16 LSHIFT OR ;
VARIABLE FROM VARIABLE STOP VARIABLE TO-AT VARIABLE END-AT
: PACKED ( -- count byte length ) \ the next run of a packed chunk, and the bytes it takes
 FROM @ C@ $E5 = IF FROM @ 1+ C@ ?DUP IF FROM @ 2 + C@ 3 ELSE 1 $E5 2 THEN ELSE 1 FROM @ C@ 1 THEN ;
: CUT? ( -- flag ) \ a run of $E5 that the end of the chunk cuts
 FROM @ C@ $E5 <> IF FALSE EXIT THEN FROM @ 1+ STOP @ < 0= IF TRUE EXIT THEN
 FROM @ 1+ C@ 0<> FROM @ 2 + STOP @ < 0= AND ;
: UNPACK ( from n to -- ) \ a chunk of version 3 into 64 KiB at to
 OVER 65536 = IF NIP 65536 MOVE EXIT THEN
 DUP TO-AT ! 65536 + END-AT ! OVER + STOP ! FROM !
 BEGIN FROM @ STOP @ < WHILE
  CUT? IF BAD-SNAPSHOT THROW THEN
  PACKED FROM +! TO-AT @ 2 PICK + END-AT @ > IF BAD-SNAPSHOT THROW THEN TO-AT @ -ROT SWAP DUP TO-AT +! SWAP FILL REPEAT ;
VARIABLE AT VARIABLE CHUNK
: CHUNKS ( at n -- ) \ of version 3, from at
 SWAP AT ! BEGIN AT @ 8 + OVER > 0= WHILE
  AT @ 4 + S4@ CHUNK ! AT @ 8 + CHUNK @ + OVER > IF BAD-SNAPSHOT THROW THEN
  AT @ S4@ DUP $304D454D = IF SNA @ AT @ + 8 + CHUNK @ MEMORY UNPACK THEN \ "MEM0"
  $314D454D = MODEL @ 2 = AND IF SNA @ AT @ + 8 + CHUNK @ MEMORY 65536 + UNPACK THEN
  AT @ 8 + CHUNK @ + AT ! REPEAT DROP ;
: SNA-MACHINE ( -- ) \ the machine of the snapshot
 $10 S@ 2 < 0= IF $6D S@ DUP 3 < IF KIND ! ELSE DROP THEN THEN
 $10 S@ 2 < $6B S2@ 128 = AND IF CPC-6128 THEN ;
: SNA-CPU ( -- )
 $12 S@ R.A ! $11 S@ R.F ! $13 S2@ R.BC ! $15 S2@ R.DE ! $17 S2@ R.HL ! $19 S@ R-REG! $1A S@ R.I !
 $1B S@ 1 AND IFF1 ! $1C S@ 1 AND IFF2 ! $1D S2@ R.IX ! $1F S2@ R.IY ! $21 S2@ R.SP ! $23 S2@ R.PC !
 $25 S@ 3 AND R.IM ! $27 S@ 8 LSHIFT $26 S@ OR R.AF' ! $28 S2@ R.BC' ! $2A S2@ R.DE' ! $2C S2@ R.HL' ! 0 HALTED ! ;
: SNA-DEVICES ( -- )
 17 0 DO I GA-WRITE $2F I + S@ 31 AND $40 OR GA-WRITE LOOP $2E S@ 31 AND GA-WRITE
 $40 S@ 15 AND $80 OR GA-WRITE NEXT-MODE @ SCREEN-MODE ! COLOURS-CHANGED $41 S@ 7 AND $C0 OR GA-WRITE
 16 0 DO I CRTC-SELECT $43 I + S@ CRTC-WRITE LOOP $53 S@ CRTC-REGS 16 + C! $54 S@ CRTC-REGS 17 + C! $42 S@ CRTC-SELECT
 $55 S@ UPPER-ROM ! MAP-ROMS
 $59 S@ PPI-MODE ! $56 S@ PORT-A ! $57 S@ PORT-B ! $58 S@ PORT-C ! PORT-C @ TAPE-PORT
 16 0 DO $5B I + S@ I AY-MASKS + C@ AND AY-REGS I + C! LOOP $5A S@ 15 AND AY-CHOSEN ! AY-PERIODS! ENV-START ;
: SNA-LOAD ( c-addr u -- )
 SWAP SNA ! { n } n 256 < IF BAD-SNAPSHOT THROW THEN SNA @ 8 S" MV - SNA" COMPARE IF BAD-SNAPSHOT THROW THEN
 SNA-MACHINE MACHINE-START $6B S2@ 1024 * { size }
 size IF size 65536 = size 131072 = OR 0= size 256 + n > OR IF BAD-SNAPSHOT THROW THEN
  SNA @ 256 + MEMORY size MOVE
 ELSE $10 S@ 3 < IF BAD-SNAPSHOT THROW THEN THEN
 $10 S@ 3 < 0= IF 256 size + n CHUNKS THEN
 SNA-CPU SNA-DEVICES ;

: S! ( byte offset -- ) SNA @ + C! ;
: S2! ( n offset -- ) 2DUP S! SWAP 8 RSHIFT SWAP 1+ S! ;
: SNA-SAVE ( c-addr -- u )
 SNA ! SNA @ 256 ERASE S" MV - SNA" SNA @ SWAP MOVE 2 $10 S!
 R.F @ $11 S! R.A @ $12 S! R.BC @ $13 S2! R.DE @ $15 S2! R.HL @ $17 S2! R-REG $19 S! R.I @ $1A S!
 IFF1 @ 1 AND $1B S! IFF2 @ 1 AND $1C S! R.IX @ $1D S2! R.IY @ $1F S2! R.SP @ $21 S2! R.PC @ $23 S2!
 R.IM @ $25 S! R.AF' @ 255 AND $26 S! R.AF' @ 8 RSHIFT $27 S! R.BC' @ $28 S2! R.DE' @ $2A S2! R.HL' @ $2C S2!
 PEN @ $2E S! 17 0 DO PALETTE I + C@ $2F I + S! LOOP NEXT-MODE @ ROM-FLAGS @ OR $80 OR $40 S! RAM-CONFIG @ $C0 OR $41 S!
 CRTC-SELECTED @ $42 S! 18 0 DO CRTC-REGS I + C@ $43 I + S! LOOP UPPER-ROM @ $55 S!
 PORT-A @ $56 S! PORT-B @ $57 S! PORT-C @ $58 S! PPI-MODE @ $59 S!
 AY-CHOSEN @ $5A S! 16 0 DO AY-REGS I + C@ $5B I + S! LOOP
 MODEL @ 2 = IF 128 ELSE 64 THEN DUP $6B S2! MODEL @ $6D S!
 1024 * { size } MEMORY SNA @ 256 + size MOVE 256 size + ;
