#!/usr/bin/env python3
"""A plain model of the sound of the AY-3-8912 of the CPC, written from the comment at the top of emu/cpc/ay.fs for
compare_ay.py. It counts the 1 MHz clock of the AY one microsecond at a time, with the dividers of the chip as
separate counters (8 for the tones and the envelope, 16 for the noise), and knows nothing of the Forth code."""

LEVELS = [0, 260, 367, 519, 733, 1036, 1463, 2067, 2920, 4125, 5826, 8230, 11626, 16422, 23197, 32767]
MASKS = [255, 15, 255, 15, 255, 15, 31, 255, 31, 31, 31, 255, 255, 15, 255, 255]


class AY:
    def __init__(self):
        self.r = [0] * 16
        self.us = 0                    # microseconds since power on
        self.tone = [0, 0, 0]
        self.out = [0, 0, 0]
        self.noise = 0
        self.lfsr = 1
        self.env = 0
        self.env_level = 0             # 0-31, as the chip shows it / 2
        self.env_dir = 0               # +1 up, -1 down, 0 stopped
        self.env_shape = 0
        self.env_pos = 0               # steps of the ramp done (0-31)
        self.samples = []
        self.sum = [0, 0]
        self.steps = 0
        self.sample_n = 0

    def period(self, lo, hi):
        return max(1, self.r[lo] | self.r[hi] << 8)

    def start_envelope(self):
        s = self.r[13]
        self.env_shape = s
        self.env_dir = 1 if s & 4 else -1
        self.env_level = 0 if s & 4 else 31
        self.env_pos = 0
        self.env = 0

    def envelope_step(self):
        if self.env_dir == 0:
            return
        self.env_pos += 1
        if self.env_pos < 32:
            self.env_level += self.env_dir
            return
        # the end of a ramp
        s = self.env_shape
        cont, att, alt, hold = s & 8, s & 4, s & 2, s & 1
        if not cont:
            self.env_level, self.env_dir = 0, 0
            return
        if hold:
            self.env_dir = 0
            if alt:
                self.env_level = 0 if self.env_level == 31 else 31
            return
        self.env_pos = 0
        if alt:
            self.env_dir = -self.env_dir
        else:
            self.env_level = 0 if self.env_dir > 0 else 31

    def level(self, c):
        mixer = self.r[7]
        tone_ok = self.out[c] or mixer >> c & 1
        noise_ok = self.lfsr & 1 or mixer >> (c + 3) & 1
        if not (tone_ok and noise_ok):
            return 0
        v = self.r[8 + c]
        return LEVELS[self.env_level >> 1] if v & 16 else LEVELS[v & 15]

    def clock(self):
        """One microsecond; a step of the tones and the envelope every 8, of the noise every 16."""
        self.us += 1
        if self.us % 8:
            return
        t = self.us * 4  # the T-state of this step
        if t * 48000 // 4000000 > self.sample_n:   # the first step of the next sample
            self.samples.append((self.sum[0] // (self.steps * 3), self.sum[1] // (self.steps * 3)))
            self.sample_n += 1
            self.sum, self.steps = [0, 0], 0
        for c in range(3):
            self.tone[c] += 1
            if self.tone[c] >= self.period(2 * c, 2 * c + 1):
                self.tone[c] = 0
                self.out[c] ^= 1
        if self.us % 16 == 0:
            self.noise += 1
            if self.noise >= max(1, self.r[6]):
                self.noise = 0
                bit = (self.lfsr ^ self.lfsr >> 3) & 1
                self.lfsr = self.lfsr >> 1 | bit << 16
        if self.env_dir:
            self.env += 1
            if self.env >= self.period(11, 12):
                self.env = 0
                self.envelope_step()
        a, b, c = self.level(0), self.level(1), self.level(2)
        self.sum[0] += 2 * a + b
        self.sum[1] += 2 * c + b
        self.steps += 1

    def run_to(self, t):
        """The steps at T-state t or before."""
        while (self.us + 8) * 4 <= t:
            for _ in range(8):
                self.clock()

    def write(self, t, reg, value):
        if reg < 14:
            self.run_to(t)
        self.r[reg] = value & MASKS[reg]
        if reg == 13:
            self.start_envelope()
