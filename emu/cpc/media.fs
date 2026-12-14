\ Files: LOAD-MEDIA ( c-addr u -- ) takes a .cdt (into the tape), a .sna (the machine), a .dsk (into drive A),
\ or a .zip holding exactly one of them; case is ignored. Nothing is unpacked to the disk. Loaded by emu/cpc/cpc.fs.
\ - A .cdt goes into the tape (TAPE-INSERT) and PLAY is pressed; the machine runs on.
\ - A .sna powers on its machine and puts back its state (SNA-LOAD).
\ - A .dsk goes into drive A (DISC-INSERT); the machine runs on.
\ - The file read (or the one in the .zip) is at most 4 MiB; a short read is an error. After an error the
\   machine and the tape stay as they were, except that a snapshot that fails after its header was read leaves
\   the machine powered on afresh, and a .dsk that cannot be read leaves drive A empty.
REQUIRE-EXTENSION \ ZIP-OPEN and its words
ALSO EXTENSION ALSO CPC DEFINITIONS
-4640 CONSTANT NOT-MEDIA     \ not .cdt, .sna, .dsk or .zip
-4641 CONSTANT TOO-LARGE
-4642 CONSTANT NOT-ONE-MEDIUM \ a ZIP file without exactly one
-4643 CONSTANT SHORT-READ
$400000 CONSTANT MEDIA-LIMIT

: LETTER= ( char char -- flag ) OVER - DUP 0= SWAP ABS 32 = ROT 32 OR [CHAR] a [CHAR] z 1+ WITHIN AND OR ;
: ENDS? { a n b m -- flag } \ a n ends with b m, case ignored
 n m < IF FALSE EXIT THEN m 0 ?DO a n + m - I + C@ b I + C@ LETTER= 0= IF FALSE UNLOOP EXIT THEN LOOP TRUE ;
: MEDIA-KIND ( c-addr u -- kind | -1 ) \ 0 tape, 1 snapshot, 2 disc
 2DUP S" .cdt" ENDS? IF 2DROP 0 EXIT THEN 2DUP S" .sna" ENDS? IF 2DROP 1 EXIT THEN S" .dsk" ENDS? IF 2 ELSE -1 THEN ;
: HIDDEN? { a n | from -- flag } \ the ._ files that macOS adds
 n 0 ?DO a I + C@ [CHAR] / = IF I 1+ TO from THEN LOOP a from + n from - 2 MIN S" ._" COMPARE 0= ;
: MEDIA-NAME? ( c-addr u -- flag ) 2DUP HIDDEN? IF 2DROP FALSE EXIT THEN MEDIA-KIND 0< 0= ;
: MEDIA! ( c-addr u kind -- ) CASE 0 OF TAPE-INSERT ENDOF 1 OF SNA-LOAD ENDOF 2 OF 0 DISC-INSERT ENDOF ENDCASE ;

\ ---- ZIP files
VARIABLE ZIP-KIND
: ZIP-TAKE { bytes size i zip -- } bytes size i zip ZIP-READ THROW bytes SWAP ZIP-KIND @ MEDIA! ;
: ZIP-MEDIUM { zip | found count -- }
 zip ZIP-COUNT 0 ?DO I zip ZIP-NAME MEDIA-NAME? IF I TO found count 1+ TO count THEN LOOP
 count 1 <> IF NOT-ONE-MEDIUM THROW THEN found zip ZIP-NAME MEDIA-KIND ZIP-KIND !
 found zip ZIP-SIZE DUP MEDIA-LIMIT > IF TOO-LARGE THROW THEN
 1 MAX DUP ALLOCATE THROW { size bytes -- }
 bytes size found zip ['] ZIP-TAKE CATCH bytes FREE DROP THROW ;
: ZIP-FILE? ( c-addr u -- flag ) \ by its first bytes
 R/O BIN OPEN-FILE THROW >R PAD 4 R@ READ-FILE R> CLOSE-FILE DROP THROW 4 = PAD 4 S\" PK\x03\x04" COMPARE 0= AND ;
: LOAD-ZIP ( c-addr u -- ) ZIP-OPEN THROW >R R@ ['] ZIP-MEDIUM CATCH DUP IF NIP THEN R> ZIP-CLOSE DROP THROW ;

\ ---- Other files
: FILE-BYTES { a n file | size bytes -- }
 file FILE-SIZE THROW D>S DUP MEDIA-LIMIT > IF TOO-LARGE THROW THEN 1 MAX TO size size ALLOCATE THROW TO bytes
 bytes size file READ-FILE ?DUP IF bytes FREE DROP THROW THEN { got } got size <> IF bytes FREE DROP SHORT-READ THROW THEN
 bytes got a n MEDIA-KIND ['] MEDIA! CATCH bytes FREE DROP THROW ;
: LOAD-FILE { a n -- }
 a n MEDIA-KIND 0< IF NOT-MEDIA THROW THEN
 a n R/O BIN OPEN-FILE THROW >R a n R@ ['] FILE-BYTES CATCH R> CLOSE-FILE DROP THROW ;
: LOAD-MEDIA ( c-addr u -- ) 2DUP ZIP-FILE? IF LOAD-ZIP ELSE LOAD-FILE THEN ;

PREVIOUS PREVIOUS DEFINITIONS
