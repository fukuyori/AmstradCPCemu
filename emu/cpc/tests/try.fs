\ Runs a game without a window or sound device and reports how it goes:
\ sigma emu/cpc/tests/try.fs [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] FILE [pictures [picture.ppm]]
\ FILE: .dsk, .cdt, .sna or .zip, put in and typed for as by play.fs (pictures: 3000 by default). From picture 1500
\ on, SPACE (and fire 1 of joystick 0 on the next round) is held for 6 pictures in every 150, to get past a title.
\ Every 250 pictures one line: the PC, how many dots changed since the last line, the lowest and highest sample of
\ those pictures, and whether the tape motor is on. The last picture goes to picture.ppm when it is given (each line
\ twice). An error stops it and is shown with its text.
: NO-PLAY-START ;
INCLUDE emu/cpc/play.fs
ALSO AUDIO ALSO EXTENSION ALSO GRAPHICS ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
PICTURE-W PICTURE-H * CONSTANT DOTS
CREATE BEFORE DOTS ALLOT VARIABLE LOW VARIABLE HIGH
: DOTS-CHANGED ( -- n ) 0 DOTS 0 DO PICTURE I + C@ BEFORE I + C@ <> - LOOP PICTURE BEFORE DOTS MOVE ;
: SIGNED16 ( u -- n ) $FFFF AND DUP $8000 AND IF $10000 - THEN ;
: SAMPLED ( -- ) \ the samples of this picture, left and right
 SAMPLE# @ 2* 0 ?DO SAMPLES I 2* + W@ SIGNED16 DUP LOW @ MIN LOW ! HIGH @ MAX HIGH ! LOOP ;
: .HEX ( n -- ) BASE @ >R HEX 0 <# # # # # #> TYPE R> BASE ! ;
: REPORT ( picture -- )
 ." picture " 5 .R ."   PC " R.PC @ .HEX ."   dots changed " DOTS-CHANGED 6 .R ."   samples " LOW @ 6 .R HIGH @ 6 .R
 MOTOR @ IF ."   tape motor on" THEN CR 32767 LOW ! -32768 HIGH ! ;
CREATE PPM PICTURE-W 3 * ALLOT
: PICTURE-PPM ( c-addr u -- )
 W/O BIN CREATE-FILE THROW >R S" P6" R@ WRITE-LINE THROW
 S" 768 544" R@ WRITE-LINE THROW S" 255" R@ WRITE-LINE THROW
 PICTURE-H 0 DO PICTURE-W 0 DO PICTURE J PICTURE-W * + I + C@ HW-RGB 3 I * PPM + >R
   DUP 16 RSHIFT R@ C! DUP 8 RSHIFT 255 AND R@ 1+ C! 255 AND R> 2 + C! LOOP
  2 0 DO PPM PICTURE-W 3 * R@ WRITE-FILE THROW LOOP LOOP R> CLOSE-FILE THROW ;
: BUTTONS ( picture -- ) \ SPACE, then fire 1 on the next round
 DUP 1500 < IF DROP EXIT THEN 1500 - 150 /MOD SWAP 6 < IF 1 AND IF 9 5 KEY-AT ELSE 5 7 KEY-AT THEN PRESS-KEY ELSE DROP THEN ;
: .KIND ( -- ) LOADED-KIND @ CASE 0 OF ." a tape" ENDOF 1 OF ." a snapshot" ENDOF 2 OF ." a disc" ENDOF ENDCASE ;
: .MODEL ( -- ) MODEL @ CASE 0 OF ." 464" ENDOF 1 OF ." 664" ENDOF ." 6128" ENDCASE ;
: .TYPED ( -- ) TYPED# @ 0= IF ." nothing typed" EXIT THEN ." typed: "
 TYPED# @ 0 DO TYPED I CELLS + @ DUP -1 = IF DROP ." (wait)" ELSE
  128 0 DO I CELLS CHAR-KEYS + @ OVER = IF I 13 = IF ." (RETURN)" ELSE I EMIT THEN LEAVE THEN LOOP DROP THEN LOOP ;
: RUN-PICTURES ( pictures -- )
 BEFORE DOTS ERASE 32767 LOW ! -32768 HIGH !
 0 ?DO KEYS-UP TYPE-NOW I BUTTONS FRAME SAMPLED I 1+ 250 MOD 0= IF I 1+ REPORT THEN LOOP ;
: MAIN ( -- )
 TRUE TO AUTO-RUN CPC-6128 1 CRTC-TYPE ! FALSE MACHINE-GIVEN ! FALSE CRTC-GIVEN ! FALSE RUN-GIVEN !
 NEXT-ARG BEGIN 2DUP OPTION? WHILE NEXT-ARG REPEAT
 DUP 0= IF 2DROP USAGE EXIT THEN 0 FILES# ! FILE+
 NEXT-ARG DUP IF 0 0 2SWAP >NUMBER 2DROP D>S ELSE 2DROP 3000 THEN >R
 TAPE-EMPTY 0 DISC-EJECT 1 DISC-EJECT MACHINE-START -1 LOADED-KIND !
 0 ['] LOAD-NOW CATCH ?DUP IF NIP R> DROP ." not loaded: " ERROR-TEXT CR EXIT THEN AUTO-TYPE
 .KIND ."  on the " .MODEL ." , CRTC type " CRTC-KIND @ . ." , " .TYPED CR
 R> ['] RUN-PICTURES CATCH ?DUP IF NIP ." stopped at PC " R.PC @ .HEX ." : " ERROR-TEXT CR EXIT THEN
 NEXT-ARG DUP IF PICTURE-PPM ELSE 2DROP THEN ;
MAIN BYE
