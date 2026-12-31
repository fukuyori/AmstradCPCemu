\ The AY-3-8912 of the CPC: its registers and its sound; loaded by emu/cpc/cpc.fs. After the model of
\ include/zx-spectrum-audio.fs of ForthSigma (its counters, its envelope of 32 steps and its levels).
\ - The AY runs at 1 MHz (the 4 MHz of the Z80 divided by 4). One step every 8 µs (32 T-states). In each step:
\   each tone counter goes up by one, and when it reaches its period (R0-R5, 12 bits; 0 counts as 1) it goes back
\   to 0 and the output of the tone turns over. A tone of period p so turns over every 8p µs: 1 MHz / (16 p).
\ - The noise counter goes up every second step; when it reaches the period (R6, 5 bits; 0 counts as 1) it goes
\   back to 0 and the shift register moves: 17 bits, the bit put in at the top is bit 0 xor bit 3; the output is
\   bit 0. It starts at 1.
\ - The envelope has 32 steps of R11-R12 (16 bits; 0 counts as 1) steps each, the level its step / 2 (0-15),
\   so a full ramp lasts 256 x R11-R12 µs. A write to R13 starts it again with its shape: bit 2 up (attack), bit
\   3 continue, bit 1 alternate, bit 0 hold; shapes 0-7 go down or up once and stay at 0.
\ - A channel gives its level (R8-R10 bits 3-0, or the envelope when bit 4 is set) when its tone output or its
\   tone-off bit (R7 bits 0-2) is 1, and its noise output or its noise-off bit (R7 bits 3-5) is 1; else 0.
\ - Levels: 3 dB a step, as include/zx-ay-levels.fs of ForthSigma (not measured on the chip).
\ Chosen here:
\ - The steps are at T-states 32, 64, 96, ... from power on. A write at T-state t comes after the steps at t or
\   before.
\ - Stereo as the jack of the CPC: channel A left, C right, B in both. Left = (2A + B) / 3, right = (2C + B) / 3.
\ - Sample n of 48000 a second is the mean of the steps at T-states T with T * 48000 / 4000000 = n (rounded
\   down); it is made at the first step of sample n + 1. The samples go into SAMPLES, left then right, and
\   SAMPLE# counts them; AY-SAMPLES-START empties SAMPLES (at the start of each picture).
\ AY-NOW is called before each write of R0-R13, and at the end of each picture.

CREATE AY-REGS 16 ALLOT VARIABLE AY-CHOSEN
CREATE AY-MASKS 255 C, 15 C, 255 C, 15 C, 255 C, 15 C, 31 C, 255 C, 31 C, 31 C, 31 C, 255 C, 255 C, 15 C, 255 C, 255 C,
CREATE LEVELS 0 , 260 , 367 , 519 , 733 , 1036 , 1463 , 2067 , 2920 , 4125 , 5826 , 8230 , 11626 , 16422 , 23197 , 32767 ,
CREATE TONE-COUNTS 3 CELLS ALLOT CREATE TONE-BITS 3 CELLS ALLOT
VARIABLE NOISE-COUNT VARIABLE NOISE-HALF VARIABLE LFSR
VARIABLE ENV-COUNT VARIABLE ENV-STEP VARIABLE ENV-ATTACK VARIABLE ENV-HOLD VARIABLE ENV-ALTERNATE VARIABLE ENV-HOLDING
VARIABLE TICK-AT VARIABLE SAMPLE-END VARIABLE SAMPLES-DONE \ T-states and samples since power on
VARIABLE LEFT-SUM VARIABLE RIGHT-SUM VARIABLE STEPS
2048 CONSTANT MOST-SAMPLES \ in a picture: 959 or 960
CREATE SAMPLES MOST-SAMPLES 2* 2* ALLOT VARIABLE SAMPLE#

: AY@ ( reg -- byte ) AY-REGS + C@ ;
CREATE TONE-PERIODS 3 CELLS ALLOT VARIABLE NOISE-PERIOD VARIABLE ENV-PERIOD
: AY-PAIR ( reg -- period ) DUP AY@ SWAP 1+ AY@ 8 LSHIFT OR 1 MAX ;
: TONE-PERIOD! ( channel -- ) DUP 2* AY-PAIR SWAP CELLS TONE-PERIODS + ! ;
: NOISE-PERIOD! ( -- ) 6 AY@ 1 MAX NOISE-PERIOD ! ;
: ENV-PERIOD! ( -- ) 11 AY-PAIR ENV-PERIOD ! ;
: AY-PERIODS! ( -- ) 3 0 DO I TONE-PERIOD! LOOP NOISE-PERIOD! ENV-PERIOD! ;
: AY-PERIOD! ( reg -- )
 DUP 6 < IF 2/ TONE-PERIOD! EXIT THEN
 CASE 6 OF NOISE-PERIOD! ENDOF 11 OF ENV-PERIOD! ENDOF 12 OF ENV-PERIOD! ENDOF ENDCASE ;
: ENV-START ( -- )
 13 AY@ { shape } shape 4 AND IF 31 ELSE 0 THEN ENV-ATTACK !
 shape 8 AND 0= IF TRUE ENV-HOLD ! ENV-ATTACK @ 0<> ENV-ALTERNATE !
 ELSE shape 1 AND 0<> ENV-HOLD ! shape 2 AND 0<> ENV-ALTERNATE ! THEN
 31 ENV-STEP ! 0 ENV-COUNT ! FALSE ENV-HOLDING ! ;
: ENV-NEXT ( -- )
 ENV-STEP @ IF -1 ENV-STEP +! EXIT THEN
 ENV-ALTERNATE @ IF ENV-ATTACK @ 31 XOR ENV-ATTACK ! THEN
 ENV-HOLD @ IF TRUE ENV-HOLDING ! ELSE 31 ENV-STEP ! THEN ;
: CHANNEL ( channel -- level )
 { channel } 7 AY@ { mixer }
 TONE-BITS channel CELLS + @ mixer channel RSHIFT OR
 LFSR @ mixer channel 3 + RSHIFT OR AND 1 AND 0= IF 0 EXIT THEN
 channel 8 + AY@ DUP 16 AND IF DROP ENV-STEP @ ENV-ATTACK @ XOR 2/ ELSE 15 AND THEN CELLS LEVELS + @ ;
: AY-STEP ( -- )
 3 0 DO TONE-COUNTS I CELLS + DUP @ 1+ DUP TONE-PERIODS I CELLS + @ < IF SWAP ! ELSE DROP 0 SWAP !
   TONE-BITS I CELLS + DUP @ 1 XOR SWAP ! THEN LOOP
 NOISE-HALF @ 1 XOR DUP NOISE-HALF ! 0= IF
  NOISE-COUNT @ 1+ DUP NOISE-PERIOD @ < IF NOISE-COUNT ! ELSE DROP 0 NOISE-COUNT !
   LFSR @ DUP 3 RSHIFT XOR 1 AND 16 LSHIFT LFSR @ 2/ OR LFSR ! THEN THEN
 ENV-HOLDING @ 0= IF ENV-COUNT @ 1+ DUP ENV-PERIOD @ < IF ENV-COUNT ! ELSE DROP 0 ENV-COUNT ! ENV-NEXT THEN THEN
 1 CHANNEL { b } 0 CHANNEL 2* b + LEFT-SUM +! 2 CHANNEL 2* b + RIGHT-SUM +! 1 STEPS +! ;
: SAMPLE-END! ( -- ) SAMPLES-DONE @ 1+ 250 * 2 + 3 / SAMPLE-END ! ; \ 4000000 / 48000 = 250 / 3, rounded up
: SAMPLE-OUT ( -- )
 SAMPLE# @ MOST-SAMPLES < 0= IF -4592 THROW THEN
 SAMPLES SAMPLE# @ 2* 2* + LEFT-SUM @ STEPS @ 3 * / OVER W! RIGHT-SUM @ STEPS @ 3 * / SWAP 2 + W!
 1 SAMPLE# +! 1 SAMPLES-DONE +! 0 LEFT-SUM ! 0 RIGHT-SUM ! 0 STEPS ! SAMPLE-END! ;
: AY-NOW ( t -- ) \ the steps at t or before
 BEGIN TICK-AT @ OVER > 0= WHILE TICK-AT @ SAMPLE-END @ < 0= IF SAMPLE-OUT THEN AY-STEP 32 TICK-AT +! REPEAT DROP ;
: AY-SAMPLES-START ( -- ) 0 SAMPLE# ! ;
: AY-POWER ( -- )
 AY-REGS 16 ERASE AY-PERIODS! 0 AY-CHOSEN ! TONE-COUNTS 3 CELLS ERASE TONE-BITS 3 CELLS ERASE
 0 NOISE-COUNT ! 0 NOISE-HALF ! 1 LFSR ! ENV-START TRUE ENV-HOLDING ! 0 ENV-STEP ! 0 ENV-ATTACK !
 32 TICK-AT ! 0 SAMPLES-DONE ! 0 LEFT-SUM ! 0 RIGHT-SUM ! 0 STEPS ! 0 SAMPLE# ! SAMPLE-END! ;
: AY-STORE ( byte reg t -- ) \ a write of the CPU at T-state t
 OVER 14 < IF AY-NOW ELSE DROP THEN TUCK AY-MASKS + C@ AND OVER AY-REGS + C!
 DUP 13 = IF DROP ENV-START ELSE AY-PERIOD! THEN ;
