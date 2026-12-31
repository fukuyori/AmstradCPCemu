CREATE PPM PICTURE-W 3 * ALLOT
\ The binary raster follows exactly one whitespace byte after 255.
\ WRITE-LINE on Windows would leave LF as the first red sample in some readers.
CREATE PPM-LF 10 C,
: PICTURE-PPM ( c-addr u -- ) \ each line twice, so that the dots are nearly square
 W/O BIN CREATE-FILE THROW >R S" P6" R@ WRITE-LINE THROW
 S" 768 544" R@ WRITE-LINE THROW S" 255" R@ WRITE-FILE THROW PPM-LF 1 R@ WRITE-FILE THROW
 PICTURE-H 0 DO PICTURE-W 0 DO PICTURE J PICTURE-W * + I + C@ HW-RGB 3 I * PPM + >R
   DUP 16 RSHIFT R@ C! DUP 8 RSHIFT 255 AND R@ 1+ C! 255 AND R> 2 + C! LOOP
  2 0 DO PPM PICTURE-W 3 * R@ WRITE-FILE THROW LOOP LOOP R> CLOSE-FILE THROW ;
