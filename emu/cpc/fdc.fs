\ The floppy disc controller of the 664 and the 6128 (µPD765A) with two drives, and .dsk files. Loaded by
\ emu/cpc/cpc.fs. From what is generally known of the µPD765A and of the .dsk formats (no document could be read).
\ - Ports (A10 and A7 0): A8 0 write: bit 0 the motors. A8 1: A0 0 read the main status, A0 1 the data.
\ - DISC-INSERT ( c-addr u drive -- ) reads a .dsk ("MV - CPC" standard or "EXTENDED" with its table of track
\   sizes) into tables of tracks and sectors (C H R N, ST1, ST2, the bytes). The bytes are a copy: writes change
\   the copy only. DISC-EJECT ( drive -- ). Drive 0 is A, 1 is B; drives 2 and 3 are 0 and 1 (US1 is not wired).
\ - A drive is ready when it holds a disc (the motor is not looked at). Seeks are at once; the head goes to
\   cylinder 0-84.
\ - Commands: read data ($06), read deleted ($0C), write data ($05), write deleted ($09), read track ($02), read ID
\   ($0A), format track ($0D), recalibrate ($07), seek ($0F), sense interrupt ($08), sense drive status ($04),
\   specify ($03). Others (the scans) are invalid: one result byte, $80.
\ - Read and write: the sector is found by C H R N on the cylinder under the head and the side of HD; then R goes
\   up to EOT (and on to side 1 with MT). The data of the execution phase are there at once (no overrun). TC is not
\   wired on the CPC, so a transfer that reaches EOT ends with ST0 $40, ST1 $80 (end of cylinder) and C+1, R 1.
\   A sector not found: ST0 $40, ST1 $04. A sector with a data error in the file (ST1 bit 5 or ST2 bit 5) is
\   sent and ends the command with its bits. A deleted sector (ST2 bit 6) where data were asked (or the other
\   way): skipped with SK, else sent and the command ends after it with ST2 bit 6.
\ - N 0: DTL bytes. The bytes of a sector shorter in the file than 128 << N are sent again from their start.
\ - At most 64 KiB go through the execution phase of one command (and at most 64 sectors are written): a read
\   stops sending there; a write takes the sectors that fit and ends with ST0 $40, ST1 $10 (overrun).
\ - Read ID gives the sectors of the track one after another.

-4650 CONSTANT BAD-DISC
85 CONSTANT CYLINDERS
\ ---- Drives and their discs: a table of tracks (cylinder, side) for each drive; a track: the count, then 8 cells a
\ sector: C H R N ST1 ST2 length address. All that a disc takes is in one chain of blocks, freed together.
CREATE DISC-CHAIN 2 CELLS ALLOT CREATE DISC-SIDES 2 CELLS ALLOT CREATE HEAD-AT 2 CELLS ALLOT CREATE NEXT-ID 2 CELLS ALLOT
CREATE TRACKS CYLINDERS 2 * 2 * CELLS ALLOT
: TRACK-CELL ( drive cylinder side -- a ) SWAP 2* + SWAP CYLINDERS 2* * + CELLS TRACKS + ;
: DISC-BLOCK ( size drive -- address ) \ a block in the chain of the drive
 CELLS DISC-CHAIN + >R CELL+ ALLOCATE THROW R@ @ OVER ! DUP R> ! CELL+ ;
: DISC-EJECT ( drive -- )
 DUP CELLS DISC-CHAIN + DUP @ BEGIN ?DUP WHILE DUP @ SWAP FREE DROP REPEAT 0 SWAP !
 DUP CELLS DISC-SIDES + 0 SWAP ! CYLINDERS 2* 0 DO DUP 0 0 TRACK-CELL I CELLS + 0 SWAP ! LOOP DROP ;
: DISC? ( drive -- flag ) CELLS DISC-SIDES + @ 0<> ;
: SECTOR ( track i -- a ) 8 * 1+ CELLS + ;

\ ---- Reading a .dsk
VARIABLE IMAGE VARIABLE IMAGE# VARIABLE EXTENDED
: I@ ( offset -- byte ) DUP IMAGE# @ < 0= IF BAD-DISC THROW THEN IMAGE @ + C@ ;
: I2@ ( offset -- n ) DUP I@ SWAP 1+ I@ 8 LSHIFT OR ;
: TRACK-READ { at size drive cyl side | count track data -- } \ the track block at the offset at
 at size + IMAGE# @ > IF BAD-DISC THROW THEN IMAGE @ at + 10 S" Track-Info" COMPARE IF BAD-DISC THROW THEN
 at $15 + I@ TO count count 29 > IF BAD-DISC THROW THEN
 count 8 * 1+ CELLS drive DISC-BLOCK TO track count track ! at $100 + TO data
 count 0 ?DO track I SECTOR at $18 + I 8 * + { s info }
  6 0 DO info I + I@ s I CELLS + ! LOOP
  EXTENDED @ IF info 6 + I2@ ELSE 128 at $14 + I@ 7 AND LSHIFT THEN DUP s 6 CELLS + !
  data OVER + at size + > IF BAD-DISC THROW THEN IMAGE @ data + s 7 CELLS + ! data + TO data
 LOOP track drive cyl side TRACK-CELL ! ;
: DSK-READ { drive | tracks sides at size -- }
 IMAGE @ 8 S" MV - CPC" COMPARE 0= IF FALSE ELSE IMAGE @ 8 S" EXTENDED" COMPARE IF BAD-DISC THROW THEN TRUE THEN
 EXTENDED ! $30 I@ TO tracks $31 I@ TO sides
 tracks CYLINDERS > sides 1 2 1+ WITHIN 0= OR IF BAD-DISC THROW THEN
 $100 TO at tracks 0 ?DO sides 0 ?DO
   EXTENDED @ IF $34 J sides * + I + I@ 256 * ELSE $32 I2@ THEN TO size
   size IF at size drive J I TRACK-READ at size + TO at THEN LOOP LOOP
 sides drive CELLS DISC-SIDES + ! ;
: DISC-INSERT ( c-addr u drive -- ) \ after an error the drive is empty
 >R DUP 256 < IF BAD-DISC THROW THEN R@ DISC-EJECT
 DUP R@ DISC-BLOCK DUP IMAGE ! SWAP DUP IMAGE# ! MOVE
 R@ ['] DSK-READ CATCH ?DUP IF R@ DISC-EJECT R> DROP THROW THEN 0 R@ CELLS NEXT-ID + ! R> DROP ;

\ ---- The controller
VARIABLE PHASE \ 0 command, 1 execution, 2 result
CREATE COMMAND 9 ALLOT VARIABLE COMMAND# VARIABLE COMMAND-LENGTH
CREATE RESULT 7 ALLOT VARIABLE RESULT# VARIABLE RESULT-LENGTH
65536 CONSTANT MOST-DATA
CREATE DATA MOST-DATA ALLOT VARIABLE DATA# VARIABLE DATA-LENGTH VARIABLE WRITING
CREATE PENDING 2 CELLS ALLOT \ ST0 of a seek or recalibrate not yet sensed, or -1
VARIABLE FDC-MOTOR
CREATE LENGTHS 0 C, 0 C, 9 C, 3 C, 2 C, 9 C, 9 C, 2 C, 1 C, 9 C, 2 C, 0 C, 9 C, 6 C, 0 C, 3 C,
 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C, 0 C,
: C# ( i -- byte ) COMMAND + C@ ;
: FDC-CODE ( -- n ) 0 C# 31 AND ;
: UNIT ( -- drive ) 1 C# 1 AND ;
: HD ( -- side ) 1 C# 2 RSHIFT 1 AND ;
: ST0-BASE ( -- byte ) 1 C# 7 AND ;
: RESULTS ( b1 .. bn n -- ) DUP RESULT-LENGTH ! 0 RESULT# ! 2 PHASE !
 DUP 0 ?DO DUP I - PICK RESULT I + C! LOOP 0 ?DO DROP LOOP ;
: TRACK-NOW ( side -- track | 0 ) UNIT SWAP >R DUP CELLS HEAD-AT + @ R> TRACK-CELL @ ;
: SIDE-OK? ( side -- flag ) UNIT CELLS DISC-SIDES + @ < ;
: FIND-SECTOR ( c h r n side -- sector | 0 ) \ on the cylinder under the head
 DUP SIDE-OK? 0= IF DROP 2DROP 2DROP 0 EXIT THEN TRACK-NOW ?DUP 0= IF 2DROP 2DROP 0 EXIT THEN { c h r n track }
 track @ 0 ?DO track I SECTOR DUP @ c = OVER CELL+ @ h = AND OVER 2 CELLS + @ r = AND OVER 3 CELLS + @ n = AND
  IF UNLOOP EXIT THEN DROP LOOP 0 ;
: SECTOR-BYTES ( -- n ) 5 C# ?DUP IF 128 SWAP 7 MIN LSHIFT ELSE 8 C# THEN ;

\ Read and write: the sectors from R to EOT, gathered (read) or to be written (write) in DATA.
VARIABLE ST0 VARIABLE ST1 VARIABLE ST2 VARIABLE RC VARIABLE RH VARIABLE RR VARIABLE RN VARIABLE SIDE-NOW
CREATE TARGETS 64 CELLS ALLOT VARIABLE TARGET# \ the sectors of a write, in order
: ROOM? ( -- flag ) TARGET# @ 64 < TARGET# @ 1+ SECTOR-BYTES * MOST-DATA > 0= AND ; \ for one more sector to write
: TARGET ( sector -- ) TARGETS TARGET# @ CELLS + ! 1 TARGET# +! ;
: DELETED? ( -- flag ) FDC-CODE DUP $0C = SWAP $09 = OR ;
: SEND ( sector -- ) \ its bytes into DATA
 SECTOR-BYTES { s n } s 6 CELLS + @ { have } n 0 ?DO
  DATA# @ MOST-DATA < IF have IF s 7 CELLS + @ I have MOD + C@ ELSE 0 THEN DATA DATA# @ + C! 1 DATA# +! THEN LOOP ;
: GO-ON ( -- more? ) \ the next sector: R up to EOT, then side 1 with MT
 RR @ 6 C# < IF 1 RR +! TRUE EXIT THEN
 0 C# 128 AND SIDE-NOW @ 0= AND IF 1 SIDE-NOW ! 1 RH ! 1 RR ! TRUE EXIT THEN
 $40 ST0 +! $80 ST1 ! 1 RC +! 1 RR ! 0 C# 128 AND IF RH @ 1 XOR RH ! THEN FALSE ;
: TRANSFER ( -- ) \ read data, read deleted, write data, write deleted
 2 C# RC ! 3 C# RH ! 4 C# RR ! 5 C# RN ! HD SIDE-NOW ! 0 ST1 ! 0 ST2 ! 0 DATA# ! 0 TARGET# !
 ST0-BASE ST0 ! UNIT DISC? 0= IF $48 ST0 +! ELSE
 BEGIN RC @ RH @ RR @ RN @ SIDE-NOW @ FIND-SECTOR ?DUP 0= IF $40 ST0 +! 4 ST1 ! FALSE ELSE { s }
   s 5 CELLS + @ $40 AND 0<> DELETED? <> IF \ not the kind asked for
    0 C# 32 AND IF GO-ON ELSE $40 ST2 ! WRITING @ IF ROOM? IF s TARGET THEN ELSE s SEND THEN
     $40 ST0 +! FALSE THEN
   ELSE
    WRITING @ IF ROOM? IF s TARGET GO-ON ELSE $40 ST0 +! $10 ST1 ! FALSE THEN
    ELSE s SEND s 4 CELLS + @ $20 AND s 5 CELLS + @ $20 AND OR IF
      s 4 CELLS + @ $20 AND ST1 ! s 5 CELLS + @ $20 AND ST2 ! $40 ST0 +! FALSE ELSE GO-ON THEN THEN
   THEN THEN
 0= UNTIL THEN ;
: TRANSFER-RESULT ( -- ) ST0 @ ST1 @ ST2 @ RC @ RH @ RR @ RN @ 7 RESULTS ;
: COMMIT ( -- ) \ the bytes of a write into its sectors
 SECTOR-BYTES { n } TARGET# @ 0 ?DO TARGETS I CELLS + @ DATA I n * + { s from }
  s 6 CELLS + @ n MIN 0 ?DO from I + C@ s 7 CELLS + @ I + C! LOOP LOOP ;
: EXECUTE-PHASE ( length -- ) DUP DATA-LENGTH ! 0 DATA# ! IF 1 PHASE ! ELSE TRANSFER-RESULT THEN ;
: READ-TRACK ( -- ) \ the sectors of the track in their order, EOT of them
 ST0-BASE ST0 ! 0 ST1 ! 0 ST2 ! 0 DATA# ! 2 C# RC ! 3 C# RH ! 4 C# RR ! 5 C# RN !
 UNIT DISC? 0= HD SIDE-OK? 0= OR IF $48 ST0 +! 0 EXECUTE-PHASE EXIT THEN
 HD TRACK-NOW ?DUP 0= IF $40 ST0 +! 1 ST1 ! 0 EXECUTE-PHASE EXIT THEN
 { track } track @ 6 C# MIN 0 ?DO track I SECTOR SEND LOOP $40 ST0 +! $80 ST1 ! DATA# @ EXECUTE-PHASE ;
: READ-ID ( -- )
 ST0-BASE UNIT DISC? HD SIDE-OK? AND 0= IF $48 + 0 0 0 0 0 0 7 RESULTS EXIT THEN
 HD TRACK-NOW DUP IF DUP @ 0= IF DROP 0 THEN THEN ?DUP 0= IF $40 + 1 0 0 0 0 0 7 RESULTS EXIT THEN
 { track } UNIT CELLS NEXT-ID + DUP @ track @ MOD DUP 1+ ROT ! track SWAP SECTOR { s }
 0 0 s @ s CELL+ @ s 2 CELLS + @ s 3 CELLS + @ 7 RESULTS ;
: FORMAT ( -- ) \ the execution phase takes C H R N of each sector
 ST0-BASE ST0 ! 0 ST1 ! 0 ST2 ! 0 0 0 0 RC ! RH ! RR ! RN !
 UNIT DISC? HD SIDE-OK? AND 0= IF $48 ST0 +! 0 EXECUTE-PHASE EXIT THEN 3 C# 4 * EXECUTE-PHASE ;
: FORMATTED ( -- ) \ the new track
 3 C# { count } 128 2 C# 7 MIN LSHIFT { size } count 8 * 1+ CELLS size count * + UNIT DISC-BLOCK { track }
 count track ! track count SECTOR { bytes } bytes size count * 5 C# FILL
 count 0 ?DO track I SECTOR DATA I 4 * + bytes I size * + { s id at }
  4 0 DO id I + C@ s I CELLS + ! LOOP 0 s 4 CELLS + ! 0 s 5 CELLS + ! size s 6 CELLS + ! at s 7 CELLS + ! LOOP
 track UNIT DUP CELLS HEAD-AT + @ HD TRACK-CELL ! 0 UNIT CELLS NEXT-ID + ! ;
: SEEK-END ( cylinder -- ) \ seek and recalibrate
 0 MAX CYLINDERS 1- MIN UNIT CELLS HEAD-AT + ! ST0-BASE $20 OR UNIT DISC? 0= IF $48 OR THEN
 UNIT CELLS PENDING + ! 0 PHASE ! ;
: SENSE-INTERRUPT ( -- )
 2 0 DO PENDING I CELLS + @ DUP 0< 0= IF -1 PENDING I CELLS + ! HEAD-AT I CELLS + @ 2 RESULTS UNLOOP EXIT THEN DROP LOOP
 $80 1 RESULTS ;
: DRIVE-STATUS ( -- st3 )
 ST0-BASE UNIT DISC? IF $20 OR THEN UNIT CELLS HEAD-AT + @ 0= IF $10 OR THEN UNIT CELLS DISC-SIDES + @ 2 = IF 8 OR THEN ;
: DO-COMMAND ( -- ) \ all its bytes are in
 FDC-CODE CASE
  $06 OF FALSE WRITING ! TRANSFER DATA# @ EXECUTE-PHASE ENDOF
  $0C OF FALSE WRITING ! TRANSFER DATA# @ EXECUTE-PHASE ENDOF
  $05 OF TRUE WRITING ! TRANSFER TARGET# @ SECTOR-BYTES * EXECUTE-PHASE ENDOF
  $09 OF TRUE WRITING ! TRANSFER TARGET# @ SECTOR-BYTES * EXECUTE-PHASE ENDOF
  $02 OF FALSE WRITING ! READ-TRACK ENDOF
  $0A OF READ-ID ENDOF
  $0D OF TRUE WRITING ! FORMAT ENDOF
  $07 OF 0 SEEK-END ENDOF
  $0F OF 2 C# SEEK-END ENDOF
  $08 OF SENSE-INTERRUPT ENDOF
  $04 OF DRIVE-STATUS 1 RESULTS ENDOF
  $03 OF 0 PHASE ! ENDOF
 ENDCASE ;
: EXECUTION-DONE ( -- )
 WRITING @ IF FDC-CODE $0D = IF FORMATTED ELSE COMMIT THEN THEN TRANSFER-RESULT ;
: FDC-STATUS ( -- byte )
 PHASE @ CASE 0 OF COMMAND# @ IF $90 ELSE $80 THEN ENDOF 1 OF WRITING @ IF $B0 ELSE $F0 THEN ENDOF 2 OF $D0 ENDOF ENDCASE ;
: FDC-READ ( -- byte )
 PHASE @ 1 = WRITING @ 0= AND IF DATA DATA# @ + C@ 1 DATA# +! DATA# @ DATA-LENGTH @ = IF EXECUTION-DONE THEN EXIT THEN
 PHASE @ 2 = IF RESULT RESULT# @ + C@ 1 RESULT# +! RESULT# @ RESULT-LENGTH @ = IF 0 PHASE ! THEN EXIT THEN 255 ;
: FDC-WRITE ( byte -- )
 PHASE @ 1 = WRITING @ AND IF DATA DATA# @ + C! 1 DATA# +! DATA# @ DATA-LENGTH @ = IF EXECUTION-DONE THEN EXIT THEN
 PHASE @ IF DROP EXIT THEN
 COMMAND COMMAND# @ + C! 1 COMMAND# +! COMMAND# @ 1 = IF
  FDC-CODE LENGTHS + C@ ?DUP 0= IF 0 COMMAND# ! $80 1 RESULTS EXIT THEN COMMAND-LENGTH ! THEN
 COMMAND# @ COMMAND-LENGTH @ = IF 0 COMMAND# ! DO-COMMAND THEN ;
: FDC-POWER ( -- )
 0 PHASE ! 0 COMMAND# ! 0 FDC-MOTOR ! -1 PENDING ! -1 PENDING CELL+ ! HEAD-AT 2 CELLS ERASE ;
