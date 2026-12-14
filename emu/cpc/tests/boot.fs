\ Powers on a CPC without a window, runs it, and writes the screen as the CRTC registers and the Gate Array have
\ it at the end (all at once, not line by line: the picture of stage 2 comes later):
\ sigma emu/cpc/tests/boot.fs [--464 | --664 | --6128] [pictures [screen.ppm]]   (pictures: 150 by default)
INCLUDE emu/cpc/cpc.fs
ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
: .HEX ( n -- ) BASE @ >R HEX 0 <# # # # # #> TYPE R> BASE ! ;
: SCREEN-BYTE ( ma line byte -- value ) \ the address of the Gate Array: MA13-12, RA2-0, MA9-0, the byte
 >R 7 AND 11 LSHIFT SWAP DUP $3000 AND 2 LSHIFT SWAP $3FF AND 1 LSHIFT OR OR R> + MEMORY + C@ ;
: PEN-OF ( byte dot mode -- pen ) \ dot: 0-7, of mode 2 dots
 { b d m } m 2 = IF b 7 d - RSHIFT 1 AND EXIT THEN
 m 1 = IF d 2/ { n } b 7 n - RSHIFT 1 AND b 3 n - RSHIFT 1 AND 2* OR EXIT THEN
 d 4 / { n } b 7 n - RSHIFT 1 AND b 3 n - RSHIFT 1 AND 2* OR
 m 0= IF b 5 n - RSHIFT 1 AND 2 LSHIFT OR b 1 n - RSHIFT 1 AND 3 LSHIFT OR THEN ;
CREATE PPM 1024 400 * 3 * ALLOT VARIABLE W VARIABLE H
: DOT! ( rgb index -- ) 3 * PPM + >R DUP 16 RSHIFT R@ C! DUP 8 RSHIFT 255 AND R@ 1+ C! 255 AND R> 2 + C! ;
: SCREEN-PPM ( c-addr u -- )
 1 CR@ 16 * W ! 6 CR@ 9 CR@ 1+ * H ! W @ H @ * 0= IF 2DROP ." no screen" CR EXIT THEN
 H @ 0 DO I 9 CR@ 1+ /MOD { ra row } 1 CR@ 0 DO START-ADDRESS row 1 CR@ * + I + { ma }
   16 0 DO ma ra I 8 / SCREEN-BYTE I 8 MOD SCREEN-MODE @ PEN-OF PALETTE + C@ HW-RGB
    K W @ * J 16 * + I + DOT! LOOP LOOP LOOP
 W/O BIN CREATE-FILE THROW >R S" P6" R@ WRITE-LINE THROW
 W @ 0 <# #S #> R@ WRITE-FILE THROW S"  " R@ WRITE-FILE THROW H @ 0 <# #S #> R@ WRITE-LINE THROW S" 255" R@ WRITE-LINE THROW
 PPM W @ H @ * 3 * R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
: OPTION? ( c-addr u -- flag )
 2DUP S" --464" COMPARE 0= IF 2DROP CPC-464 TRUE EXIT THEN 2DUP S" --664" COMPARE 0= IF 2DROP CPC-664 TRUE EXIT THEN
 2DUP S" --6128" COMPARE 0= IF 2DROP CPC-6128 TRUE EXIT THEN 2DROP FALSE ;
: MAIN ( -- )
 NEXT-ARG BEGIN 2DUP OPTION? WHILE NEXT-ARG REPEAT
 DUP IF 0 0 2SWAP >NUMBER 2DROP D>S ELSE 2DROP 150 THEN
 MACHINE-START 0 ?DO FRAME LOOP
 ." PC " R.PC @ .HEX ."  mode " SCREEN-MODE @ . ." R1 " 1 CR@ . ." R6 " 6 CR@ . ." R9 " 9 CR@ . ." start " START-ADDRESS .HEX CR
 NEXT-ARG DUP IF SCREEN-PPM ELSE 2DROP THEN ;
MAIN BYE
