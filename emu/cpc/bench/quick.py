"""Compare three fixed-window runs per title with an existing same-version pairs.json."""
import argparse
import json
from pathlib import Path
from statistics import median
import subprocess
import sys

import pairs


def reference(data, title):
    rows = data['pairs'][title + '/fixed']
    samples = [row[side] for row in rows for side in ('old', 'new')]
    if not samples or len({s['pc'] for s in samples}) != 1 or min(s['us'] for s in samples) <= 0:
        raise ValueError(f'{title}: inconsistent baseline')
    return samples[0]['pc'], median(s['us'] for s in samples)


def run(args):
    data = json.loads(args.baseline.read_text(encoding='utf-8'))
    original = data['environment']
    env = pairs.environment(args)
    if original['old'] != original['new']:
        raise ValueError('expected a same-version baseline')
    for field in ('roms', 'benchmark'):
        if original['old'][field] != env['new'][field]:
            raise ValueError(f'changed {field}')
    for field in ('sigma_sha256', 'machine', 'cpu', 'system', 'power', 'options', 'frames'):
        if original[field] != env[field]:
            raise ValueError(f'changed {field}')
    if args.out.exists():
        raise ValueError('choose a new output file')
    args.out.parent.mkdir(parents=True, exist_ok=True)
    result = dict(environment=env, baseline_sha256=pairs.sha(args.baseline), fixed={})
    for title in pairs.TITLES if args.all else ('rtype',):
        pc, base = reference(data, title)
        file = data['inputs'][title]
        path = Path(file['path'])
        if pairs.sha(path) != file['sha256']:
            raise ValueError(f'{title}: input changed')
        times = []
        for i in range(3):
            sample = pairs.measure(env, 'new', title, 'fixed', str(path), args.timeout)
            if sample['pc'] != pc:
                raise ValueError(f'{title}: unexpected end PC {sample["pc"]:04X}, expected {pc:04X}')
            times.append(sample['us'])
            print(f'{title} {i+1}/3 {times[-1]} us PC {pc:04X}', flush=True)
        if pairs.environment(args) != env or pairs.sha(path) != file['sha256']:
            raise ValueError(f'{title}: environment, source or input changed')
        us = median(times)
        stats = dict(times_us=times, pc=pc, us_per_frame=us / pairs.FRAMES,
                     baseline_us_per_frame=base / pairs.FRAMES, ratio=us / base,
                     speed=19968 * pairs.FRAMES / us)
        result['fixed'][title] = stats
        pairs.save(args.out, result)
        print(f"{title} {stats['us_per_frame']/1000:.3f} ms/frame "
              f"({stats['speed']:.2f}x), time change {stats['ratio']-1:+.2%}", flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--baseline', type=Path, required=True, help='reference pairs.json')
    parser.add_argument('--out', type=Path, required=True, help='new JSON file under .work/')
    parser.add_argument('--all', action='store_true', help='all four titles (default: R-Type only)')
    parser.add_argument('--sigma', default='sigma')
    parser.add_argument('--power', help='same power setting label as the baseline')
    parser.add_argument('--timeout', type=int, default=600, help='seconds per run')
    parser.set_defaults(old=Path.cwd(), new=Path.cwd())
    args = parser.parse_args()
    try:
        run(args)
    except (OSError, KeyError, ValueError, subprocess.SubprocessError) as exc:
        sys.exit(f'benchmark failed: {exc}')
