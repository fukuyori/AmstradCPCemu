#!/usr/bin/env python3
"""Compares the sound of emu/cpc/ay.fs (through replay_ay.fs) with ay_model.py on random writes to the AY.
From the repository root: python3 emu/cpc/tests/compare_ay.py SIGMA [seed [scenarios [seconds]]]
Each scenario writes random values to random registers at random times (some close together, some far apart):
tones from 0 to $FFF, short and long noise and envelope periods, all 16 shapes, the mixer, fixed and envelope
volumes, and writes to R14 and R15. Every sample is compared. Exit code 1 when one differs."""
import random, struct, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from ay_model import AY


def value(rng, reg):
    if reg in (0, 2, 4):
        return rng.choice([0, 1, 2, rng.randrange(256), rng.randrange(256)])
    if reg in (1, 3, 5):
        return rng.choice([0, 0, rng.randrange(16), rng.randrange(256)])
    if reg == 6:
        return rng.choice([0, 1, rng.randrange(32), rng.randrange(256)])
    if reg in (8, 9, 10):
        return rng.choice([rng.randrange(16), 16, rng.randrange(256)])
    if reg == 11:
        return rng.choice([0, 1, 2, rng.randrange(256)])
    if reg == 12:
        return rng.choice([0, 0, 0, 1, rng.randrange(4), rng.randrange(256)])
    return rng.randrange(256)


def scenario(rng, seconds):
    end = int(seconds * 4000000)
    events, t = [], 0
    for reg in rng.sample(range(14), 14):
        events.append((t, reg, value(rng, reg))); t += rng.randrange(1, 40)
    while True:
        t += rng.choice([rng.randrange(1, 40), rng.randrange(1, 2000), rng.randrange(1, 100000)])
        if t >= end:
            break
        reg = rng.choice([0, 1, 2, 3, 4, 5, 6, 7, 7, 8, 9, 10, 11, 12, 13, 13, 14, 15])
        events.append((t, reg, value(rng, reg)))
    return events, end


def compare(job):
    sigma, seed, n, seconds = job
    rng = random.Random(seed * 100003 + n)
    events, end = scenario(rng, seconds)
    ay = AY()
    for t, reg, v in events:
        ay.write(t, reg, v)
    ay.run_to(end)
    want = ay.samples
    with tempfile.TemporaryDirectory() as d:
        ev, out = Path(d, 'events'), Path(d, 'out')
        ev.write_text('\n'.join([str(end)] + [f'{t} {r} {v}' for t, r, v in events]) + '\n')
        r = subprocess.run([sigma, 'emu/cpc/tests/replay_ay.fs', str(ev), str(out)], capture_output=True, text=True, timeout=600)
        if not out.exists():
            return f'seed {seed} scenario {n}: Forth failed: {(r.stdout + r.stderr)[-400:]}'
        data = out.read_bytes()
    got = list(struct.iter_unpack('<hh', data))
    if got != want:
        k = next((i for i in range(min(len(got), len(want))) if got[i] != want[i]), min(len(got), len(want)))
        when = [e for e in events if e[0] <= (k + 1) * 250 // 3][-3:]
        return (f'seed {seed} scenario {n}: {len(want)} samples in the model, {len(got)} in Forth; first difference at '
                f'sample {k}: model {want[k:k + 3]} Forth {got[k:k + 3]}; last writes {when}')
    return None


def main():
    sigma = str(Path(sys.argv[1]).resolve())
    seed = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    count = int(sys.argv[3]) if len(sys.argv) > 3 else 24
    seconds = float(sys.argv[4]) if len(sys.argv) > 4 else 1
    with ThreadPoolExecutor(8) as pool:
        results = list(pool.map(compare, [(sigma, seed, n, seconds) for n in range(count)]))
    bad = [r for r in results if r]
    for r in bad[:10]:
        print(r)
    print(f'seed {seed}: {count} scenarios of {seconds} s, {len(bad)} different')
    sys.exit(1 if bad else 0)


if __name__ == '__main__':
    main()
