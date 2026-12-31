\ Powers on a CPC without a window, runs it, and writes the last picture (PICTURE, each line twice) as a PPM file:
\ sigma emu/cpc/tests/boot.fs [--464 | --664 | --6128] [pictures [screen.ppm]]   (pictures: 150 by default)
INCLUDE emu/cpc/cpc.fs
ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
: .HEX ( n -- ) BASE @ >R HEX 0 <# # # # # #> TYPE R> BASE ! ;
INCLUDE emu/cpc/tests/ppm.fs
: OPTION? ( c-addr u -- flag )
 2DUP S" --464" COMPARE 0= IF 2DROP CPC-464 TRUE EXIT THEN 2DUP S" --664" COMPARE 0= IF 2DROP CPC-664 TRUE EXIT THEN
 2DUP S" --6128" COMPARE 0= IF 2DROP CPC-6128 TRUE EXIT THEN 2DROP FALSE ;
: MAIN ( -- )
 NEXT-ARG BEGIN 2DUP OPTION? WHILE NEXT-ARG REPEAT
 DUP IF 0 0 2SWAP >NUMBER 2DROP D>S ELSE 2DROP 150 THEN
 MACHINE-START 0 ?DO FRAME LOOP
 ." PC " R.PC @ .HEX ."  mode " SCREEN-MODE @ . ." R1 " 1 CR@ . ." R6 " 6 CR@ . ." R9 " 9 CR@ . ." start " START-ADDRESS .HEX CR
 NEXT-ARG DUP IF PICTURE-PPM ELSE 2DROP THEN ;
MAIN BYE
