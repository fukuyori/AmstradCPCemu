\ Playing the Amstrad CPC in a window with sound. From the command line:
\ sigma emu/cpc/play.fs [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] [FILE ...]
\ FILE: .dsk, .cdt, .sna, or a .zip with one of them. The first goes in (a disc into drive A, a tape into the
\ recorder, a snapshot into the machine); F6 takes the next. Without --no-run, the command that loads a disc or a
\ tape is typed after power on. INCLUDE emu/cpc/play.fs only loads the words: ALSO CPC S" game.dsk" CPC-PLAY
[UNDEFINED] CPC [IF] INCLUDE emu/cpc/cpc.fs [THEN]
REQUIRE-GRAPHICS REQUIRE-EXTENSION REQUIRE-AUDIO
BASE @ DECIMAL
ALSO AUDIO ALSO EXTENSION ALSO GRAPHICS ALSO Z80 ALSO CPC DEFINITIONS
-4660 CONSTANT BAD-SETTING

\ ---- The host. The tests replace these words by a scripted clock, keyboard, window, gamepads and sound device.
DEFER HOST-NOW ( -- us ) DEFER HOST-WAIT ( ms -- ) DEFER HOST-KEY ( -- key | -1 )
DEFER HOST-HELD? ( key -- flag ) DEFER HOST-SCAN? ( scancode -- flag )
DEFER HOST-SCANS? ( -- flag ) \ keys can be read where they are (a window), not only as characters (a terminal)
DEFER HOST-FOCUS? ( -- flag ) DEFER HOST-CLOSES ( -- n )
DEFER HOST-OPEN ( -- ) DEFER HOST-SHOW ( -- ) DEFER HOST-CLOSE ( -- )
DEFER HOST-PADS ( -- n ) \ reads the gamepads: how many
DEFER HOST-PAD ( n -- x y hat buttons standard? ) \ x and y -32768..32767
DEFER HOST-SOUND-OPEN ( -- ) DEFER HOST-SOUND-CLOSE ( -- )
DEFER HOST-SOUND-WRITE ( c-addr frames -- written ) DEFER HOST-SOUND-QUEUED ( -- frames )

\ ---- The picture: PICTURE (768 x 272) with each line twice, in the colours of HW-RGB.
768 CONSTANT SHOWN-W 544 CONSTANT SHOWN-H
CREATE SHOWN SHOWN-W SHOWN-H * ALLOT
CREATE HW-PALETTE 256 CELLS ALLOT HW-PALETTE 256 CELLS ERASE
:NONAME 32 0 DO I HW-RGB HW-PALETTE I CELLS + ! LOOP ; EXECUTE
: DOUBLE-LINES ( -- ) PICTURE-H 0 DO PICTURE I PICTURE-W * + SHOWN I 2* SHOWN-W * + 2DUP SHOWN-W MOVE SHOWN-W + SHOWN-W MOVE LOOP ;
: DRAW-PICTURE ( -- ) DOUBLE-LINES SHOWN SHOWN-W SHOWN-H HW-PALETTE 0 0 -1 GFX-INDEXED ;

\ ---- The real host
VARIABLE OLD-TARGET VARIABLE WINDOW? \ a picture in a terminal has no focus to lose
: REAL-NOW ( -- us ) UTIME DROP ;
: REAL-OPEN ( -- )
 GFX-TARGET@ OLD-TARGET ! SCREEN DRAW-TO SHOWN-W SHOWN-H GFX-INIT SHOWN-W SHOWN-H WINDOW-SIZE
 0 WINDOW-FIT FALSE WINDOW-SMOOTH TRUE WINDOW-KEEP-OPEN ;
: REAL-SHOW ( -- ) DRAW-PICTURE SHOW WINDOW-OPEN? WINDOW? ! ;
: REAL-FOCUS? ( -- flag ) WINDOW? @ 0= WINDOW-FOCUSED? OR ;
: REAL-CLOSE ( -- ) FALSE WINDOW-KEEP-OPEN WINDOW-CLOSE FALSE WINDOW? ! OLD-TARGET @ DRAW-TO ;
VARIABLE PADS-GONE \ no way to read gamepads here: do not try again
: REAL-PADS ( -- n ) PADS-GONE @ IF 0 EXIT THEN GAMEPAD-POLL DUP 0< IF DROP 0 TRUE PADS-GONE ! THEN ;
: REAL-PAD { n -- x y hat buttons standard? }
 0 n GAMEPAD-AXIS 1 n GAMEPAD-AXIS 0 n GAMEPAD-HAT n GAMEPAD-BUTTONS n GAMEPAD-MAPPED? ;
VARIABLE PCM
: REAL-SOUND-OPEN ( -- ) 48000 2 8192 PCM-OPEN THROW PCM ! ;
: REAL-SOUND-WRITE ( c-addr frames -- written ) PCM @ PCM-WRITE THROW ;
: REAL-SOUND-QUEUED ( -- frames ) PCM @ PCM-QUEUED THROW ;
: REAL-SOUND-CLOSE ( -- ) PCM @ IF PCM @ PCM-CLOSE THROW 0 PCM ! THEN ; \ kept for another try when it fails
: REAL-SCANS? ( -- flag ) WINDOW? @ ;
: HOST-REAL ( -- )
 ['] REAL-NOW IS HOST-NOW ['] MS IS HOST-WAIT ['] INKEY IS HOST-KEY ['] KEY-HELD? IS HOST-HELD? ['] SCAN-HELD? IS HOST-SCAN? ['] REAL-SCANS? IS HOST-SCANS?
 ['] REAL-FOCUS? IS HOST-FOCUS? ['] WINDOW-CLOSES IS HOST-CLOSES
 ['] REAL-OPEN IS HOST-OPEN ['] REAL-SHOW IS HOST-SHOW ['] REAL-CLOSE IS HOST-CLOSE
 ['] REAL-PADS IS HOST-PADS ['] REAL-PAD IS HOST-PAD
 ['] REAL-SOUND-OPEN IS HOST-SOUND-OPEN ['] REAL-SOUND-CLOSE IS HOST-SOUND-CLOSE
 ['] REAL-SOUND-WRITE IS HOST-SOUND-WRITE ['] REAL-SOUND-QUEUED IS HOST-SOUND-QUEUED ;
HOST-REAL

\ ---- Keys of the player
27 CONSTANT QUIT-KEY K-F2 CONSTANT STOP-KEY K-F5 CONSTANT POWER-KEY K-F6 CONSTANT NEXT-KEY K-F9 CONSTANT FAST-KEY
: HELD? ( key -- flag ) \ a letter counts with and without Shift
 DUP 0= IF EXIT THEN DUP HOST-HELD? IF DROP TRUE EXIT THEN
 DUP 32 OR [CHAR] a [CHAR] z 1+ WITHIN OVER 128 < AND IF 32 XOR HOST-HELD? ELSE DROP FALSE THEN ;

\ ---- The keyboard of the CPC. A key is row * 8 + bit of KEY-ROWS (row 9: joystick 0 and DEL). Each key of the
\ PC: its scancode (where it is, read in a window), its character (read in a terminal; 0 none) and the key of the
\ CPC. The PC keys are where the keys of the CPC are on a Japanese keyboard; see the docs for the whole table.
CREATE KEYMAP 100 3 * CELLS ALLOT VARIABLE KEYMAP#
: KEY, ( scancode char key -- ) KEYMAP KEYMAP# @ 3 * CELLS + >R R@ 2 CELLS + ! R@ CELL+ ! R> ! 1 KEYMAP# +! ;
: KEY-AT ( row bit -- key ) SWAP 8 * + ;
: SC-OF ( char -- scancode ) \ of a letter or digit
 DUP [CHAR] A [CHAR] Z 1+ WITHIN IF [CHAR] A - SC-A + EXIT THEN
 DUP [CHAR] 1 [CHAR] 9 1+ WITHIN IF [CHAR] 1 - SC-1 + EXIT THEN DROP SC-0 ;
: ROW, ( row c-addr u -- ) \ the letters and digits of a row from bit 0; ~ for another key
 0 ?DO OVER I KEY-AT OVER I + C@ DUP [CHAR] ~ = IF 2DROP ELSE
  DUP SC-OF SWAP DUP [CHAR] A [CHAR] Z 1+ WITHIN 32 AND OR ROT KEY, THEN LOOP 2DROP ;
:NONAME
 3 S" ~~~P" ROW, 4 S" 09OILKM" ROW, 5 S" 87UYHJN" ROW, 6 S" 65RTGFBV" ROW, 7 S" 43EWSDCX" ROW, 8 S" 12~Q~A~Z" ROW,
 SC-UP K-UP 0 0 KEY-AT KEY, SC-RIGHT K-RIGHT 0 1 KEY-AT KEY, SC-DOWN K-DOWN 0 2 KEY-AT KEY, SC-LEFT K-LEFT 1 0 KEY-AT KEY,
 SC-RALT 0 0 6 KEY-AT KEY, SC-INTERNATIONAL4 0 0 6 KEY-AT KEY, SC-LANG1 0 0 6 KEY-AT KEY, \ ENTER: right Alt, henkan, kana
 SC-LALT 0 1 1 KEY-AT KEY, SC-INTERNATIONAL5 0 1 1 KEY-AT KEY, SC-LANG2 0 1 1 KEY-AT KEY, \ COPY: left Alt, muhenkan, eisu
 SC-INTERNATIONAL3 0 2 0 KEY-AT KEY, SC-DELETE K-DELETE 2 0 KEY-AT KEY, \ CLR: yen, Delete
 SC-RIGHTBRACKET [CHAR] [ 2 1 KEY-AT KEY, SC-RETURN 13 2 2 KEY-AT KEY,
 SC-BACKSLASH [CHAR] ] 2 3 KEY-AT KEY, SC-NONUSHASH 0 2 3 KEY-AT KEY,
 SC-LSHIFT 0 2 5 KEY-AT KEY, SC-RSHIFT 0 2 5 KEY-AT KEY, SC-INTERNATIONAL1 [CHAR] \ 2 6 KEY-AT KEY,
 SC-LCTRL 0 2 7 KEY-AT KEY, SC-RCTRL 0 2 7 KEY-AT KEY,
 SC-EQUALS [CHAR] ^ 3 0 KEY-AT KEY, SC-MINUS [CHAR] - 3 1 KEY-AT KEY, SC-LEFTBRACKET [CHAR] @ 3 2 KEY-AT KEY,
 SC-APOSTROPHE [CHAR] ; 3 4 KEY-AT KEY, SC-SEMICOLON [CHAR] : 3 5 KEY-AT KEY, \ by place: ; and : change over
 SC-SLASH [CHAR] / 3 6 KEY-AT KEY, SC-PERIOD [CHAR] . 3 7 KEY-AT KEY, SC-COMMA [CHAR] , 4 7 KEY-AT KEY,
 SC-SPACE 32 5 7 KEY-AT KEY, SC-GRAVE 0 8 2 KEY-AT KEY, SC-F1 K-F1 8 2 KEY-AT KEY, \ ESC: hankaku/zenkaku, F1
 SC-TAB 9 8 4 KEY-AT KEY, SC-CAPSLOCK 0 8 6 KEY-AT KEY, SC-BACKSPACE K-BACKSPACE 9 7 KEY-AT KEY,
 \ joystick 0 on the keypad: 8 2 4 6 (7 9 1 3 both ways), 0 and Enter fire 1, . fire 2
 SC-KP-8 0 9 0 KEY-AT KEY, SC-KP-2 0 9 1 KEY-AT KEY, SC-KP-4 0 9 2 KEY-AT KEY, SC-KP-6 0 9 3 KEY-AT KEY,
 SC-KP-7 0 9 0 KEY-AT KEY, SC-KP-7 0 9 2 KEY-AT KEY, SC-KP-9 0 9 0 KEY-AT KEY, SC-KP-9 0 9 3 KEY-AT KEY,
 SC-KP-1 0 9 1 KEY-AT KEY, SC-KP-1 0 9 2 KEY-AT KEY, SC-KP-3 0 9 1 KEY-AT KEY, SC-KP-3 0 9 3 KEY-AT KEY,
 SC-KP-0 0 9 5 KEY-AT KEY, SC-KP-ENTER 0 9 5 KEY-AT KEY, SC-KP-PERIOD 0 9 4 KEY-AT KEY,
 ; EXECUTE
: PRESS-KEY ( key -- ) 8 /MOD KEY-ROWS + DUP C@ ROT 1 SWAP LSHIFT INVERT AND SWAP C! ;
: CPC-KEYS ( -- ) \ into KEY-ROWS
 HOST-SCANS? { scans }
 KEYMAP# @ 0 ?DO KEYMAP I 3 * CELLS + DUP scans IF @ HOST-SCAN? ELSE CELL+ @ HELD? THEN
  IF 2 CELLS + @ PRESS-KEY ELSE DROP THEN LOOP ;

\ ---- The joysticks. A mask: bit 0 up, 1 down, 2 left, 3 right, 4 fire 2, 5 fire 1, as the bits of row 9
\ (joystick 0: the first gamepad) and of row 6 (joystick 1: the second; the keys 6 5 R T G F).
\ Gamepads of the standard layout: fire 1 is the lower or the left button (south, west), fire 2 the right or the
\ upper one (east, north); others: fire 1 is 0 or 3, fire 2 1 or 2.
CREATE AXES-SEEN 4 ALLOT \ an unknown pad gives -32768 until it is touched
: AXIS ( value axis pad standard? -- value )
 IF 2DROP EXIT THEN 2* + AXES-SEEN + OVER -32768 <> IF 1 OVER C! THEN C@ 0= IF DROP 0 THEN ;
: PAD-BITS { pad | x y hat bits standard -- mask }
 pad HOST-PAD TO standard TO bits TO hat TO y TO x
 x 0 pad standard AXIS TO x y 1 pad standard AXIS TO y
 standard IF bits 5 AND 0<> 32 AND bits 10 AND 0<> 16 AND OR bits 11 RSHIFT 15 AND OR
 ELSE bits 9 AND 0<> 32 AND bits 6 AND 0<> 16 AND OR THEN
 y -16384 < hat 1 AND OR IF 1 OR THEN y 16384 > hat 4 AND OR IF 2 OR THEN
 x -16384 < hat 8 AND OR IF 4 OR THEN x 16384 > hat 2 AND OR IF 8 OR THEN ;
: NO-OPPOSITES ( mask -- mask ) \ a real stick cannot be pushed both ways, and some games fail then
 DUP 3 AND 3 = IF 3 INVERT AND THEN DUP 12 AND 12 = IF 12 INVERT AND THEN ;
: STICK ( mask row -- ) KEY-ROWS + DUP C@ ROT NO-OPPOSITES 63 AND INVERT AND SWAP C! ;
: PADS-READ ( -- ) HOST-PADS { pads } pads 0> IF 0 PAD-BITS 9 STICK THEN pads 1 > IF 1 PAD-BITS 6 STICK THEN ;

\ ---- Typing for the player: a queue of keys (with 256 for SHIFT, -1 a wait of 25 pictures), each held for 3
\ pictures and let go for 3, from TYPE-FROM pictures after power on.
CREATE TYPED 256 CELLS ALLOT VARIABLE TYPED# VARIABLE TYPED-AT VARIABLE TYPE-FROM VARIABLE TYPE-STEP
VARIABLE TYPE-LAST \ the picture of the last TYPE-NOW: the typing moves on only when a picture ran (not while stopped)
CREATE CHAR-KEYS 128 CELLS ALLOT CHAR-KEYS 128 CELLS ERASE
: CHAR-KEY, ( row bit char -- ) >R KEY-AT R> CELLS CHAR-KEYS + ! ;
: SHIFTED, ( row bit char -- ) >R KEY-AT 256 + R> CELLS CHAR-KEYS + ! ;
:NONAME
 26 0 DO KEYMAP# @ 0 DO KEYMAP I 3 * CELLS + DUP @ SC-A J + = IF 2 CELLS + @ CHAR-KEYS [CHAR] a J + CELLS + ! LEAVE ELSE DROP THEN LOOP LOOP
 10 0 DO KEYMAP# @ 0 DO KEYMAP I 3 * CELLS + DUP CELL+ @ [CHAR] 0 J + = IF 2 CELLS + @ CHAR-KEYS [CHAR] 0 J + CELLS + ! LEAVE ELSE DROP THEN LOOP LOOP
 5 7 BL CHAR-KEY, 2 2 13 CHAR-KEY, 3 7 [CHAR] . CHAR-KEY, 3 1 [CHAR] - CHAR-KEY,
 4 7 [CHAR] , CHAR-KEY, 3 5 [CHAR] : CHAR-KEY, 3 4 [CHAR] ; CHAR-KEY, 3 6 [CHAR] / CHAR-KEY,
 8 1 [CHAR] " SHIFTED, 3 2 [CHAR] | SHIFTED, 3 1 [CHAR] = SHIFTED, 3 4 [CHAR] + SHIFTED, 3 5 [CHAR] * SHIFTED,
 5 0 [CHAR] ( SHIFTED, 4 1 [CHAR] ) SHIFTED, ; EXECUTE
: TYPE-KEY ( key -- ) TYPED# @ 256 < IF TYPED TYPED# @ CELLS + ! 1 TYPED# +! ELSE DROP THEN ;
: TYPE-TEXT ( c-addr u -- ) \ letters in either case, digits, space, CR, . , : ; / - " | = + * ( ); others left out
 0 ?DO DUP I + C@ 32 OR DUP [CHAR] a [CHAR] z 1+ WITHIN 0= IF DROP DUP I + C@ THEN 127 AND
  DUP 13 = OVER BL < 0= OR IF CELLS CHAR-KEYS + @ ?DUP IF TYPE-KEY THEN ELSE DROP THEN LOOP DROP ;
: TYPING-CLEAR ( -- ) 0 TYPED# ! 0 TYPED-AT ! 0 TYPE-STEP ! -1 TYPE-LAST ! ;
: TYPE-STEP+ ( -- ) \ a picture later
 TYPED TYPED-AT @ CELLS + @ -1 = IF 25 ELSE 6 THEN 1 TYPE-STEP +! TYPE-STEP @ = IF 0 TYPE-STEP ! 1 TYPED-AT +! THEN ;
: TYPE-NOW ( -- ) \ before each picture, after the keys of the PC
 TYPED-AT @ TYPED# @ < 0= FRAMES @ TYPE-FROM @ < OR IF EXIT THEN
 TYPE-LAST @ FRAMES @ <> IF TYPE-LAST @ 0< 0= IF TYPE-STEP+ THEN FRAMES @ TYPE-LAST !
  TYPED-AT @ TYPED# @ < 0= IF EXIT THEN THEN
 TYPED TYPED-AT @ CELLS + @ DUP -1 = IF DROP EXIT THEN
 TYPE-STEP @ 3 < IF DUP 256 AND IF 2 5 KEY-AT PRESS-KEY THEN 255 AND PRESS-KEY ELSE DROP THEN ;

\ ---- What to type for a disc or a tape. A disc: the first file of user 0 with the type BAS, BIN or none (DISC
\ first), in the directory (sectors $C1-$C4 of track 0 for the DATA format, $41-$44 of track 2 for the others):
\ run"NAME; none, on a disc of the SYSTEM format: |cpm; else cat. A tape: run" and a key after it; on the 664
\ and the 6128 first |tape.
CREATE FOUND 8 ALLOT VARIABLE FOUND# VARIABLE DISC-FILES
: NAME-OK? ( entry -- flag ) \ letters and digits only, and a type that runs
 DUP 9 + C@ 127 AND OVER 10 + C@ 127 AND 8 LSHIFT OR OVER 11 + C@ 127 AND 16 LSHIFT OR
 DUP $534142 = OVER $4E4942 = OR SWAP $202020 = OR 0= IF DROP FALSE EXIT THEN
 TRUE 8 0 DO OVER 1+ I + C@ 127 AND DUP BL = IF DROP ELSE 32 OR DUP [CHAR] a [CHAR] z 1+ WITHIN
   SWAP [CHAR] 0 [CHAR] 9 1+ WITHIN OR AND THEN LOOP NIP ;
: TAKE-NAME ( entry -- ) 0 FOUND# ! 8 0 DO DUP 1+ I + C@ 127 AND DUP BL <> IF FOUND FOUND# @ + C! 1 FOUND# +! ELSE DROP THEN LOOP DROP ;
: DIRECTORY-SECTOR ( track r -- address | 0 ) \ of drive A, side 0
 SWAP 0 SWAP 0 TRACK-CELL @ ?DUP 0= IF DROP 0 EXIT THEN { r track }
 track @ 0 ?DO track I SECTOR DUP 2 CELLS + @ r = IF 7 CELLS + @ UNLOOP EXIT THEN DROP LOOP 0 ;
: DIRECTORY-AT ( -- track first ) \ by the first sector of track 0
 0 0 0 TRACK-CELL @ ?DUP IF DUP @ IF 0 SECTOR 2 CELLS + @ $C0 AND $C0 = IF 0 $C1 EXIT THEN ELSE DROP THEN THEN 2 $41 ;
: FIND-PROGRAM ( -- flag ) \ into FOUND
 0 FOUND# ! 0 DISC-FILES ! DIRECTORY-AT { track first }
 4 0 DO track first I + DIRECTORY-SECTOR ?DUP IF 16 0 DO DUP I 32 * + DUP C@ 0= IF DUP 12 + C@ 0= IF
   1 DISC-FILES +! DUP NAME-OK? IF FOUND# @ 0= IF DUP TAKE-NAME THEN
    DUP 1+ 8 S" DISC    " COMPARE 0= IF DUP TAKE-NAME THEN THEN THEN THEN DROP LOOP DROP THEN LOOP
 FOUND# @ 0<> ;
: TYPE-DISC ( -- )
 FIND-PROGRAM IF S\" run\"" TYPE-TEXT FOUND FOUND# @ TYPE-TEXT S\" \r" TYPE-TEXT EXIT THEN
 DIRECTORY-AT NIP $41 = DISC-FILES @ 0= AND IF S\" |cpm\r" TYPE-TEXT ELSE S\" cat\r" TYPE-TEXT THEN ;
: TYPE-TAPE ( -- ) MODEL @ IF S\" |tape\r" TYPE-TEXT THEN S\" run\"\r" TYPE-TEXT -1 TYPE-KEY S"  " TYPE-TEXT ;

\ ---- The files of the command line; F6 takes the next
CREATE FILE-NAMES 8 256 * ALLOT CREATE FILE-LENGTHS 8 CELLS ALLOT VARIABLE FILES# VARIABLE FILE-NOW
TRUE VALUE AUTO-RUN
: FILE-NAME ( i -- c-addr u ) DUP 256 * FILE-NAMES + SWAP CELLS FILE-LENGTHS + @ ;
: FILE+ ( c-addr u -- ) FILES# @ 8 < 0= OVER 256 > OR IF BAD-SETTING THROW THEN
 FILES# @ CELLS FILE-LENGTHS + 2DUP ! DROP FILES# @ 256 * FILE-NAMES + SWAP MOVE 1 FILES# +! ;
: FILE-KIND ( i -- kind | -1 ) FILE-NAME MEDIA-KIND ;
VARIABLE LOADED-KIND \ of the last LOAD-NOW: 0 tape, 1 snapshot, 2 disc (in a .zip: of the file in it); -1 none
-1 LOADED-KIND !
: AUTO-TYPE ( -- ) \ after power on, for what was loaded last; nothing for a snapshot, or a disc in a 464
 TYPING-CLEAR AUTO-RUN 0= IF EXIT THEN
 MODEL @ IF 200 ELSE 150 THEN FRAMES @ + TYPE-FROM !
 LOADED-KIND @ 0= IF TYPE-TAPE EXIT THEN LOADED-KIND @ 2 = MODEL @ 0<> AND 0 DISC? AND IF TYPE-DISC THEN ;
: LOAD-NOW ( i -- ) \ the file, and what to type for it
 DUP FILE-NOW ! FILE-NAME 2DUP ['] LOAD-MEDIA CATCH ?DUP IF NIP NIP THROW THEN
 MEDIA-KIND DUP 0< IF DROP ZIP-KIND @ THEN LOADED-KIND ! ;

\ ---- Sound: the samples of each picture, 48000 frames of two a second, to one PCM stream. The stream sets the speed.
TRUE VALUE SOUND-ON           \ FALSE TO SOUND-ON: the next run is silent
VARIABLE SOUND-OPEN?
2400 CONSTANT SOUND-GOAL      \ frames in the stream after each picture: 50 ms
VARIABLE SOUND-GAPS VARIABLE SOUND-LOST \ of the last run: how often the stream was empty; frames that were left out
VARIABLE SOUND-ERROR          \ of the last run: why the stream did not open, or 0
VARIABLE RESUMED              \ after a pause the stream is empty, which is no gap
VARIABLE RAN-DRY              \ the stream was empty after this picture: the machine is behind
CREATE FILLING SOUND-GOAL 4 * ALLOT
: SOUND-PUT ( c-addr n -- ) TUCK HOST-SOUND-WRITE - SOUND-LOST +! ;
: LEVEL ( -- frame ) SAMPLE# @ IF SAMPLES SAMPLE# @ 1- 4 * + L@ ELSE 0 THEN ; \ the last frame
: SOUND-FILL ( frames -- ) \ the level the AY holds, so that there is no click
 0 MAX { n } LEVEL n 0 ?DO DUP FILLING I 4 * + L! LOOP DROP FILLING n SOUND-PUT ;
: SOUND-STOP ( -- ) SOUND-OPEN? @ IF HOST-SOUND-CLOSE FALSE SOUND-OPEN? ! THEN ; \ after an error the next run tries again
: SOUND-START ( -- ) \ without a sound device the machine goes on silent, at the speed of the clock
 SOUND-STOP 0 SOUND-GAPS ! 0 SOUND-LOST ! FALSE RESUMED ! FALSE RAN-DRY ! 0 SOUND-ERROR !
 SOUND-ON IF ['] HOST-SOUND-OPEN CATCH ?DUP IF SOUND-ERROR ! EXIT THEN TRUE SOUND-OPEN? ! SOUND-GOAL SOUND-FILL THEN ;
: SOUND-SEND ( -- ) \ after each picture
 SOUND-OPEN? @ 0= IF EXIT THEN
 HOST-SOUND-QUEUED 0= DUP RAN-DRY ! IF RESUMED @ 0= IF 1 SOUND-GAPS +! THEN SOUND-GOAL SAMPLE# @ - SOUND-FILL THEN
 FALSE RESUMED ! \ an empty stream is filled up to SOUND-GOAL with this picture
 SAMPLES SAMPLE# @ SOUND-PUT ;

\ ---- Time. A picture lasts 79872 T-states of 4 MHz: 19968 us. With sound, the machine waits while the stream
\ holds more than SOUND-GOAL frames, but never more than 40 waits of 1 ms (two pictures); without sound it keeps
\ to the clock. Fast (F9): 8 pictures a round, one shown, no sound and no waiting.
VARIABLE QUITTING VARIABLE STOPPED VARIABLE FAST VARIABLE CLOSES-BEFORE VARIABLE START-US VARIABLE LAST-US VARIABLE SKIPPED
VARIABLE PICTURES-RUN VARIABLE PICTURES-SHOWN VARIABLE TIMES-LATE VARIABLE CLOCK-JUMPS VARIABLE SINCE-START \ of the last run
19968 CONSTANT PICTURE-US
8 CONSTANT FAST-PICTURES
: REBASE ( us -- ) DUP LAST-US ! START-US ! 0 SINCE-START ! ;
: DUE ( -- us ) SINCE-START @ PICTURE-US * START-US @ + ;
: CLOCK ( -- us ) \ the clock of the computer may be set while the machine runs
 HOST-NOW DUP LAST-US @ - 0 1000001 WITHIN IF DUP LAST-US ! EXIT THEN 1 CLOCK-JUMPS +! DUP REBASE ;
: SOUND-PACE ( -- late-us ) \ a stream that ran dry was filled again: no wait then, and behind
 RAN-DRY @ IF PICTURE-US CLOCK REBASE EXIT THEN
 0 BEGIN HOST-SOUND-QUEUED SOUND-GOAL > OVER 40 < AND WHILE 1 HOST-WAIT 1+ REPEAT DROP
 HOST-SOUND-QUEUED SOUND-GOAL 2/ < IF PICTURE-US ELSE 0 THEN CLOCK REBASE ; \ little in the stream: behind
: CLOCK-PACE ( -- late-us )
 1 SINCE-START +! BEGIN CLOCK DUE - DUP -1000 < WHILE DROP 1 HOST-WAIT REPEAT
 DUP 100000 > IF 1 TIMES-LATE +! LAST-US @ REBASE THEN ; \ too slow: the delay is not made up later
: PACE ( -- late-us ) SOUND-OPEN? @ IF SOUND-PACE ELSE CLOCK-PACE THEN ;
: SHOW-PICTURE ( late-us -- ) \ a slow computer shows at least every third picture
 14000 > SKIPPED @ 2 < AND IF 1 SKIPPED +! EXIT THEN 0 SKIPPED ! HOST-SHOW 1 PICTURES-SHOWN +! ;

\ ---- The loop
: KEYS-READ ( -- ) KEYS-UP HOST-FOCUS? IF CPC-KEYS PADS-READ THEN TYPE-NOW ;
: NEXT-FILE ( -- ) \ F6
 FILES# @ 0= IF EXIT THEN FILE-NOW @ 1+ FILES# @ MOD DUP FILE-NOW ! ['] LOAD-NOW CATCH IF DROP THEN ; \ nothing typed: the program runs
: POWER ( -- ) MACHINE-START AUTO-TYPE ; \ F5: the disc and the tape stay in, the tape rewound
: POLL { | to-power to-stop to-next to-fast -- }
 BEGIN HOST-KEY DUP -1 <> WHILE
  DUP QUIT-KEY = IF TRUE QUITTING ! THEN DUP POWER-KEY = IF TRUE TO to-power THEN
  DUP STOP-KEY = IF TRUE TO to-stop THEN DUP NEXT-KEY = IF TRUE TO to-next THEN
  FAST-KEY = IF TRUE TO to-fast THEN
 REPEAT DROP
 HOST-CLOSES CLOSES-BEFORE @ <> IF TRUE QUITTING ! THEN
 to-stop IF STOPPED @ 0= STOPPED ! TRUE RESUMED ! THEN
 to-fast IF FAST @ 0= FAST ! TRUE RESUMED ! THEN
 to-power IF POWER THEN to-next IF NEXT-FILE THEN KEYS-READ ;
: RUN-FAST ( -- ) FAST-PICTURES 0 DO FRAME 1 PICTURES-RUN +! I FAST-PICTURES 1- < IF KEYS-READ THEN LOOP
 HOST-SHOW 1 PICTURES-SHOWN +! HOST-NOW REBASE ;
: MACHINE-LOOP ( -- )
 HOST-OPEN HOST-SHOW HOST-CLOSES CLOSES-BEFORE ! SOUND-START HOST-NOW REBASE
 BEGIN POLL QUITTING @ 0= WHILE
  STOPPED @ IF 20 HOST-WAIT HOST-SHOW HOST-NOW REBASE
  ELSE FAST @ IF RUN-FAST ELSE FRAME 1 PICTURES-RUN +! SOUND-SEND PACE SHOW-PICTURE THEN THEN
 REPEAT ;
: AFTER ( error xt -- error ) CATCH OVER IF DROP ELSE NIP THEN ; \ the first error counts
: PLAY-RUN ( -- ) \ until Esc or the close button; the machine keeps its state
 FALSE QUITTING ! FALSE STOPPED ! FALSE FAST ! 0 SKIPPED ! 0 PICTURES-RUN ! 0 PICTURES-SHOWN ! 0 TIMES-LATE !
 0 CLOCK-JUMPS ! AXES-SEEN 4 ERASE
 ['] MACHINE-LOOP CATCH ['] SOUND-STOP AFTER ['] HOST-CLOSE AFTER KEYS-UP THROW ;
: CPC-PLAY ( c-addr u -- ) \ one file
 0 FILES# ! FILE+ MACHINE-START 0 LOAD-NOW AUTO-TYPE PLAY-RUN ;

\ ---- The command line
: ERROR-TEXT ( n -- )
 CASE
 -4590 OF ." the program used IM 0 with a byte on the bus that is not RST" ENDOF
 NOT-MEDIA OF ." the file must be .dsk, .cdt, .sna or .zip" ENDOF
 TOO-LARGE OF ." the file is too large: at most 4 MiB" ENDOF
 NOT-ONE-MEDIUM OF ." the ZIP file must hold exactly one .dsk, .cdt or .sna file" ENDOF
 BAD-TAPE OF ." the .cdt file cannot be read" ENDOF
 BAD-SNAPSHOT OF ." the .sna file cannot be read" ENDOF
 BAD-DISC OF ." the .dsk file cannot be read" ENDOF
 SHORT-READ OF ." the file could not be read whole" ENDOF
 BAD-SETTING OF ." invalid option or setting; use --help" ENDOF
 DUP -1024 -511 WITHIN IF ." cannot read a file, " THEN DUP ." error " . ENDCASE ;
CREATE USAGE-NAME 64 ALLOT \ the command, for the usage
: USAGE-NAME-SET ( c-addr u -- ) 63 MIN USAGE-NAME PLACE ;
S" sigma emu/cpc/play.fs" USAGE-NAME-SET
: USAGE ( -- )
 ." Usage: " USAGE-NAME COUNT TYPE ."  [--464 | --664 | --6128] [--crtc 0 | --crtc 1] [--no-run] [FILE ...]" CR
 ." FILE: .dsk (drive A), .cdt (tape), .sna (snapshot), or a ZIP with one of them; F6 takes the next FILE." CR
 ." The 6128 and CRTC type 1 at first. The command that loads a disc or a tape is typed, unless --no-run." CR
 ." Keys where they are on a Japanese keyboard; F1 = ESC of the CPC, left Alt = COPY, right Alt = ENTER." CR
 ." Joystick: the keypad (8 2 4 6, 0 fire 1, . fire 2) and the gamepads." CR
 ." F2 = stop, F5 = power on again, F6 = next file, F9 = fast on and off, Esc = quit." CR ;
: NOT-TWICE ( flag -- ) IF BAD-SETTING THROW THEN ; \ an option given twice
VARIABLE MACHINE-GIVEN VARIABLE CRTC-GIVEN VARIABLE RUN-GIVEN
: CRTC-OPTION ( -- ) CRTC-GIVEN @ NOT-TWICE TRUE CRTC-GIVEN ! NEXT-ARG
 2DUP S" 0" COMPARE 0= IF 2DROP 0 CRTC-TYPE ! EXIT THEN S" 1" COMPARE IF BAD-SETTING THROW THEN 1 CRTC-TYPE ! ;
: OPTION? ( c-addr u -- flag ) \ an option, taken
 2DUP S" --crtc" COMPARE 0= IF 2DROP CRTC-OPTION TRUE EXIT THEN
 2DUP S" --no-run" COMPARE 0= IF 2DROP RUN-GIVEN @ NOT-TWICE TRUE RUN-GIVEN ! FALSE TO AUTO-RUN TRUE EXIT THEN
 2DUP S" --464" COMPARE 0= IF 2DROP MACHINE-GIVEN @ NOT-TWICE TRUE MACHINE-GIVEN ! CPC-464 TRUE EXIT THEN
 2DUP S" --664" COMPARE 0= IF 2DROP MACHINE-GIVEN @ NOT-TWICE TRUE MACHINE-GIVEN ! CPC-664 TRUE EXIT THEN
 2DUP S" --6128" COMPARE 0= IF 2DROP MACHINE-GIVEN @ NOT-TWICE TRUE MACHINE-GIVEN ! CPC-6128 TRUE EXIT THEN
 OVER C@ [CHAR] - = IF BAD-SETTING THROW THEN 2DROP FALSE ;
: COMMAND-PLAY ( -- )
 NEXT-ARG 2DUP S" --help" COMPARE 0= IF 2DROP USAGE EXIT THEN
 FALSE MACHINE-GIVEN ! FALSE CRTC-GIVEN ! FALSE RUN-GIVEN ! TRUE TO AUTO-RUN CPC-6128 1 CRTC-TYPE ! 0 FILES# !
 BEGIN DUP WHILE 2DUP OPTION? 0= IF FILE+ ELSE 2DROP THEN NEXT-ARG REPEAT 2DROP
 TAPE-EMPTY 0 DISC-EJECT 1 DISC-EJECT MACHINE-START
 -1 LOADED-KIND ! FILES# @ IF 0 LOAD-NOW THEN AUTO-TYPE PLAY-RUN ;
: PLAY-ARGUMENT ( -- ) ['] COMMAND-PLAY CATCH ?DUP IF ." CPC: " ERROR-TEXT CR QUIT THEN ;
\ No argument: BASIC. As a library: -e first, or NO-PLAY-START defined before INCLUDE.
: PLAY-START ( -- ) 1 ARG S" -e" COMPARE 0= IF EXIT THEN PLAY-ARGUMENT BYE ;
PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
BASE !
\ A script that loads play.fs for its words, with arguments of its own, defines NO-PLAY-START first
[UNDEFINED] NO-PLAY-START [IF] ALSO CPC ' PLAY-START PREVIOUS EXECUTE [THEN]
