\ The CRTC (6845) of the Amstrad CPC: its registers and counters, character by character; loaded by
\ emu/cpc/cpc.fs into the vocabulary CPC.
\ The CRTC runs at 1 MHz: one character every 4 T-states of the Z80, starting at the T-states that are a multiple
\ of 4 (the memory cycles of the CPU start there too: cpc.fs). CRTC-AT is the T-state at which the next character
\ starts; CRTC-TO runs the characters up to a T-state. In each character:
\ - It is in the picture (DISPEN) when HCC < R1 and VCC < R6, outside the vertical adjust.
\ - The horizontal sync starts in the character with HCC = R2 and lasts R3 bits 3-0 characters (0: none). Its end,
\   at the end of its last character, calls HSYNC-END (the Gate Array, cpc.fs); its start calls HSYNC-START.
\ - After the character with HCC = R0 a new line starts: HCC 0, and VLC goes on; after VLC = R9 a new row: VLC 0,
\   VCC goes on, MA of the row goes on by R1. After the row VCC = R4 come R5 lines of vertical adjust, then a new
\   picture: VCC 0, MA from R12 and R13.
\ - The vertical sync starts at the start of a line when VCC = R7 and VLC = 0, and lasts 16 lines (type 1); on
\   type 0 it lasts R3 bits 7-4 lines (0: 16). Its start calls VSYNC-START.
\ The type (CRTC-TYPE, 1 or 0) is taken at power on. Type 1 takes R12 and R13 again at the start of each line of
\ row 0 (so that a change shows from the next line); type 0 only at the start of the picture. On type 0, R8 bits
\ 5-4 = 11 turn the picture off (border); its other values of those bits (the skew) are not done. The status
\ register of type 1 has bit 5 (vertical blanking) only: the light pen bit 6 stays 0; on type 0 it reads $FF.

VARIABLE CRTC-TYPE 1 CRTC-TYPE ! \ the type of the next power on
VARIABLE CRTC-KIND \ the type of the machine running
CREATE CRTC-REGS 18 ALLOT
VARIABLE CRTC-SELECTED
VARIABLE CRTC-AT \ the T-state at which the next character starts
VARIABLE HCC VARIABLE VLC VARIABLE VCC
VARIABLE MA-ROW \ MA at the start of this row
VARIABLE MA-NEXT \ MA of the next row, taken when HCC = R1
VARIABLE ADJUST \ -1 in the vertical adjust
VARIABLE ADJUST-LINES \ lines of it done
VARIABLE HSYNC-LEFT \ characters of the horizontal sync to go, 0 when there is none
VARIABLE VSYNC-LEFT \ lines of the vertical sync to go, 0 when there is none
: CR@ ( n -- byte ) CRTC-REGS + C@ ;
\ The bits each register keeps (6845): R0-R3 8, R4 7, R5 5, R6 7, R7 7, R8 8, R9 5, R10 7, R11 5, R12 6, R13 8,
\ R14 6, R15 8, R16-R17 (light pen) are not written.
CREATE CRTC-MASKS 255 C, 255 C, 255 C, 255 C, 127 C, 31 C, 127 C, 127 C, 255 C, 31 C, 127 C, 31 C, 63 C, 255 C,
 63 C, 255 C, 0 C, 0 C,
: START-ADDRESS ( -- ma ) 12 CR@ 8 LSHIFT 13 CR@ OR ;
: HSYNC-WIDTH ( -- n ) 3 CR@ 15 AND ;
: VSYNC-LINES ( -- n ) CRTC-KIND @ 0= IF 3 CR@ 4 RSHIFT ?DUP IF EXIT THEN THEN 16 ;
\ HCC is the only part of DISPEN that changes at every character. A write
\ to R1, R6 or R8 can change the limit even in the middle of a line.
VARIABLE DISPLAY-END
: DISPLAY-END! ( -- )
 VCC @ 6 CR@ < ADJUST @ 0= AND
 CRTC-KIND @ 0= 8 CR@ $30 AND $30 = AND 0= AND IF 1 CR@ ELSE 0 THEN DISPLAY-END ! ;
: DISPEN? ( -- flag ) HCC @ DISPLAY-END @ < ;
: VSYNC? ( -- flag ) VSYNC-LEFT @ 0<> ;

DEFER HSYNC-START ( -- )
DEFER HSYNC-END ( cycle -- ) \ the T-state at which it ends
DEFER VSYNC-START ( -- )
DEFER DRAW ( -- ) \ the character at CRTC-AT, before the counters go on (the Gate Array, cpc.fs)
' NOOP IS HSYNC-START ' DROP IS HSYNC-END ' NOOP IS VSYNC-START ' NOOP IS DRAW
: MA ( -- ma ) MA-ROW @ HCC @ + 16383 AND ; \ of this character

: NEW-FRAME ( -- ) 0 VCC ! 0 VLC ! 0 ADJUST ! START-ADDRESS DUP MA-ROW ! MA-NEXT ! DISPLAY-END! ;
: NEW-LINE ( -- )
 0 HCC ! VSYNC-LEFT @ IF -1 VSYNC-LEFT +! THEN
 ADJUST @ IF 1 ADJUST-LINES +! ADJUST-LINES @ 5 CR@ < 0= IF NEW-FRAME THEN
 ELSE VLC @ 9 CR@ = IF
   0 VLC ! MA-NEXT @ MA-ROW !
   VCC @ 4 CR@ = IF 5 CR@ IF -1 ADJUST ! 0 ADJUST-LINES ! 1 VCC +! ELSE NEW-FRAME THEN ELSE 1 VCC +! 127 VCC @ AND VCC ! THEN
  ELSE 1 VLC +! 31 VLC @ AND VLC ! THEN THEN
 CRTC-KIND @ 1 = VCC @ 0= AND ADJUST @ 0= AND IF START-ADDRESS DUP MA-ROW ! MA-NEXT ! THEN \ type 1: R12 R13 in row 0
 DISPLAY-END!
 VCC @ 7 CR@ = VLC @ 0= AND ADJUST @ 0= AND VSYNC-LEFT @ 0= AND IF VSYNC-LINES VSYNC-LEFT ! VSYNC-START THEN ;
: CHARACTER ( -- ) \ the character at CRTC-AT
 HCC @ DUP 1 CR@ = IF MA-ROW @ 1 CR@ + MA-NEXT ! THEN
 HSYNC-LEFT @ 0= IF DUP 2 CR@ = HSYNC-WIDTH 0<> AND IF HSYNC-WIDTH HSYNC-LEFT ! HSYNC-START THEN THEN
 DRAW 4 CRTC-AT +!
 HSYNC-LEFT @ IF -1 HSYNC-LEFT +! HSYNC-LEFT @ 0= IF CRTC-AT @ HSYNC-END THEN THEN
 0 CR@ = IF NEW-LINE ELSE 1 HCC +! 255 HCC @ AND HCC ! THEN ;
: CRTC-TO ( cycle -- ) \ all the characters that start before the T-state
 BEGIN DUP CRTC-AT @ > WHILE CHARACTER REPEAT DROP ;
: NEXT-HSYNC-END ( -- cycle ) \ when the horizontal sync ends next, if no register changes. A sync running
\ now may end some lines on (its width can pass R0 + 1); with none to come, the end of this line.
\ HCC counts on to R0 (through 255 and 0 when R0 was set below it), so the distances are taken modulo 256.
 HSYNC-LEFT @ ?DUP IF 4 * CRTC-AT @ + EXIT THEN
 0 CR@ HCC @ - 255 AND 1+ { line } \ characters to the end of this line
 HSYNC-WIDTH 0= IF line 4 * CRTC-AT @ + EXIT THEN
 2 CR@ HCC @ - 255 AND DUP line < IF HSYNC-WIDTH + 4 * CRTC-AT @ + EXIT THEN DROP \ in this line
 2 CR@ 0 CR@ > IF line ELSE line 2 CR@ + HSYNC-WIDTH + THEN 4 * CRTC-AT @ + ; \ in the next line, or none in it

: CRTC-SELECT ( byte -- ) 31 AND CRTC-SELECTED ! ;
: CRTC-WRITE ( byte -- ) CRTC-SELECTED @ DUP 16 < IF
 TUCK CRTC-MASKS + C@ AND SWAP CRTC-REGS + C! DISPLAY-END! ELSE 2DROP THEN ;
\ Reads: R12-R17 on type 0 (R12 and R13 read 0 on type 1); the others read 0.
: CRTC-READ ( -- byte )
 CRTC-SELECTED @ DUP 12 < OVER 17 > OR IF DROP 0 EXIT THEN
 DUP 14 < CRTC-KIND @ 1 = AND IF DROP 0 EXIT THEN CRTC-REGS + C@ ;
: CRTC-STATUS ( -- byte ) \ type 1: bit 5 in the vertical border (VCC >= R6, or the vertical adjust); type 0: $FF
 CRTC-KIND @ 0= IF 255 EXIT THEN VCC @ 6 CR@ < 0= ADJUST @ OR $20 AND ;

\ At power on the registers are 0 and the counters start a new picture at T-state 0 (the firmware sets them).
: CRTC-POWER ( -- )
 CRTC-TYPE @ CRTC-KIND ! CRTC-REGS 18 ERASE 0 CRTC-SELECTED ! 0 CRTC-AT ! 0 HCC ! 0 HSYNC-LEFT ! 0 VSYNC-LEFT !
 0 ADJUST-LINES ! NEW-FRAME ;
