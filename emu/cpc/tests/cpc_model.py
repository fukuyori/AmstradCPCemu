#!/usr/bin/env python3
"""A plain model of the CRTC (6845, types 0 and 1) and the Gate Array of the Amstrad CPC, written from
docs/emu/cpc/README.md for compare_cpc.py: it works one microsecond (one character, 4 T-states) at a time and
draws the picture as the monitor shows it. It knows nothing of the Forth code."""

PICTURE_W, PICTURE_H = 768, 272
FRAME_T = 79872
HOFF, VOFF = 14, 36
MASKS = [255, 255, 255, 255, 127, 31, 127, 127, 255, 31, 127, 31, 63, 255, 63, 255, 0, 0]


def pen(byte, dot, mode):
    """The pen of mode-2 dot 0-7 of a screen byte."""
    bit = lambda n: (byte >> n) & 1
    if mode == 2:
        return bit(7 - dot)
    if mode == 1:
        n = dot // 2
        return bit(7 - n) | bit(3 - n) << 1
    n = dot // 4
    p = bit(7 - n) | bit(3 - n) << 1
    if mode == 0:
        p |= bit(5 - n) << 2 | bit(1 - n) << 3
    return p


class Machine:
    def __init__(self, memory, crtc_type):
        self.mem = memory
        self.type = crtc_type
        self.r = [0] * 18
        self.selected = 0
        self.t = 0  # start of the next character
        self.hcc = self.vlc = self.vcc = 0
        self.ma_row = self.ma_next = 0
        self.adjust = False
        self.adjust_lines = 0
        self.hsync = 0   # characters to go
        self.vsync = 0   # lines to go
        self.palette = [0] * 17
        self.pen = 0
        self.mode = self.next_mode = 0
        self.count = 0
        self.after_vsync = 2
        self.raised = False
        self.raises = []
        self.vsync_starts = []  # the T-states at which the vertical syncs started (for the generator)
        self.x = self.y = 0
        self.picture = bytearray([20]) * (PICTURE_W * PICTURE_H)
        self.new_frame()

    # ---- the CRTC
    def start(self):
        return self.r[12] << 8 | self.r[13]

    def new_frame(self):
        self.vcc = self.vlc = 0
        self.adjust = False
        self.ma_row = self.ma_next = self.start()

    def dispen(self):
        on = self.hcc < self.r[1] and self.vcc < self.r[6] and not self.adjust
        if self.type == 0 and (self.r[8] >> 4) & 3 == 3:
            on = False
        return on

    def new_line(self):
        self.hcc = 0
        if self.vsync:
            self.vsync -= 1
        if self.adjust:
            self.adjust_lines += 1
            if self.adjust_lines >= self.r[5]:
                self.new_frame()
        elif self.vlc == self.r[9]:
            self.vlc = 0
            self.ma_row = self.ma_next
            if self.vcc == self.r[4]:
                if self.r[5]:
                    self.adjust = True
                    self.adjust_lines = 0
                    self.vcc += 1
                else:
                    self.new_frame()
            else:
                self.vcc = (self.vcc + 1) & 127
        else:
            self.vlc = (self.vlc + 1) & 31
        if self.type == 1 and self.vcc == 0 and not self.adjust:
            self.ma_row = self.ma_next = self.start()
        if self.vcc == self.r[7] and self.vlc == 0 and not self.adjust and not self.vsync:
            lines = 16
            if self.type == 0 and self.r[3] >> 4:
                lines = self.r[3] >> 4
            self.vsync = lines
            self.vsync_start()

    def character(self):
        if self.hcc == self.r[1]:
            self.ma_next = self.ma_row + self.r[1]
        width = self.r[3] & 15
        if not self.hsync and self.hcc == self.r[2] and width:
            self.hsync = width
            self.hsync_start()
        self.draw()
        self.t += 4
        if self.hsync:
            self.hsync -= 1
            if not self.hsync:
                self.hsync_end(self.t)
        if self.hcc == self.r[0]:
            self.new_line()
        else:
            self.hcc = (self.hcc + 1) & 255

    def run_to(self, t):
        while self.t < t:
            self.character()

    # ---- the Gate Array and the monitor
    def raise_int(self, t):
        self.raised = True
        self.raises.append(t)

    def hsync_end(self, t):
        self.count += 1
        if self.count == 52:
            self.count = 0
            self.raise_int(t)
        if self.after_vsync < 2:
            self.after_vsync += 1
            if self.after_vsync == 2:
                if self.count >= 32:
                    self.raise_int(t)
                self.count = 0

    def next_line(self):
        self.x = -HOFF
        self.y += 1
        if self.y == 320 - VOFF:
            self.y = -VOFF

    def hsync_start(self):
        self.mode = self.next_mode
        self.next_line()

    def vsync_start(self):
        self.vsync_starts.append(self.t)
        self.after_vsync = 0
        self.y = -VOFF

    def draw(self):
        if 0 <= self.x < 48 and 0 <= self.y < PICTURE_H:
            at = self.y * PICTURE_W + self.x * 16
            if self.hsync or self.vsync:
                dots = [20] * 16
            elif self.dispen():
                ma = (self.ma_row + self.hcc) & 16383
                address = (ma & 0x3000) << 2 | (self.vlc & 7) << 11 | (ma & 0x3FF) << 1
                dots = [self.palette[pen(self.mem[address + i // 8], i % 8, self.mode)] for i in range(16)]
            else:
                dots = [self.palette[16]] * 16
            self.picture[at:at + 16] = bytes(dots)
        self.x += 1
        if self.x == 68 - HOFF:
            self.next_line()

    # ---- ports
    def out(self, port, byte):
        if not port & 0x8000:
            f = byte >> 6
            if f == 0:
                self.pen = 16 if byte & 16 else byte & 15
            elif f == 1:
                self.palette[self.pen] = byte & 31
            elif f == 2:
                self.next_mode = byte & 3
                if byte & 16:
                    self.count = 0
                    self.raised = False
        if not port & 0x4000:
            f = (port >> 8) & 3
            if f == 0:
                self.selected = byte & 31
            elif f == 1 and self.selected < 16:
                self.r[self.selected] = byte & MASKS[self.selected]

    def inp(self, port):
        value = 255
        if not port & 0x4000:
            f = (port >> 8) & 3
            if f == 2:  # the status of type 1: bit 5 in the vertical border; type 0 none
                if self.type == 1:
                    value &= 0x20 if self.vcc >= self.r[6] or self.adjust else 0
            elif f == 3:
                s = self.selected
                v = 0
                if 12 <= s <= 17 and not (self.type == 1 and s < 14):
                    v = self.r[s]
                value &= v
        if not port & 0x0800:
            f = (port >> 8) & 3
            if f == 1:
                value &= 0x7E | (1 if self.vsync else 0)
            elif f == 0:
                value &= 255  # port A: the AY is not modelled here; the generator does not read it
            elif f == 2:
                value &= 0     # port C: not read by the generator
        return value

    def acknowledge(self):
        self.raised = False
        self.count &= 31
