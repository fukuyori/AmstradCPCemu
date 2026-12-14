\ The tape of the CPC: .cdt files (the blocks of TZX) as pulses on bit 7 of port B of the 8255, played while the
\ motor (port C bit 4) runs; and a recorder of what the CPU writes (port C bit 5). Loaded by emu/cpc/cpc.fs.
\ - TAPE-INSERT ( c-addr u -- ) reads the bytes of a .cdt into a list of pulses, rewinds and presses PLAY. The
\   times of a .cdt are T-states of 3.5 MHz (the ZX Spectrum's); here 8 of them make 7 of the CPC's 4 MHz.
\ - Each pulse turns the level over and holds it for its time. Blocks: $10 standard speed (pilot 2168 x 8063
\   pulses before a flag byte below 128, else x 3223; syncs 667 and 735; bits 855 and 1710), $11 turbo, $12 pure
\   tone, $13 pulse sequence, $14 pure data (a bit is two pulses of its length, the highest bit of a byte first,
\   the last byte of a block only its used bits, 0 counting as 8), $15 direct recording (the level of each sample), $20 pause (0:
\   the tape stops; PLAY again goes on), $24/$25 loops, $2B the level; text and information blocks ($21 $22 $30
\   $31 $32 $33 $35 $5A) are passed over, and so are $23 $26 $27 $28 $2A $18 $19 (jumps, calls, CSW and
\   generalized data are not done). Any other block ends the tape there.
\ - A pause after a block (or block $20) of n ms: the level turns over and holds 1 ms, then is low for the rest.
\ - The level starts low. At the end of the list the tape stops.
\ - The recorder (TAPE-RECORD) keeps the T-state of each change of port C bit 5 while the motor runs.

-4620 CONSTANT BAD-TAPE
VARIABLE TAPE VARIABLE TAPE# VARIABLE TAPE-ROOM \ the list: cells of time * 4 + kind (0 turn over, 1 low, 2 high, 3 stop)
VARIABLE TAPE-ENTRY \ the next entry
VARIABLE TAPE-LEFT  \ of the entry now: units, 7 a T-state of the CPC, 8 a T-state of the tape
VARIABLE TAPE-LEVEL VARIABLE TAPE-AT VARIABLE TAPE-PLAYING VARIABLE MOTOR VARIABLE TAPE-OUT

: TAPE-EMPTY ( -- ) TAPE @ ?DUP IF FREE DROP THEN 0 TAPE ! 0 TAPE# ! 0 TAPE-ROOM ! ;
: PULSE, ( time kind -- )
 TAPE# @ TAPE-ROOM @ = IF TAPE-ROOM @ 2* 65536 MAX DUP TAPE-ROOM !
  TAPE @ ?DUP IF SWAP CELLS RESIZE ELSE CELLS ALLOCATE THEN THROW TAPE ! THEN
 SWAP 2 LSHIFT OR TAPE @ TAPE# @ CELLS + ! 1 TAPE# +! ;
: PULSES, ( time n -- ) 0 ?DO DUP 0 PULSE, LOOP DROP ;
: PAUSE, ( ms -- ) ?DUP IF 3500 0 PULSE, 1- 3500 * 1 PULSE, THEN ;

\ ---- Reading a .cdt
VARIABLE CDT-A VARIABLE CDT-N VARIABLE CDT-P VARIABLE LOOP-AT VARIABLE LOOP-COUNT
: GET1 ( -- byte ) CDT-P @ CDT-N @ < 0= IF BAD-TAPE THROW THEN CDT-A @ CDT-P @ + C@ 1 CDT-P +! ;
: GET2 ( -- n ) GET1 GET1 8 LSHIFT OR ;
: GET3 ( -- n ) GET2 GET1 16 LSHIFT OR ;
: GET4 ( -- n ) GET2 GET2 16 LSHIFT OR ;
: CDT-SKIP ( n -- ) CDT-P +! CDT-P @ CDT-N @ > IF BAD-TAPE THROW THEN ;
: DATA, { zero one used length -- } \ the bytes from CDT-P; 0 used bits count as 8
 used 0= IF 8 TO used THEN length 0 ?DO GET1 I length 1- = IF used ELSE 8 THEN 0 ?DO DUP 128 AND IF one ELSE zero THEN 2 PULSES, 2* LOOP DROP LOOP ;
: STANDARD ( -- )
 GET2 GET2 { pause length } CDT-P @ CDT-N @ < IF CDT-A @ CDT-P @ + C@ ELSE 0 THEN 128 < IF 8063 ELSE 3223 THEN
 2168 SWAP PULSES, 667 0 PULSE, 735 0 PULSE, 855 1710 8 length DATA, pause PAUSE, ;
: TURBO ( -- )
 GET2 GET2 GET2 GET2 GET2 GET2 GET1 GET2 GET3 { pilot s1 s2 zero one count used pause length }
 pilot count PULSES, s1 0 PULSE, s2 0 PULSE, zero one used length DATA, pause PAUSE, ;
: PURE-DATA ( -- ) GET2 GET2 GET1 GET2 GET3 { zero one used pause length } zero one used length DATA, pause PAUSE, ;
: DIRECT ( -- ) \ runs of one level as one entry
 GET2 GET2 GET1 GET3 { each pause used length } 0 -1 { run level } used 0= IF 8 TO used THEN
 length 0 ?DO GET1 I length 1- = IF used ELSE 8 THEN 0 ?DO
   DUP 7 RSHIFT 1 AND DUP level <> IF level 0< 0= IF run each * level 1+ PULSE, THEN TO level 0 TO run ELSE DROP THEN
   run 1+ TO run 2* LOOP DROP LOOP
 level 0< 0= IF run each * level 1+ PULSE, THEN pause PAUSE, ;
: BLOCK, ( id -- )
 CASE
  $10 OF STANDARD ENDOF $11 OF TURBO ENDOF $14 OF PURE-DATA ENDOF $15 OF DIRECT ENDOF
  $12 OF GET2 GET2 PULSES, ENDOF
  $13 OF GET1 0 ?DO GET2 0 PULSE, LOOP ENDOF
  $20 OF GET2 ?DUP IF PAUSE, ELSE 0 3 PULSE, THEN ENDOF
  $24 OF GET2 LOOP-COUNT ! CDT-P @ LOOP-AT ! ENDOF
  $25 OF LOOP-COUNT @ 1 > IF -1 LOOP-COUNT +! LOOP-AT @ CDT-P ! THEN ENDOF
  $2B OF GET4 DROP GET1 IF 0 2 ELSE 0 1 THEN PULSE, ENDOF
  $21 OF GET1 CDT-SKIP ENDOF $22 OF ENDOF $23 OF 2 CDT-SKIP ENDOF $26 OF GET2 2* CDT-SKIP ENDOF $27 OF ENDOF
  $28 OF GET2 CDT-SKIP ENDOF $2A OF GET4 CDT-SKIP ENDOF $30 OF GET1 CDT-SKIP ENDOF $31 OF 1 CDT-SKIP GET1 CDT-SKIP ENDOF
  $32 OF GET2 CDT-SKIP ENDOF $33 OF GET1 3 * CDT-SKIP ENDOF $35 OF 16 CDT-SKIP GET4 CDT-SKIP ENDOF $5A OF 9 CDT-SKIP ENDOF
  $18 OF GET4 CDT-SKIP ENDOF $19 OF GET4 CDT-SKIP ENDOF
  CDT-N @ CDT-P ! \ not known: the tape ends here
 ENDCASE ;
: TAPE-REWIND ( -- ) 0 TAPE-ENTRY ! 0 TAPE-LEFT ! 0 TAPE-LEVEL ! ;
: READ-CDT ( -- ) BEGIN CDT-P @ CDT-N @ < WHILE GET1 BLOCK, REPEAT ;
: TAPE-INSERT ( c-addr u -- ) \ after an error the tape before stays
 DUP 10 < IF BAD-TAPE THROW THEN OVER 8 S\" ZXTape!\x1A" COMPARE IF BAD-TAPE THROW THEN
 CDT-N ! CDT-A ! 10 CDT-P ! 0 LOOP-COUNT ! TAPE @ TAPE# @ TAPE-ROOM @ { old old# room } 0 TAPE ! 0 TAPE# ! 0 TAPE-ROOM !
 ['] READ-CDT CATCH ?DUP IF TAPE-EMPTY old TAPE ! old# TAPE# ! room TAPE-ROOM ! THROW THEN
 old ?DUP IF FREE DROP THEN TAPE-REWIND TRUE TAPE-PLAYING ! ;

\ ---- Playing
: TAPE-NEXT ( -- ) \ the next entry
 TAPE-ENTRY @ TAPE# @ < 0= IF FALSE TAPE-PLAYING ! EXIT THEN
 TAPE @ TAPE-ENTRY @ CELLS + @ 1 TAPE-ENTRY +! DUP 2 RSHIFT 8 * TAPE-LEFT ! 3 AND CASE
  0 OF TAPE-LEVEL @ 1 XOR TAPE-LEVEL ! ENDOF 1 OF 0 TAPE-LEVEL ! ENDOF 2 OF 1 TAPE-LEVEL ! ENDOF
  3 OF FALSE TAPE-PLAYING ! 0 TAPE-LEFT ! ENDOF ENDCASE ;
: TAPE-TO ( t -- ) \ the tape runs up to T-state t while the motor runs and PLAY is down
 TAPE-AT @ OVER TAPE-AT ! - MOTOR @ TAPE-PLAYING @ AND 0= IF DROP EXIT THEN 7 *
 BEGIN DUP TAPE-LEFT @ < 0= TAPE-PLAYING @ AND WHILE TAPE-LEFT @ - TAPE-NEXT REPEAT
 TAPE-PLAYING @ IF NEGATE TAPE-LEFT +! ELSE DROP THEN ;
: TAPE-PLAY ( -- ) TAPE-ENTRY @ TAPE# @ < TAPE-PLAYING ! ;

\ ---- Recording
262144 CONSTANT MOST-EDGES
CREATE EDGES MOST-EDGES CELLS ALLOT VARIABLE EDGE# VARIABLE TAPE-RECORDING
: TAPE-RECORD ( -- ) 0 EDGE# ! TRUE TAPE-RECORDING ! ;
: TAPE-PORT ( port-c -- ) \ after each write to the 8255, at T-state CYCLES
 DUP 4 RSHIFT 1 AND MOTOR ! 5 RSHIFT 1 AND DUP TAPE-OUT @ = IF DROP EXIT THEN TAPE-OUT !
 MOTOR @ TAPE-RECORDING @ AND EDGE# @ MOST-EDGES < AND IF CYCLES @ EDGES EDGE# @ CELLS + ! 1 EDGE# +! THEN ;
: TAPE-POWER ( -- ) 0 TAPE-AT ! 0 MOTOR ! 0 TAPE-OUT ! TAPE-REWIND TAPE# @ 0<> TAPE-PLAYING ! ;
