\ The Forth side of compare_cpc.py: replays a list of port accesses on the CRTC and the Gate Array, without the
\ CPU, and writes what came of it. sigma emu/cpc/tests/replay.fs EVENTS MEMORY OUT
\ EVENTS: the first line "type end"; then one event a line, in time order: "t o port byte" (OUT at T-state t),
\ "t i port" (IN), "t a" (the Z80 acknowledges the interrupt). MEMORY: the 64 KiB of the screen.
\ OUT: the pictures (PICTURE at each multiple of FRAME-T up to end, as bytes), then a text part: "R t" for each
\ interrupt raised, "I t value" for each IN.
INCLUDE emu/cpc/cpc.fs
ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
VARIABLE OUT-FILE VARIABLE IN-FILE
CREATE LINE 256 ALLOT
: NUMBER ( c-addr u -- c-addr' u' n ) \ the next decimal number of the text
 BEGIN DUP IF OVER C@ BL = ELSE FALSE THEN WHILE 1 /STRING REPEAT
 0 0 2SWAP >NUMBER 2SWAP D>S ;
CREATE LOG 4000000 ALLOT VARIABLE LOG#
: LOG-TEXT ( c-addr u -- ) DUP >R LOG LOG# @ + SWAP MOVE R> LOG# +! ;
: LOG-N ( n -- ) 0 <# #S #> LOG-TEXT S"  " LOG-TEXT ;
: LOG-END ( -- ) 10 LOG LOG# @ + C! 1 LOG# +! ;
: LOG-RAISE ( cycle -- ) S" R " LOG-TEXT LOG-N LOG-END ;
VARIABLE NEXT-PICTURE
: PICTURES-TO ( t -- ) \ the CRTC up to t, writing the picture at each multiple of FRAME-T on the way
 BEGIN DUP NEXT-PICTURE @ > WHILE
  NEXT-PICTURE @ CRTC-TO PICTURE PICTURE-W PICTURE-H * OUT-FILE @ WRITE-FILE THROW FRAME-T NEXT-PICTURE +! REPEAT
 CRTC-TO ;
: EVENT ( c-addr u -- )
 NUMBER { t } DUP 0= IF 2DROP EXIT THEN t PICTURES-TO t CYCLES !
 BEGIN DUP IF OVER C@ BL = ELSE FALSE THEN WHILE 1 /STRING REPEAT
 OVER C@ >R 1 /STRING R> CASE
  [CHAR] o OF NUMBER >R NUMBER NIP NIP R> OUT-NOW ENDOF
  [CHAR] i OF NUMBER NIP NIP IN-NOW S" I " LOG-TEXT t LOG-N LOG-N LOG-END ENDOF
  [CHAR] a OF 2DROP ACKNOWLEDGED ENDOF
  >R 2DROP R> ENDCASE ;
: MAIN ( -- )
 NEXT-ARG R/O OPEN-FILE THROW IN-FILE ! NEXT-ARG { ma mu } NEXT-ARG { oa ou }
 LINE 256 IN-FILE @ READ-LINE THROW DROP LINE SWAP NUMBER >R NUMBER NIP NIP R> { end type }
 type CRTC-TYPE ! CPC-464 MACHINE-START
 ma mu R/O BIN OPEN-FILE THROW >R MEMORY 65536 R@ READ-FILE THROW DROP R> CLOSE-FILE THROW
 ['] LOG-RAISE IS RAISED FRAME-T NEXT-PICTURE ! 0 LOG# !
 oa ou W/O BIN CREATE-FILE THROW OUT-FILE !
 BEGIN LINE 256 IN-FILE @ READ-LINE THROW WHILE LINE SWAP EVENT REPEAT DROP
 end 1+ PICTURES-TO
 LOG LOG# @ OUT-FILE @ WRITE-FILE THROW OUT-FILE @ CLOSE-FILE THROW IN-FILE @ CLOSE-FILE THROW ;
MAIN BYE
