\ The player (play.fs) with a scripted clock, keyboard, window, gamepads and sound device. Run from the repository root:
\ sigma emu/cpc/tests/run-play.fs   Exit code 1 when a check fails. No window is opened. It writes files cpc-test.*
\ here and deletes them.
\ The command line of play.fs reads its arguments from T-ARGV here.
CREATE T-ARGV 6 2* CELLS ALLOT VARIABLE T-ARGC VARIABLE T-ARG#
: NEXT-ARG ( -- c-addr u ) T-ARG# @ T-ARGC @ < IF T-ARGV T-ARG# @ 2* CELLS + 2@ 1 T-ARG# +! ELSE 0 0 THEN ;
: NO-PLAY-START ;
INCLUDE emu/cpc/play.fs
ALSO AUDIO ALSO EXTENSION ALSO GRAPHICS ALSO Z80 ALSO CPC DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK ( actual expected c-addr u -- )
 2SWAP 2DUP = IF 2DROP 2DROP ELSE 2SWAP ." FAIL " TYPE ."  expected " . ." actual " . CR 1 FAILURES +! THEN 1 CHECKS +! ;
: NEAR ( actual expected within c-addr u -- ) 2>R >R 2DUP - ABS R> > IF 2R> CHECK ELSE 2DROP TRUE TRUE 2R> CHECK THEN ;

\ ---- The scripted host. One poll of the keys is one round of the loop, and costs T-STEP us.
VARIABLE T-US VARIABLE T-STEP VARIABLE T-POLLS VARIABLE T-END VARIABLE T-CLOSES VARIABLE T-CLOSE-AT
VARIABLE T-OPENS VARIABLE T-SHUTS VARIABLE T-SHOWS VARIABLE T-FOCUS VARIABLE T-PADS VARIABLE T-ERROR VARIABLE T-CHAR
CREATE T-EVENTS 8 2* CELLS ALLOT VARIABLE T-EVENTS# \ poll and key
CREATE T-SCAN 256 ALLOT CREATE T-PAD 10 CELLS ALLOT VARIABLE T-GIVEN VARIABLE T-SCANS VARIABLE T-JUMP VARIABLE T-JUMP-AT VARIABLE T-JUMPING
: EVENT ( key poll -- ) T-EVENTS T-EVENTS# @ 2* CELLS + 2! 1 T-EVENTS# +! ;
: S-NOW ( -- us ) T-US @ ;
: S-WAIT ( ms -- ) 1000 * T-US +! T-JUMPING @ IF FALSE T-JUMPING ! T-JUMP @ T-US +! THEN ; \ the clock is set while waiting
: S-KEY ( -- key | -1 )
 T-GIVEN @ IF FALSE T-GIVEN ! -1 EXIT THEN 1 T-POLLS +! T-STEP @ T-US +! T-POLLS @ T-JUMP-AT @ = T-JUMPING !
 T-POLLS @ T-END @ = IF TRUE T-GIVEN ! 27 EXIT THEN
 T-EVENTS# @ 0 ?DO T-EVENTS I 2* CELLS + 2@ T-POLLS @ = IF TRUE T-GIVEN ! UNLOOP EXIT THEN DROP LOOP -1 ;
: S-HELD? ( key -- flag ) T-CHAR @ = ;
: S-SCANS? ( -- flag ) T-SCANS @ ;
: S-SCAN? ( scancode -- flag ) DUP 256 U< IF T-SCAN + C@ 0<> ELSE DROP FALSE THEN ;
: S-SHOW ( -- ) 1 T-SHOWS +! T-ERROR @ T-SHOWS @ 5 = AND THROW ;
: S-PAD ( n -- x y hat buttons standard? ) 5 * CELLS T-PAD + 5 0 DO DUP I CELLS + @ SWAP LOOP DROP ;
: S-FOCUS? T-FOCUS @ ; : S-CLOSES T-CLOSE-AT @ DUP IF T-POLLS @ > 0= THEN T-CLOSES @ + ;
: S-OPEN 1 T-OPENS +! ; : S-SHUT 1 T-SHUTS +! ; : S-PADS T-PADS @ ;
' S-NOW IS HOST-NOW ' S-WAIT IS HOST-WAIT ' S-KEY IS HOST-KEY ' S-HELD? IS HOST-HELD? ' S-SCAN? IS HOST-SCAN? ' S-SCANS? IS HOST-SCANS?
' S-FOCUS? IS HOST-FOCUS? ' S-CLOSES IS HOST-CLOSES ' S-OPEN IS HOST-OPEN ' S-SHOW IS HOST-SHOW ' S-SHUT IS HOST-CLOSE
' S-PADS IS HOST-PADS ' S-PAD IS HOST-PAD
\ The sound device plays T-RATE frames (left and right) a second of the scripted clock, from T-ASLEEP us after it
\ was opened. It holds 8192; when it runs empty it waits for more.
VARIABLE T-RATE VARIABLE T-ASLEEP VARIABLE D-OPEN VARIABLE D-OPENS VARIABLE D-IN VARIABLE D-START VARIABLE D-HIGH VARIABLE D-LOW
VARIABLE D-ERROR VARIABLE D-STUCK VARIABLE D-BASE VARIABLE D-LOUD \ D-LOUD: a sample other than 0 was sent
: PLAYED ( -- n ) T-US @ D-START @ - 0 MAX T-RATE @ 1000000 */ D-BASE @ + ;
: S-SOUND-QUEUED ( -- n ) \ empty: it waits for more from now
 PLAYED D-IN @ < 0= IF D-IN @ D-BASE ! T-US @ D-START @ MAX D-START ! THEN D-IN @ PLAYED - ;
: S-SOUND-WRITE ( c-addr n -- written )
 2DUP 0 ?DO DUP I 4 * + L@ IF TRUE D-LOUD ! THEN LOOP DROP
 NIP 8192 S-SOUND-QUEUED - MIN DUP D-IN +! S-SOUND-QUEUED DUP D-HIGH @ MAX D-HIGH ! D-LOW @ MIN D-LOW ! ;
: S-SOUND-OPEN ( -- ) D-ERROR @ THROW D-OPEN @ IF -528 THROW THEN TRUE D-OPEN ! 1 D-OPENS +! 0 D-IN ! 0 D-BASE ! T-US @ T-ASLEEP @ + D-START ! 0 D-HIGH ! 99999 D-LOW ! FALSE D-LOUD ! ;
: S-SOUND-CLOSE ( -- ) D-STUCK @ IF -1 D-STUCK +! -528 THROW THEN FALSE D-OPEN ! ; \ fails D-STUCK times
' S-SOUND-OPEN IS HOST-SOUND-OPEN ' S-SOUND-CLOSE IS HOST-SOUND-CLOSE ' S-SOUND-QUEUED IS HOST-SOUND-QUEUED
' S-SOUND-WRITE IS HOST-SOUND-WRITE
: SCRIPT ( polls -- ) \ Esc after so many
 1+ T-END ! 5000000000 T-US ! 3000 T-STEP ! 0 T-POLLS ! 7 T-CLOSES ! 0 T-CLOSE-AT ! 0 T-OPENS ! 0 T-SHUTS ! 0 T-SHOWS !
 TRUE T-FOCUS ! TRUE T-SCANS ! 0 T-JUMP-AT ! 0 T-JUMP ! FALSE T-JUMPING ! 0 T-PADS ! 0 T-ERROR ! 0 T-CHAR ! 0 T-EVENTS# !
 T-SCAN 256 ERASE T-PAD 10 CELLS ERASE FALSE T-GIVEN !
 48000 T-RATE ! 0 T-ASLEEP ! 0 D-ERROR ! 0 D-OPENS ! TRUE TO SOUND-ON ;
: USED ( -- us ) T-US @ 5000000000 - ;

\ ---- The screen: the characters of the font of the firmware in mode 1, 40 by 25 from $C000
: SCREEN-CHAR ( column row -- char ) \ 0 when no character of the font is there
 { c r } 8 0 DO r 80 * c 2* + I 2048 * + $C000 + MEMORY + DUP C@ $F0 AND SWAP 1+ C@ 4 RSHIFT OR LOOP
 256 0 DO TRUE 8 0 DO OS-ROM $3800 + J 8 * + I + C@ 9 I - PICK = AND LOOP IF 8 0 DO DROP LOOP I UNLOOP EXIT THEN LOOP
 8 0 DO DROP LOOP 0 ;
: ON-SCREEN? ( c-addr u -- flag ) \ somewhere on a line
 { a u } 25 0 DO 41 u - 0 DO TRUE u 0 DO J I + K SCREEN-CHAR a I + C@ = AND LOOP IF UNLOOP UNLOOP TRUE EXIT THEN LOOP LOOP FALSE ;
: PICTURES ( n -- ) 0 ?DO KEYS-UP TYPE-NOW FRAME LOOP ;
: TYPE-NOW-RUN ( c-addr u pictures -- ) \ typed by the typing of play.fs from now
 >R TYPING-CLEAR FRAMES @ TYPE-FROM ! TYPE-TEXT R> PICTURES ;
: WRITE-BYTES ( c-addr u name-addr name-u -- ) W/O BIN CREATE-FILE THROW >R R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;

\ ---- The keyboard
: DOWN-KEYS ( -- key count ) \ the keys pressed in KEY-ROWS: the last one, and how many
 -1 0 10 0 DO 8 0 DO KEY-ROWS J + C@ I RSHIFT 1 AND 0= IF NIP J 8 * I + SWAP 1+ THEN LOOP LOOP ;
: SCAN-KEY ( scancode -- key ) \ alone in a window; -2 for more than one
 T-SCAN 256 ERASE 1 SWAP T-SCAN + C! KEYS-UP CPC-KEYS DOWN-KEYS 1 > IF DROP -2 THEN T-SCAN 256 ERASE ;
: CHAR-KEY ( char -- key ) FALSE T-SCANS ! T-SCAN 256 ERASE T-CHAR ! KEYS-UP CPC-KEYS DOWN-KEYS 1 > IF DROP -2 THEN TRUE T-SCANS ! 0 T-CHAR ! ;
CREATE SEEN-KEYS 80 ALLOT
: TEST-KEYS ( -- )
 0 SCRIPT
 SC-1 SCAN-KEY 8 0 KEY-AT S" 1" CHECK SC-Q SCAN-KEY 8 3 KEY-AT S" Q" CHECK SC-A SCAN-KEY 8 5 KEY-AT S" A" CHECK
 SC-Z SCAN-KEY 8 7 KEY-AT S" Z" CHECK SC-0 SCAN-KEY 4 0 KEY-AT S" 0" CHECK SC-P SCAN-KEY 3 3 KEY-AT S" P" CHECK
 SC-M SCAN-KEY 4 6 KEY-AT S" M" CHECK SC-V SCAN-KEY 6 7 KEY-AT S" V" CHECK SC-X SCAN-KEY 7 7 KEY-AT S" X" CHECK
 SC-COMMA SCAN-KEY 4 7 KEY-AT S" ," CHECK SC-PERIOD SCAN-KEY 3 7 KEY-AT S" ." CHECK SC-SLASH SCAN-KEY 3 6 KEY-AT S" /" CHECK
 SC-SEMICOLON SCAN-KEY 3 5 KEY-AT S" ; of the PC: : of the CPC, beside L" CHECK
 SC-APOSTROPHE SCAN-KEY 3 4 KEY-AT S" : of the PC: ; of the CPC" CHECK
 SC-LEFTBRACKET SCAN-KEY 3 2 KEY-AT S" @" CHECK SC-RIGHTBRACKET SCAN-KEY 2 1 KEY-AT S" [" CHECK
 SC-BACKSLASH SCAN-KEY 2 3 KEY-AT S" ]" CHECK SC-NONUSHASH SCAN-KEY 2 3 KEY-AT S" ] (non-US #)" CHECK
 SC-EQUALS SCAN-KEY 3 0 KEY-AT S" ^" CHECK SC-MINUS SCAN-KEY 3 1 KEY-AT S" -" CHECK
 SC-INTERNATIONAL3 SCAN-KEY 2 0 KEY-AT S" yen: CLR" CHECK SC-DELETE SCAN-KEY 2 0 KEY-AT S" Delete: CLR" CHECK
 SC-INTERNATIONAL1 SCAN-KEY 2 6 KEY-AT S" \" CHECK SC-BACKSPACE SCAN-KEY 9 7 KEY-AT S" DEL" CHECK
 SC-RETURN SCAN-KEY 2 2 KEY-AT S" RETURN" CHECK SC-RALT SCAN-KEY 0 6 KEY-AT S" right Alt: ENTER" CHECK
 SC-INTERNATIONAL4 SCAN-KEY 0 6 KEY-AT S" henkan: ENTER" CHECK SC-LALT SCAN-KEY 1 1 KEY-AT S" left Alt: COPY" CHECK
 SC-INTERNATIONAL5 SCAN-KEY 1 1 KEY-AT S" muhenkan: COPY" CHECK
 SC-LSHIFT SCAN-KEY 2 5 KEY-AT S" SHIFT" CHECK SC-RSHIFT SCAN-KEY 2 5 KEY-AT S" right SHIFT" CHECK
 SC-LCTRL SCAN-KEY 2 7 KEY-AT S" CONTROL" CHECK SC-CAPSLOCK SCAN-KEY 8 6 KEY-AT S" CAPS LOCK" CHECK
 SC-TAB SCAN-KEY 8 4 KEY-AT S" TAB" CHECK SC-GRAVE SCAN-KEY 8 2 KEY-AT S" hankaku: ESC" CHECK SC-F1 SCAN-KEY 8 2 KEY-AT S" F1: ESC" CHECK
 SC-SPACE SCAN-KEY 5 7 KEY-AT S" SPACE" CHECK
 SC-UP SCAN-KEY 0 0 KEY-AT S" up" CHECK SC-RIGHT SCAN-KEY 0 1 KEY-AT S" right" CHECK SC-DOWN SCAN-KEY 0 2 KEY-AT S" down" CHECK
 SC-LEFT SCAN-KEY 1 0 KEY-AT S" left" CHECK
 SC-KP-8 SCAN-KEY 9 0 KEY-AT S" keypad 8: joystick up" CHECK SC-KP-2 SCAN-KEY 9 1 KEY-AT S" keypad 2: down" CHECK
 SC-KP-4 SCAN-KEY 9 2 KEY-AT S" keypad 4: left" CHECK SC-KP-6 SCAN-KEY 9 3 KEY-AT S" keypad 6: right" CHECK
 SC-KP-0 SCAN-KEY 9 5 KEY-AT S" keypad 0: fire 1" CHECK SC-KP-ENTER SCAN-KEY 9 5 KEY-AT S" keypad Enter: fire 1" CHECK
 SC-KP-PERIOD SCAN-KEY 9 4 KEY-AT S" keypad .: fire 2" CHECK SC-KP-7 SCAN-KEY -2 S" keypad 7: two ways" CHECK
 SC-F2 SCAN-KEY -1 S" F2: none" CHECK
 \ the 36 letters and digits each give a key of their own
 SEEN-KEYS 80 ERASE 26 0 DO 1 SC-A I + SCAN-KEY SEEN-KEYS + C! LOOP 10 0 DO 1 SC-1 I + SCAN-KEY SEEN-KEYS + C! LOOP
 0 80 0 DO SEEN-KEYS I + C@ + LOOP 36 S" 36 keys" CHECK
 [CHAR] q T-CHAR ! SC-A SCAN-KEY 8 5 KEY-AT S" in a window the place counts, not the character" CHECK 0 T-CHAR !
 [CHAR] q CHAR-KEY 8 3 KEY-AT S" q as a character" CHECK [CHAR] Q CHAR-KEY 8 3 KEY-AT S" Q as a character" CHECK
 [CHAR] 7 CHAR-KEY 5 1 KEY-AT S" 7 as a character" CHECK [CHAR] @ CHAR-KEY 3 2 KEY-AT S" @ as a character" CHECK
 [CHAR] : CHAR-KEY 3 5 KEY-AT S" : as a character" CHECK [CHAR] ; CHAR-KEY 3 4 KEY-AT S" ; as a character" CHECK
 K-LEFT CHAR-KEY 1 0 KEY-AT S" left as a character" CHECK 13 CHAR-KEY 2 2 KEY-AT S" Enter as a character" CHECK
 K-BACKSPACE CHAR-KEY 9 7 KEY-AT S" Backspace as a character" CHECK 32 CHAR-KEY 5 7 KEY-AT S" space as a character" CHECK
 K-F1 CHAR-KEY 8 2 KEY-AT S" F1 as a character" CHECK
 CPC-6128 MACHINE-START TYPING-CLEAR FALSE T-FOCUS ! T-SCAN 256 ERASE 1 SC-A T-SCAN + C! KEYS-READ DOWN-KEYS NIP 0 S" no focus" CHECK
 TRUE T-FOCUS ! KEYS-READ DOWN-KEYS NIP 1 S" focus" CHECK T-SCAN 256 ERASE ;

\ ---- The joysticks
: PAD! ( x y hat buttons standard? pad -- ) 5 * CELLS T-PAD + 4 CELLS + 5 0 DO TUCK ! 1 CELLS - LOOP DROP ;
: STICKS ( -- joystick0 joystick1 ) KEYS-UP PADS-READ KEY-ROWS 9 + C@ 63 AND 63 XOR KEY-ROWS 6 + C@ 63 AND 63 XOR ;
: ONE ( x y hat buttons standard? -- mask ) 1 T-PADS ! 0 PAD! STICKS DROP ;
: TEST-PADS ( -- )
 0 SCRIPT AXES-SEEN 4 ERASE
 STICKS 0 S" none: joystick 1" CHECK 0 S" none: joystick 0" CHECK
 0 0 0 1 TRUE ONE 32 S" south: fire 1" CHECK 0 0 0 4 TRUE ONE 32 S" west: fire 1" CHECK
 0 0 0 2 TRUE ONE 16 S" east: fire 2" CHECK 0 0 0 8 TRUE ONE 16 S" north: fire 2" CHECK
 0 0 0 $800 TRUE ONE 1 S" cross up" CHECK 0 0 0 $1000 TRUE ONE 2 S" cross down" CHECK
 0 0 0 $2000 TRUE ONE 4 S" cross left" CHECK 0 0 0 $4000 TRUE ONE 8 S" cross right" CHECK
 0 0 0 $1800 TRUE ONE 0 S" cross up and down: neither" CHECK 0 0 0 $6000 TRUE ONE 0 S" cross left and right: neither" CHECK
 20000 -20000 0 0 TRUE ONE 9 S" stick right and up" CHECK 16000 0 0 0 TRUE ONE 0 S" stick near the middle" CHECK
 0 0 1 0 FALSE ONE 1 S" hat up" CHECK 0 0 6 0 FALSE ONE 10 S" hat down and right" CHECK
 0 0 0 1 FALSE ONE 32 S" unknown 0: fire 1" CHECK 0 0 0 8 FALSE ONE 32 S" unknown 3: fire 1" CHECK
 0 0 0 2 FALSE ONE 16 S" unknown 1: fire 2" CHECK 0 0 0 4 FALSE ONE 16 S" unknown 2: fire 2" CHECK
 0 0 0 $10 FALSE ONE 0 S" unknown 4: nothing" CHECK
 AXES-SEEN 4 ERASE -32768 -32768 0 0 FALSE ONE 0 S" untouched unknown pad" CHECK
 0 0 0 0 FALSE ONE DROP -32768 0 0 0 FALSE ONE 4 S" touched" CHECK
 2 T-PADS ! 0 0 0 0 TRUE 0 PAD! 0 0 0 $801 TRUE 1 PAD! STICKS 33 S" pad 2: joystick 1, up and fire 1" CHECK 0 S" not 0" CHECK
 KEYS-UP PADS-READ DOWN-KEYS 2 S" joystick 1: two keys" CHECK DROP
 KEY-ROWS 6 + C@ 2 AND 0= FALSE S" not the key 5" CHECK KEY-ROWS 6 + C@ 1 AND 0 S" the key 6" CHECK
 0 0 0 1 TRUE 0 PAD! 0 0 0 0 TRUE 1 PAD! FALSE T-FOCUS ! CPC-6128 MACHINE-START TYPING-CLEAR KEYS-READ
 DOWN-KEYS NIP 0 S" no focus: no joystick" CHECK TRUE T-FOCUS ! KEYS-READ DOWN-KEYS NIP 1 S" focus: fire" CHECK 0 T-PADS ! ;

\ ---- Discs: of the DATA format (sectors $C1-$C9, directory in $C1-$C4 of track 0) or of the SYSTEM format ($41-$49,
\ directory on track 2), all $E5
CREATE DSK 200000 ALLOT VARIABLE DSK#
: D! ( byte offset -- ) DSK + C! ;
: D-TEXT ( c-addr u offset -- ) DSK + SWAP MOVE ;
: DISC-MAKE ( first -- ) \ standard .dsk, 40 tracks of 9 sectors of 512 bytes
 { first } DSK 200000 ERASE S\" MV - CPCEMU Disk-File\r\nDisk-Info\r\n" 0 D-TEXT 40 $30 D! 1 $31 D! 4864 256 /MOD $33 D! $32 D!
 40 0 DO 256 I 4864 * + { t } S\" Track-Info\r\n" t D-TEXT I t $10 + D! 2 t $14 + D! 9 t $15 + D! $4E t $16 + D! $E5 t $17 + D!
  9 0 DO J t $18 + I 8 * + D! first I + t $1A + I 8 * + D! 2 t $1B + I 8 * + D! LOOP
  DSK t + 256 + 4608 $E5 FILL LOOP 256 40 4864 * + DSK# ! ;
: SECTOR-AT ( track i -- offset ) 512 * SWAP 4864 * + 512 + ;
: ENTRY-AT ( entry -- offset ) 32 * 0 0 SECTOR-AT + ; \ in the directory of the DATA format
: ENTRY! ( user c-addr u entry -- ) \ a file of one record
 ENTRY-AT { at } DSK at + 1+ SWAP MOVE at D! 0 at 12 + D! 1 at 15 + D! 2 at 16 + D! ;
: BIT7! ( offset -- ) DSK + DUP C@ $80 OR SWAP C! ;
: DRIVE>DSK ( -- ) \ the disc in drive A (DATA format) into DSK
 40 0 DO 9 0 DO 0 J 0 TRACK-CELL @ I SECTOR 7 CELLS + @ DSK J I SECTOR-AT + 512 MOVE LOOP LOOP ;
: FOUND$ ( -- c-addr u ) FOUND FOUND# @ ;
: INSERTED ( -- ) DSK DSK# @ 0 DISC-INSERT ;
: TEST-DIRECTORY ( -- )
 $C1 DISC-MAKE INSERTED FIND-PROGRAM FALSE S" empty disc: nothing" CHECK DISC-FILES @ 0 S" no files" CHECK
 0 S" README  TXT" 0 ENTRY! 0 S" GAME    BIN" 1 ENTRY! 0 S" LOADER  BAS" 2 ENTRY! INSERTED
 FIND-PROGRAM TRUE S" a program" CHECK FOUND$ S" GAME" COMPARE 0 S" the first that runs: GAME" CHECK DISC-FILES @ 3 S" 3 files" CHECK
 0 S" DISC    BAS" 6 ENTRY! INSERTED FIND-PROGRAM DROP FOUND$ S" DISC" COMPARE 0 S" DISC goes first" CHECK
 $C1 DISC-MAKE 1 S" GAME    BIN" 0 ENTRY! $E5 S" OLD     BAS" 1 ENTRY! 0 S" A-B     BAS" 2 ENTRY! 0 S" NOTYPE     " 3 ENTRY!
 INSERTED FIND-PROGRAM TRUE S" a file without a type" CHECK FOUND$ S" NOTYPE" COMPARE 0 S" not user 1, not deleted, not A-B" CHECK
 $C1 DISC-MAKE 0 S" GAME    BIN" 0 ENTRY! 0 ENTRY-AT 9 + BIT7! 0 ENTRY-AT 10 + BIT7! INSERTED FIND-PROGRAM TRUE S" read-only and hidden" CHECK
 $C1 DISC-MAKE 0 S" GAME    BIN" 0 ENTRY! 1 0 ENTRY-AT 12 + D! INSERTED FIND-PROGRAM FALSE S" the second extent is not a file" CHECK
 \ what is typed
 CPC-6128 MACHINE-START 2 LOADED-KIND ! TRUE TO AUTO-RUN
 $41 DISC-MAKE INSERTED AUTO-TYPE TYPED# @ 5 S" SYSTEM format, no files: |cpm and RETURN" CHECK
 TYPED @ 3 2 KEY-AT 256 + S" | with SHIFT" CHECK
 $C1 DISC-MAKE INSERTED AUTO-TYPE TYPED# @ 4 S" DATA format, no files: cat" CHECK
 0 S" AB1     BIN" 0 ENTRY! INSERTED AUTO-TYPE TYPED# @ 8 S" run-quote and the name" CHECK
 TYPED 4 CELLS + @ 8 5 KEY-AT S" a" CHECK TYPED 6 CELLS + @ 8 0 KEY-AT S" 1" CHECK
 TYPE-FROM @ 200 S" from picture 200" CHECK
 FALSE TO AUTO-RUN AUTO-TYPE TYPED# @ 0 S" --no-run" CHECK TRUE TO AUTO-RUN
 1 LOADED-KIND ! AUTO-TYPE TYPED# @ 0 S" a snapshot: nothing" CHECK
 CPC-464 MACHINE-START 2 LOADED-KIND ! AUTO-TYPE TYPED# @ 0 S" a disc in a 464: nothing" CHECK
 0 LOADED-KIND ! AUTO-TYPE TYPED# @ 7 S" a tape in a 464: run-quote RETURN, a wait, a space" CHECK
 TYPED 5 CELLS + @ -1 S" the wait" CHECK TYPE-FROM @ 150 S" from picture 150" CHECK
 CPC-664 MACHINE-START AUTO-TYPE TYPED# @ 13 S" a tape in a 664: |tape first" CHECK
 CPC-6128 MACHINE-START 0 DISC-EJECT ;

\ ---- Typing: the keys of TYPE-TEXT
: TEST-TYPING ( -- )
 CPC-6128 MACHINE-START 200 PICTURES S" Ready" ON-SCREEN? TRUE S" Ready" CHECK
 S\" print 67-25\r" 80 TYPE-NOW-RUN S" 42" ON-SCREEN? TRUE S" typed and answered" CHECK
 S\" print \"ab|\"\r" 90 TYPE-NOW-RUN S" ab|" ON-SCREEN? TRUE S" -quote and | with SHIFT" CHECK
 S\" print (6+1)*6=42;3/3,\r" 160 TYPE-NOW-RUN S" -1  1" ON-SCREEN? TRUE S" ( + ) * = , / ;" CHECK
 S" PRINT" 1 TYPE-NOW-RUN TYPED @ 3 3 KEY-AT S" capitals as small letters" CHECK
 TYPING-CLEAR S\" a~\tb" TYPE-TEXT TYPED# @ 2 S" other characters left out" CHECK
 TYPING-CLEAR S" 7" TYPE-TEXT FRAMES @ TYPE-FROM ! FALSE T-FOCUS ! KEYS-READ KEY-ROWS 5 + C@ 2 AND 0 S" typing goes on without focus" CHECK
 TRUE T-FOCUS !
 TYPING-CLEAR S" 7" TYPE-TEXT FRAMES @ TYPE-FROM ! KEYS-UP TYPE-NOW KEYS-UP TYPE-NOW KEYS-UP TYPE-NOW KEYS-UP TYPE-NOW
 TYPE-STEP @ 0 S" no picture ran: the typing stands" CHECK ;

\ ---- Files and the run of a disc, a tape, a snapshot
VARIABLE ZIP
: ZIP-NEW ( -- ) S" cpc-test.zip" ZIP-CREATE THROW ZIP ! ;
: ZIP+ ( c-addr u name-addr name-u -- ) ZIP @ ZIP-ADD THROW ;
: ZIP-DONE ( -- ) ZIP @ ZIP-CLOSE THROW ;
: TRY-PLAY ( polls c-addr u -- error ) ROT SCRIPT ['] CPC-PLAY CATCH DUP IF NIP NIP THEN ;
CREATE CDT 400000 ALLOT VARIABLE CDT#
: CDT, ( byte -- ) CDT CDT# @ + C! 1 CDT# +! ;
: CDT2, ( n -- ) DUP 255 AND CDT, 8 RSHIFT CDT, ;
: EDGE ( i -- t ) CELLS EDGES + @ ;
: PULSE-LENGTH ( i -- n ) \ from edge i to the next, in T-states of 3.5 MHz
 DUP 1+ EDGE# @ < IF DUP 1+ EDGE SWAP EDGE - 7 8 */ 65535 MIN ELSE DROP 3500 THEN ;
: EDGES>CDT ( -- )
 0 CDT# ! S\" ZXTape!\x1A\x01\x14" 0 ?DO DUP I + C@ CDT, LOOP DROP
 EDGE# @ 0 ?DO $13 CDT, EDGE# @ I - 255 MIN DUP CDT, 0 ?DO J I + PULSE-LENGTH CDT2, LOOP 255 +LOOP ;
VARIABLE SAVE-TIME
CREATE SNAP SNA-MOST ALLOT VARIABLE SNAP#
: TEST-FILES ( -- )
 \ a program saved on a disc by AMSDOS, then the disc run by play.fs
 $C1 DISC-MAKE INSERTED CPC-6128 MACHINE-START TYPING-CLEAR 200 PICTURES S\" 10 print 67-25\rsave\"disc\"\r" 300 TYPE-NOW-RUN
 DRIVE>DSK 0 DISC-EJECT DSK DSK# @ S" cpc-test.dsk" WRITE-BYTES
 500 S" cpc-test.dsk" TRY-PLAY 0 S" .dsk" CHECK LOADED-KIND @ 2 S" .dsk: a disc" CHECK FOUND$ S" DISC" COMPARE 0 S" DISC found" CHECK
 S" 42" ON-SCREEN? TRUE S" .dsk: run-quoteDISC typed, loaded and run" CHECK PICTURES-RUN @ 500 S" 500 pictures" CHECK
 \ a 464 saves a program on tape; play.fs runs the tape on a 6128 with |tape
 CPC-464 MACHINE-START TYPING-CLEAR 150 PICTURES S\" 10 print 67-25\rsave\"t\"\r" 150 TYPE-NOW-RUN
 TAPE-RECORD S"  " 6 TYPE-NOW-RUN 0 BEGIN FRAME 1+ DUP 3000 = MOTOR @ 0= OR UNTIL SAVE-TIME ! FALSE TAPE-RECORDING !
 EDGES>CDT CDT CDT# @ S" cpc-test.cdt" WRITE-BYTES CPC-6128
 SAVE-TIME @ 600 + S" cpc-test.cdt" TRY-PLAY 0 S" .cdt" CHECK LOADED-KIND @ 0 S" .cdt: a tape" CHECK
 MODEL @ 2 S" .cdt on the 6128" CHECK S" 42" ON-SCREEN? TRUE S" .cdt: |tape and run-quote typed, loaded and run" CHECK
 \ a snapshot
 CPC-6128 MACHINE-START 200 PICTURES S\" print 67-25\r" 80 TYPE-NOW-RUN SNAP SNA-SAVE SNAP# ! SNAP SNAP# @ S" cpc-test.sna" WRITE-BYTES
 CPC-464 50 S" cpc-test.sna" TRY-PLAY 0 S" .sna" CHECK LOADED-KIND @ 1 S" .sna: a snapshot" CHECK MODEL @ 2 S" .sna: its 6128" CHECK
 TYPED# @ 0 S" .sna: nothing typed" CHECK S" 42" ON-SCREEN? TRUE S" .sna: the screen as it was" CHECK CPC-6128
 \ a .zip with a disc
 ZIP-NEW S" notes" S" notes.txt" ZIP+ DSK DSK# @ S" games/GAME.DSK" ZIP+ ZIP-DONE
 500 S" cpc-test.zip" TRY-PLAY 0 S" .zip" CHECK LOADED-KIND @ 2 S" .zip: the disc in it" CHECK
 S" 42" ON-SCREEN? TRUE S" .zip: run" CHECK
 ZIP-NEW DSK DSK# @ S" a.dsk" ZIP+ CDT CDT# @ S" b.cdt" ZIP+ ZIP-DONE 10 S" cpc-test.zip" TRY-PLAY NOT-ONE-MEDIUM S" zip with two" CHECK
 S" text" S" cpc-test.txt" WRITE-BYTES 10 S" cpc-test.txt" TRY-PLAY NOT-MEDIA S" other file" CHECK
 CDT 9 S" cpc-test.cdt" WRITE-BYTES 10 S" cpc-test.cdt" TRY-PLAY BAD-TAPE S" a broken tape" CHECK
 S" cpc-test.txt" DELETE-FILE THROW S" cpc-test.zip" DELETE-FILE THROW ;

\ ---- Running: time, sound, the keys of the player, the end
19968 CONSTANT PICTURE-TIME \ us
: TONE ( -- ) \ a tone on channel A, by the registers of the AY
 MACHINE-START 200 0 CYCLES @ AY-STORE 0 1 CYCLES @ AY-STORE $3E 7 CYCLES @ AY-STORE 15 8 CYCLES @ AY-STORE TYPING-CLEAR ;
: GO ( polls -- ) SCRIPT TONE PLAY-RUN ;
: TEST-SOUND ( -- )
 CPC-6128 500 GO PICTURES-RUN @ 500 S" pictures" CHECK USED 500 PICTURE-TIME * 15000 S" time of a real CPC" NEAR
 SOUND-GAPS @ 0 S" no gap" CHECK SOUND-LOST @ 0 S" nothing lost" CHECK D-LOW @ 1000 > TRUE S" never near empty" CHECK
 D-HIGH @ 4000 < TRUE S" never too much" CHECK D-OPENS @ 1 S" opened" CHECK D-OPEN @ FALSE S" closed" CHECK
 D-IN @ 500 PICTURE-TIME 48 * 1000 */ 2400 + 3 S" frames sent: 958.464 a picture" NEAR D-LOUD @ TRUE S" the tone was sent" CHECK
 T-OPENS @ 1 S" window opened" CHECK T-SHUTS @ 1 S" window closed" CHECK T-SHOWS @ 501 S" every picture shown" CHECK
 500 SCRIPT 47900 T-RATE ! TONE PLAY-RUN USED 500 PICTURE-TIME * 48000 47900 */ 15000 S" the sound sets the speed" NEAR
 SOUND-GAPS @ 0 S" slow device: no gap" CHECK
 500 SCRIPT 48100 T-RATE ! TONE PLAY-RUN USED 500 PICTURE-TIME * 48000 48100 */ 15000 S" fast device" NEAR
 SOUND-GAPS @ 0 S" fast device: no gap" CHECK
 CPC-464 500 GO USED 500 PICTURE-TIME * 15000 S" 464: time" NEAR SOUND-GAPS @ 0 S" 464: no gap" CHECK CPC-6128
 100 SCRIPT 200000 T-ASLEEP ! TONE PLAY-RUN PICTURES-RUN @ 100 S" a device that starts late" CHECK SOUND-LOST @ 0 S" late: nothing lost" CHECK
 100 SCRIPT 50000000 T-ASLEEP ! TONE PLAY-RUN PICTURES-RUN @ 100 S" a device that does not start" CHECK
 USED 100 40000 3000 + * 150000 S" waits two pictures at most" NEAR
 100 SCRIPT FALSE TO SOUND-ON TONE PLAY-RUN D-OPENS @ 0 S" silent" CHECK USED 100 PICTURE-TIME * 5000 S" silent: the clock" NEAR
 100 SCRIPT 30000 T-STEP ! FALSE TO SOUND-ON TONE PLAY-RUN PICTURES-RUN @ 100 S" slow computer: all pictures" CHECK
 USED 101 30000 * 3000 S" slow computer: no waiting" NEAR T-SHOWS @ 30 60 WITHIN TRUE S" slow computer: a third or more shown" CHECK
 100 SCRIPT 30000 T-STEP ! TONE PLAY-RUN PICTURES-RUN @ 100 S" slow computer with sound: all pictures" CHECK
 USED 101 30000 * 100000 S" slow computer with sound: hardly any waiting" NEAR
 T-SHOWS @ 101 < TRUE S" slow computer with sound: pictures left out" CHECK
 100 SCRIPT 50000000 T-ASLEEP ! -1000000 T-JUMP ! 30 T-JUMP-AT ! TONE PLAY-RUN
 USED 100 40000 3000 + * 1000000 - 150000 S" a clock set back does not make the waits longer" NEAR
 100 SCRIPT -524 D-ERROR ! TONE ['] PLAY-RUN CATCH 0 S" no sound device" CHECK PICTURES-RUN @ 100 S" no sound device: it runs" CHECK
 SOUND-ERROR @ -524 S" no sound device: why" CHECK USED 100 PICTURE-TIME * 5000 S" no sound device: the clock" NEAR
 100 SCRIPT 1 D-STUCK ! TONE ['] PLAY-RUN CATCH -528 S" sound does not close" CHECK T-SHUTS @ 1 S" the window closes all the same" CHECK
 100 SCRIPT TONE ['] PLAY-RUN CATCH 0 S" the next run closes it" CHECK SOUND-ERROR @ 0 S" and opens its own" CHECK
 D-OPEN @ FALSE S" closed at last" CHECK ;
: TEST-BUTTONS ( -- )
 200 SCRIPT STOP-KEY 50 EVENT STOP-KEY 100 EVENT TONE PLAY-RUN PICTURES-RUN @ 150 S" no pictures while stopped" CHECK
 SOUND-GAPS @ 0 S" a stop is no gap" CHECK STOPPED @ FALSE S" going on" CHECK
 100 SCRIPT FAST-KEY 20 EVENT FAST-KEY 40 EVENT TONE PLAY-RUN PICTURES-RUN @ 80 20 8 * + S" fast: 8 pictures a round" CHECK
 SOUND-GAPS @ 0 S" fast is no gap" CHECK FAST @ FALSE S" fast off" CHECK
 D-IN @ 80 PICTURE-TIME 48 * 1000 */ 2400 + 2400 958 - + 10 S" no sound while fast: one refill after it" NEAR
 100 SCRIPT 30 T-STEP ! FALSE TO SOUND-ON FAST-KEY 1 EVENT TONE PLAY-RUN USED 101 30 * 1000 S" fast: no waiting" NEAR
 T-SHOWS @ 101 S" fast: one picture a round" CHECK
 \ F5 at poll 300, before which a program was typed: power on again
 400 SCRIPT POWER-KEY 300 EVENT MACHINE-START TYPING-CLEAR S\" print 67-25\r" TYPE-TEXT 200 TYPE-FROM !
 PLAY-RUN S" 42" ON-SCREEN? FALSE S" F5: power on again" CHECK FRAMES @ 101 S" F5: from picture 0" CHECK
 S" Ready" ON-SCREEN? TRUE S" F5: Ready" CHECK
 \ F6: the next file of the command line, nothing typed
 $C1 DISC-MAKE 0 S" GAME    BIN" 0 ENTRY! DSK DSK# @ S" cpc-test.dsk" WRITE-BYTES 0 FILES# !
 S" cpc-test.sna" FILE+ S" nothing.dsk" FILE+ S" cpc-test.dsk" FILE+
 100 SCRIPT NEXT-KEY 20 EVENT NEXT-KEY 40 EVENT MACHINE-START 0 LOAD-NOW TYPING-CLEAR PLAY-RUN
 FILE-NOW @ 2 S" F6 twice: the third file (the second is not there)" CHECK LOADED-KIND @ 2 S" F6: the disc" CHECK
 0 DISC? TRUE S" F6: in drive A" CHECK TYPED# @ 0 S" F6: nothing typed" CHECK DEPTH 0 S" F6: the stack" CHECK
 100 SCRIPT NEXT-KEY 20 EVENT PLAY-RUN FILE-NOW @ 0 S" F6: round to the first" CHECK LOADED-KIND @ 1 S" F6: the snapshot" CHECK
 0 FILES# ! 0 DISC-EJECT ;
: TEST-END ( -- )
 100 SCRIPT 10 T-CLOSE-AT ! TONE PLAY-RUN PICTURES-RUN @ 9 S" close button" CHECK T-SHUTS @ 1 S" close button closes" CHECK
 100 SCRIPT -77 T-ERROR ! TONE ['] PLAY-RUN CATCH -77 S" error" CHECK T-SHUTS @ 1 S" closed after an error" CHECK
 D-OPEN @ FALSE S" sound closed after an error" CHECK ;

\ ---- The command line
: NO-ARGS ( -- ) 0 T-ARGC ! 0 T-ARG# ! ; : ARG+ ( c-addr u -- ) T-ARGV T-ARGC @ 2* CELLS + 2! 1 T-ARGC +! ;
: COMMAND-TRY ( polls -- error ) SCRIPT ['] COMMAND-PLAY CATCH ;
: TEST-COMMAND ( -- )
 NO-ARGS 10 COMMAND-TRY 0 S" nothing: BASIC" CHECK MODEL @ 2 S" nothing: 6128" CHECK CRTC-KIND @ 1 S" CRTC type 1" CHECK
 NO-ARGS S" --464" ARG+ 10 COMMAND-TRY 0 S" --464" CHECK MODEL @ 0 S" --464: 464" CHECK
 NO-ARGS S" --664" ARG+ S" --crtc" ARG+ S" 0" ARG+ 10 COMMAND-TRY 0 S" --664 --crtc 0" CHECK MODEL @ 1 S" --664: 664" CHECK
 CRTC-KIND @ 0 S" --crtc 0" CHECK
 NO-ARGS S" --6128" ARG+ S" --crtc" ARG+ S" 1" ARG+ 10 COMMAND-TRY 0 S" --6128 --crtc 1" CHECK MODEL @ 2 S" --6128" CHECK
 CRTC-KIND @ 1 S" --crtc 1" CHECK
 NO-ARGS S" --464" ARG+ 10 COMMAND-TRY DROP NO-ARGS 10 COMMAND-TRY DROP MODEL @ 2 S" the choice does not stay" CHECK
 NO-ARGS S" cpc-test.dsk" ARG+ 10 COMMAND-TRY 0 S" FILE" CHECK TYPED# @ 9 S" FILE: run-quoteGAME typed" CHECK
 NO-ARGS S" --no-run" ARG+ S" cpc-test.dsk" ARG+ 10 COMMAND-TRY 0 S" --no-run FILE" CHECK TYPED# @ 0 S" --no-run: nothing typed" CHECK
 NO-ARGS S" cpc-test.dsk" ARG+ S" cpc-test.sna" ARG+ 10 COMMAND-TRY 0 S" two files" CHECK FILES# @ 2 S" two files kept" CHECK
 LOADED-KIND @ 2 S" the first goes in" CHECK
 NO-ARGS S" --464" ARG+ S" --6128" ARG+ 10 COMMAND-TRY BAD-SETTING S" two machines" CHECK
 NO-ARGS S" --crtc" ARG+ S" 2" ARG+ 10 COMMAND-TRY BAD-SETTING S" --crtc 2" CHECK
 NO-ARGS S" --crtc" ARG+ 10 COMMAND-TRY BAD-SETTING S" --crtc without a type" CHECK
 NO-ARGS S" --crtc" ARG+ S" 0" ARG+ S" --crtc" ARG+ S" 0" ARG+ 10 COMMAND-TRY BAD-SETTING S" --crtc twice" CHECK
 NO-ARGS S" --pal" ARG+ 10 COMMAND-TRY BAD-SETTING S" an unknown option" CHECK
 NO-ARGS S" missing.dsk" ARG+ 10 COMMAND-TRY DUP -1024 -511 WITHIN TRUE S" a file that is not there" CHECK DROP
 1 CRTC-TYPE ! CPC-6128
 S" cpc-test.dsk" DELETE-FILE THROW S" cpc-test.cdt" DELETE-FILE THROW S" cpc-test.sna" DELETE-FILE THROW ;
TEST-KEYS TEST-PADS TEST-DIRECTORY TEST-TYPING TEST-FILES TEST-SOUND TEST-BUTTONS TEST-END TEST-COMMAND
DEPTH 0 S" stack" CHECK
CHECKS @ . .( checks, ) FAILURES @ . .( failures) CR
:NONAME FAILURES @ IF -4599 THROW THEN ; EXECUTE
BYE
