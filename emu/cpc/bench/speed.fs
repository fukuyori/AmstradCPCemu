\ The speed of the machine without a window or sound device:
\ sigma emu/cpc/bench/speed.fs [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] FILE   (.dsk, .cdt, .sna, .zip)
\ Puts FILE in and types for it as play.fs does, runs 2000 pictures to get past the loading (from picture 1500 SPACE
\ and fire 1 held now and then, as in tests/try.fs), then times 600 more (12 seconds of a real machine) with the
\ sound computed, and prints the time a picture took. A real picture lasts 19.968 ms (79872 T at 4 MHz).
: NO-PLAY-START ;
INCLUDE emu/cpc/play.fs
ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
: HOLD-BUTTONS ( picture -- ) \ SPACE, then fire 1 on the next round
 DUP 1500 < IF DROP EXIT THEN 1500 - 150 /MOD SWAP 6 < IF 1 AND IF 9 5 KEY-AT ELSE 5 7 KEY-AT THEN PRESS-KEY ELSE DROP THEN ;
: RUN-SOME ( from to -- ) SWAP ?DO KEYS-UP TYPE-NOW I HOLD-BUTTONS FRAME LOOP ;
: .MS ( us -- ) 10 / 100 /MOD 0 .R [CHAR] . EMIT 0 <# # # #> TYPE ;
: SPEED ( -- )
 TAPE-EMPTY 0 DISC-EJECT 1 DISC-EJECT MACHINE-START -1 LOADED-KIND ! 0 LOAD-NOW AUTO-TYPE
 0 2000 RUN-SOME UTIME DROP 2000 2600 RUN-SOME UTIME DROP SWAP - { us }
 ." 600 pictures: " us 1000 / . ." ms, " us 600 / .MS ."  ms a picture (PC " R.PC @ HEX . DECIMAL ." )" CR ;
: MAIN ( -- )
 TRUE TO AUTO-RUN CPC-6128 1 CRTC-TYPE ! FALSE MACHINE-GIVEN ! FALSE CRTC-GIVEN ! FALSE RUN-GIVEN !
 NEXT-ARG BEGIN 2DUP OPTION? WHILE NEXT-ARG REPEAT
 DUP 0= IF 2DROP ." sigma emu/cpc/bench/speed.fs [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] FILE" CR EXIT THEN
 0 FILES# ! FILE+ ['] SPEED CATCH ?DUP IF ." stopped: " ERROR-TEXT CR THEN ;
MAIN BYE
