#!/usr/bin/env python3
"""Compares the CRTC and the Gate Array of emu/cpc (through replay.fs) with cpc_model.py on random port accesses.
From the repository root: python3 emu/cpc/tests/compare_cpc.py SIGMA [seed [scenarios [frames]]]
Each scenario: random screen memory, the CRTC of the firmware with random changes, then random writes to the CRTC
and the Gate Array (pens, colours, modes, the clear of the interrupt), reads of port B and of the CRTC (its
registers and the status of type 1), and acknowledges, some of them close together in the same line. Every fourth scenario is quiet: the CRTC of the
firmware, and clears of the interrupt counter that leave it at 30-33 when the vertical sync comes. Compared: every picture (at each multiple of
FRAME-T), every interrupt raised (its T-state) and every value read. Exit code 1 when anything differs."""
import random, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from cpc_model import Machine, FRAME_T, PICTURE_W, PICTURE_H

FIRMWARE = [63, 40, 46, 0x8E, 38, 0, 25, 30, 0, 7, 0, 0, 0x30, 0]


def near(rng, reg):
    """A value for a register: mostly near the firmware's, sometimes anything."""
    if rng.random() < 0.15:
        return rng.randrange(256)
    base = FIRMWARE[reg] if reg < len(FIRMWARE) else 0
    spread = {0: 3, 1: 6, 2: 4, 3: 0, 4: 3, 5: 6, 6: 4, 7: 4, 8: 0, 9: 2, 12: 0, 13: 0}.get(reg, 8)
    if reg == 3:  # a width of 15 makes the blanking of the sync show at the left edge
        return rng.choice([rng.randrange(16), 15, 15]) | rng.randrange(16) << 4
    if reg == 1 and rng.random() < 0.3:  # R1 at or past R0: HCC may never reach it
        return rng.choice([62, 63, 64, 65])
    if reg == 8:
        return rng.choice([0, 0, 0x30, 0x10, 0x20, 3])
    if reg in (12, 13):
        return rng.randrange(256)
    return max(0, base + rng.randint(-spread, spread)) & 255


def quiet(rng, frames):
    """The CRTC of the firmware without changes, colours and modes only, and clears of the interrupt counter
    placed so that the count is 30, 31, 32 or 33 at the second end of a sync after each vertical sync."""
    crtc_type, memory, events, end = scenario(rng, frames, changes=False)
    m = Machine(memory, crtc_type)
    for e in events:
        m.run_to(e[0])
        if e[1] == 'o':
            m.out(e[2], e[3])
    m.run_to(end)
    for v in m.vsync_starts:
        second = v + 256 + 60 * 4  # the end of the sync in the next line
        count = rng.choice([30, 31, 32, 33])
        clear = second - count * 256 + 8
        if clear > events[-1][0]:
            events.append((clear, 'o', 0x7F00, 0x9C))
    events.sort(key=lambda e: e[0])
    return crtc_type, memory, events, end


def scenario(rng, frames, changes=True):
    crtc_type = rng.choice([0, 1])
    memory = bytes(rng.randrange(256) for _ in range(65536))
    events = []
    t = 0
    for reg, value in enumerate(FIRMWARE):
        events.append((t, 'o', 0xBC00, reg)); t += 12
        events.append((t, 'o', 0xBD00, value if rng.random() < 0.8 else near(rng, reg))); t += 12
    for p in range(17):
        events.append((t, 'o', 0x7F00, p if p < 16 else 16)); t += 12
        events.append((t, 'o', 0x7F00, 0x40 | rng.randrange(32))); t += 12
    events.append((t, 'o', 0x7F00, 0x80 | rng.randrange(4) | 12)); t += 12
    end = frames * FRAME_T
    while changes:
        t += rng.choice([rng.randrange(1, 40), rng.randrange(1, 600), rng.randrange(1, 9000)])
        if t >= end:
            break
        k = rng.random()
        if k < 0.35:
            reg = rng.choice([0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 12, 13, 1, 2, 6, 7, 12, 13, rng.randrange(32)])
            events.append((t, 'o', 0xBC00, reg)); t += rng.randrange(4, 16)
            events.append((t, 'o', 0xBD00, near(rng, reg & 31)))
        elif k < 0.55:
            events.append((t, 'o', 0x7F00, rng.choice([rng.randrange(16), 16, 0x10 | rng.randrange(16)]))); t += rng.randrange(4, 16)
            events.append((t, 'o', 0x7F00, 0x40 | rng.randrange(32)))
        elif k < 0.65:
            events.append((t, 'o', 0x7F00, 0x80 | rng.randrange(32)))
        elif k < 0.8:
            events.append((t, 'i', 0xF500))
        elif k < 0.9:
            events.append((t, 'o', 0xBC00, rng.randrange(20))); t += rng.randrange(4, 16)
            events.append((t, 'i', rng.choice([0xBF00, 0xBE00])))
        else:
            events.append((t, 'a'))
    return crtc_type, memory, events, end


def model_run(crtc_type, memory, events, end):
    m = Machine(memory, crtc_type)
    pictures, reads = [], []
    next_picture = FRAME_T

    def to(t):
        nonlocal next_picture
        while t > next_picture:
            m.run_to(next_picture); pictures.append(bytes(m.picture)); next_picture += FRAME_T
        m.run_to(t)
    for e in events:
        to(e[0])
        if e[1] == 'o':
            m.out(e[2], e[3])
        elif e[1] == 'i':
            reads.append((e[0], m.inp(e[2])))
        else:
            m.acknowledge()
    to(end + 1)
    return pictures, m.raises, reads


def forth_run(sigma, crtc_type, memory, events, end):
    with tempfile.TemporaryDirectory() as d:
        ev, mem, out = Path(d, 'events'), Path(d, 'memory'), Path(d, 'out')
        lines = [f'{crtc_type} {end}'] + [' '.join(str(x) for x in e) for e in events]
        ev.write_text('\n'.join(lines) + '\n'); mem.write_bytes(memory)
        r = subprocess.run([sigma, 'emu/cpc/tests/replay.fs', str(ev), str(mem), str(out)], capture_output=True, text=True, timeout=600)
        if not out.exists():
            return None, r.stdout[-400:] + r.stderr[-400:]
        data = out.read_bytes()
    size = PICTURE_W * PICTURE_H
    count = end // FRAME_T
    pictures = [data[i * size:(i + 1) * size] for i in range(count)]
    raises, reads = [], []
    for line in data[count * size:].decode().splitlines():
        f = line.split()
        if f[0] == 'R':
            raises.append(int(f[1]))
        elif f[0] == 'I':
            reads.append((int(f[1]), int(f[2])))
    return (pictures, raises, reads), ''


def compare(job):
    sigma, seed, n, frames = job
    rng = random.Random(seed * 100003 + n)
    crtc_type, memory, events, end = (quiet if n % 4 == 3 else scenario)(rng, frames)
    want = model_run(crtc_type, memory, events, end)
    got, err = forth_run(sigma, crtc_type, memory, events, end)
    name = f'seed {seed} scenario {n} (type {crtc_type})'
    if got is None:
        return f'{name}: Forth failed: {err}'
    for i, (a, b) in enumerate(zip(want[0], got[0])):
        if a != b:
            p = next(j for j in range(len(a)) if a[j] != b[j])
            return f'{name}: picture {i + 1} differs first at line {p // PICTURE_W} dot {p % PICTURE_W}: model {a[p]} Forth {b[p]}'
    if len(want[0]) != len(got[0]):
        return f'{name}: {len(want[0])} pictures in the model, {len(got[0])} in Forth'
    if want[1] != got[1]:
        k = next((j for j in range(min(len(want[1]), len(got[1]))) if want[1][j] != got[1][j]), min(len(want[1]), len(got[1])))
        return f'{name}: interrupts differ at number {k}: model {want[1][k:k + 3]} Forth {got[1][k:k + 3]}'
    if want[2] != got[2]:
        k = next((j for j in range(min(len(want[2]), len(got[2]))) if want[2][j] != got[2][j]), 0)
        return f'{name}: reads differ at number {k}: model {want[2][k:k + 3]} Forth {got[2][k:k + 3]}'
    return None


def main():
    sigma = str(Path(sys.argv[1]).resolve())
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    count = int(sys.argv[3]) if len(sys.argv) > 3 else 40
    frames = int(sys.argv[4]) if len(sys.argv) > 4 else 4
    with ThreadPoolExecutor(8) as pool:
        results = list(pool.map(compare, [(sigma, seed, n, frames) for n in range(count)]))
    bad = [r for r in results if r]
    for r in bad[:10]:
        print(r)
    print(f'seed {seed}: {count} scenarios of {frames} pictures, {len(bad)} different')
    sys.exit(1 if bad else 0)


if __name__ == '__main__':
    main()
