\ Makes a stand-alone executable of the player with SAVESYS. From the repository root:
\   sigma scripts/build-exe.fs [FILE]
\ FILE: dist/cpc by default (dist/cpc.exe on Windows). The executable takes what play.fs takes:
\   dist/cpc [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] game.dsk   (dist/cpc --help: the keys)
\ The seven ROMs of emu/cpc/roms go inside it, so it needs no other file; it runs on the same operating system and
\ CPU as the sigma that made it.
: NO-PLAY-START ;
INCLUDE emu/cpc/play.fs
ALSO CPC
CREATE HELD-ROMS 7 16384 * ALLOT \ the ROMs, in the order of ROM-FILE
: ROMS-HOLD ( -- ) 7 0 DO I HELD-ROMS I 16384 * + ROM-READ LOOP ;
: ROM-HELD ( i host -- ) SWAP 16384 * HELD-ROMS + SWAP 16384 MOVE ;
: CPC-MAIN ( -- ) \ the executable starts here (these words go into FORTH): no argument shows the usage
 1 ARG NIP 0= IF USAGE EXIT THEN PLAY-ARGUMENT ;
: NAME-USAGE ( c-addr u -- ) USAGE-NAME-SET ; \ the usage shows the executable's name
ROMS-HOLD ' ROM-HELD IS ROM-GET
PREVIOUS
REQUIRE-EXTENSION ALSO EXTENSION
CREATE EXE-NAME 1024 ALLOT VARIABLE EXE#
: DEFAULT-NAME ( -- c-addr u )
 HOST-OS S" windows" COMPARE 0= IF S" dist/cpc.exe" ELSE S" dist/cpc" THEN ;
: BUILD ( -- )
 NEXT-ARG DUP 0= IF 2DROP DEFAULT-NAME THEN
 DUP 1000 > IF ." the file name is too long" CR 1 THROW THEN
 DUP EXE# ! EXE-NAME SWAP MOVE
 S" dist" 493 MKDIR-PARENTS DROP \ 0755; it may be there already
 EXE-NAME EXE# @ NAME-USAGE ['] CPC-MAIN APP-ENTRY!
 S" SAVESYS " PAD SWAP MOVE EXE-NAME PAD 8 + EXE# @ MOVE PAD EXE# @ 8 + EVALUATE
 APP-ENTRY-OFF
 ." made " EXE-NAME EXE# @ TYPE CR ;
PREVIOUS
BUILD BYE
