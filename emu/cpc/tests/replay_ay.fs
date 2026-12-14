\ The Forth side of compare_ay.py: plays a list of writes to the AY, without the CPU, and writes the samples.
\ sigma emu/cpc/tests/replay_ay.fs EVENTS OUT
\ EVENTS: the first line "end"; then one write a line, in time order, "t reg value" (a write at T-state t), at
\ most 100000 T-states apart. OUT: the samples up to the steps at end, left and right, 16 bits little-endian.
INCLUDE emu/cpc/cpc.fs
ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
VARIABLE OUT-FILE VARIABLE IN-FILE
CREATE LINE 256 ALLOT
: NUMBER ( c-addr u -- c-addr' u' n ) \ the next decimal number of the text
 BEGIN DUP IF OVER C@ BL = ELSE FALSE THEN WHILE 1 /STRING REPEAT
 0 0 2SWAP >NUMBER 2SWAP D>S ;
: FLUSH ( -- ) SAMPLES SAMPLE# @ 4 * OUT-FILE @ WRITE-FILE THROW AY-SAMPLES-START ;
: EVENT ( c-addr u -- )
 NUMBER { t } DUP 0= IF 2DROP EXIT THEN NUMBER >R NUMBER NIP NIP R> { value reg }
 reg 14 < 0= IF t AY-NOW THEN value reg t AY-STORE FLUSH ; \ AY-STORE itself catches up for R0-R13
: MAIN ( -- )
 NEXT-ARG R/O OPEN-FILE THROW IN-FILE ! NEXT-ARG W/O BIN CREATE-FILE THROW OUT-FILE !
 LINE 256 IN-FILE @ READ-LINE THROW DROP LINE SWAP NUMBER NIP NIP { end }
 AY-POWER
 BEGIN LINE 256 IN-FILE @ READ-LINE THROW WHILE LINE SWAP EVENT REPEAT DROP
 end AY-NOW FLUSH OUT-FILE @ CLOSE-FILE THROW IN-FILE @ CLOSE-FILE THROW ;
MAIN BYE
