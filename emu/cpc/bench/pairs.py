#!/usr/bin/env python3
"""Measure 600 pictures per run (docs/PERFORMANCE.md).

From the repository root, for example:
  python emu/cpc/bench/pairs.py --old . --new . --out .work/base --input "alien=FILE" --limit 1

Repeat --input for other titles. Use the same directory twice to measure noise.
Repeat the command to continue. Only complete pairs count. Use a fresh output
directory after changing sources, input, machine, power plan or Sigma.
"""
import argparse
import hashlib
import json
import math
import os
import platform
import re
import shutil
import subprocess
import sys
from datetime import datetime, timezone
from fractions import Fraction
from pathlib import Path
from statistics import median


TITLES = ('pinball', 'alien', 'rtype', 'zollowers')
SPEED = 'emu/cpc/bench/speed.fs'
OPTIONS = ['--6128', '--crtc', '1']
PAIRS = 10
FRAMES = 600


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def fingerprint(root, patterns):
    h = hashlib.sha256()
    for pattern in patterns:
        for path in sorted(root.glob(pattern)):
            if path.is_file():
                h.update(path.relative_to(root).as_posix().encode())
                h.update(sha(path).encode())
    return h.hexdigest()


def version(root):
    root = root.resolve()
    if not (root / SPEED).is_file():
        raise ValueError(f'missing {root / SPEED}')
    head = None
    if (root / '.git').exists():
        head = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=root, text=True).strip()
    return dict(root=str(root), head=head, roms=fingerprint(root, ['emu/cpc/roms/*']),
                benchmark=fingerprint(root, ['emu/cpc/bench/*.fs', 'emu/cpc/tests/ppm.fs']),
                sources=fingerprint(root, ['emu/cpc/*.fs', 'emu/z80/*.fs']))


def power_plan(label):
    if label:
        return label
    if os.name == 'nt':
        result = subprocess.run(['powercfg', '/getactivescheme'], capture_output=True)
        guid = re.search(rb'[0-9a-fA-F-]{36}', result.stdout)
        if result.returncode == 0 and guid:
            return guid.group().decode()
    raise ValueError('specify --power with the power settings for this run')


def environment(args):
    sigma = shutil.which(args.sigma)
    if not sigma:
        raise ValueError(f'cannot find {args.sigma}')
    sigma = Path(sigma).resolve()
    old, new = version(args.old), version(args.new)
    if old['roms'] != new['roms']:
        raise ValueError('different ROM sets')
    if old['benchmark'] != new['benchmark']:
        raise ValueError('different benchmark scripts')
    return dict(old=old, new=new, sigma=str(sigma), sigma_sha256=sha(sigma),
                sigma_version=subprocess.check_output([str(sigma), '--version'], text=True).strip(),
                machine=platform.node(), cpu=platform.processor(), system=platform.platform(),
                power=power_plan(args.power), options=OPTIONS, frames=FRAMES)


def inputs(items):
    result = {}
    for item in items:
        title, _, name = item.partition('=')
        if title not in TITLES or not name or title in result:
            raise ValueError(f'expected a unique TITLE=FILE for {", ".join(TITLES)}')
        path = Path(name).resolve(strict=True)
        result[title] = dict(path=str(path), sha256=sha(path))
    return result


def measure(env, side, title, section, path, timeout):
    cmd = [env['sigma'], SPEED, *OPTIONS]
    if section == 'play':
        cmd.extend(['--scene', title])
    cmd.append(path)
    result = subprocess.run(cmd, cwd=env[side]['root'], capture_output=True,
                            text=True, errors='replace', timeout=timeout)
    matches = re.findall(r'^BENCH us= *(\d+) +pc= *(\d+) *$', result.stdout, re.M)
    if result.returncode or len(matches) != 1 or 'stopped:' in result.stdout:
        raise ValueError(f'{title}/{section} {side} failed ({result.returncode}): '
                         f'{result.stdout[-400:]} {result.stderr[-400:]}')
    us, pc = map(int, matches[0])
    if us <= 0 or pc > 65535:
        raise ValueError(f'invalid measurement: us={us} pc={pc}')
    return dict(us=us, pc=pc)


def save(path, data):
    tmp = path.with_suffix('.tmp')
    tmp.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    tmp.replace(path)


def summary(rows, baseline):
    ratios = [Fraction(row['new']['us'], row['old']['us']) for row in rows]
    ratio = median(ratios)
    old, new = (median(r[side]['us'] for r in rows) / FRAMES for side in ('old', 'new'))
    stats = dict(old_us_per_frame=old, new_us_per_frame=new, ratio=float(ratio),
                 new_speed=19968 / new, within_3_percent=ratio <= Fraction(103, 100))
    if baseline:
        noise = sorted(abs(x - 1) for x in ratios)[8]
        stats.update(noise=float(noise), stable=noise < Fraction(3, 100))
    return stats


def report(data):
    env = data['environment']
    baseline = env['old']['root'] == env['new']['root']
    complete = {}
    for key, rows in data['pairs'].items():
        if len(rows) == PAIRS:
            stats = summary(rows, baseline)
            complete[key] = stats
            print(key, json.dumps(stats))
    result = dict(complete=complete)
    if all(f'{t}/fixed' in complete for t in TITLES):
        fixed = [complete[f'{t}/fixed'] for t in TITLES]
        result['fixed_geomean'] = math.prod(s['ratio'] for s in fixed) ** 0.25
        result['fixed_target_met'] = all(s['new_speed'] >= 2.5 for s in fixed)
        if baseline:
            result['fixed_max_noise'] = max(s['noise'] for s in fixed)
    if len(complete) == 2 * len(TITLES):
        result['all_within_3_percent'] = all(s['within_3_percent'] for s in complete.values())
        if baseline:
            result['all_stable'] = all(s['stable'] for s in complete.values())
    return result


def run(args):
    path = args.out / 'pairs.json'
    env, selected = environment(args), inputs(args.input)
    if path.exists():
        data = json.loads(path.read_text(encoding='utf-8'))
        if env != data['environment']:
            raise ValueError('environment or source changed; choose another --out')
    else:
        data = dict(environment=env, inputs={}, pairs={})
    for title, file in selected.items():
        if data['inputs'].setdefault(title, file) != file:
            raise ValueError(f'input changed for {title}; choose another --out')
    args.out.mkdir(parents=True, exist_ok=True)
    sections = ('fixed', 'play') if args.section == 'both' else (args.section,)
    count = 0
    for section in sections:
        for title, file in selected.items():
            key = f'{title}/{section}'
            rows = data['pairs'].setdefault(key, [])
            while len(rows) < PAIRS and (args.limit is None or count < args.limit):
                order = ['old', 'new'] if len(rows) % 2 == 0 else ['new', 'old']
                row = dict(start=datetime.now(timezone.utc).isoformat(), order=order)
                print(f'{key} {len(rows)+1}/{PAIRS} {order}', flush=True)
                for side in order:
                    row[side] = measure(env, side, title, section, file['path'], args.timeout)
                if row['old']['pc'] != row['new']['pc'] or (rows and row['old']['pc'] != rows[0]['old']['pc']):
                    raise ValueError(f'{key} end PC mismatch: {row}')
                if environment(args) != env or sha(Path(file['path'])) != file['sha256']:
                    raise ValueError('environment, source or input changed during measurement')
                rows.append(row)
                save(path, data)
                print(f"old {row['old']['us']} us new {row['new']['us']} us PC {row['old']['pc']:04X}", flush=True)
                count += 1
    save(args.out / 'summary.json', report(data))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--old', type=Path, required=True, help='reference repository root')
    parser.add_argument('--new', type=Path, required=True, help='candidate repository root')
    parser.add_argument('--out', type=Path, required=True, help='local result directory under .work/')
    parser.add_argument('--input', action='append', required=True, metavar='TITLE=FILE',
                        help='repeat for ' + ', '.join(TITLES))
    parser.add_argument('--section', choices=('fixed', 'play', 'both'), default='both')
    parser.add_argument('--sigma', default='sigma')
    parser.add_argument('--power', help='power settings (default on Windows: active power scheme GUID)')
    parser.add_argument('--limit', type=int, help='maximum number of additional pairs this invocation')
    parser.add_argument('--timeout', type=int, default=600, help='seconds per run (default 600)')
    args = parser.parse_args()
    if args.timeout <= 0 or (args.limit is not None and args.limit <= 0):
        parser.error('--timeout and --limit must be positive')
    try:
        run(args)
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        sys.exit(f'benchmark failed: {exc}')


if __name__ == '__main__':
    main()
