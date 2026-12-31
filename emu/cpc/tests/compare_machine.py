#!/usr/bin/env python3
"""Compare two CPC trees with the Z80 running. Neither tree is modified.

  python emu/cpc/tests/compare_machine.py . . --frames 4
  python emu/cpc/tests/compare_machine.py OLD NEW --model 6128 --crtc 1

Both roots need emu/cpc, emu/z80 and the same ROMs. The test driver comes
from this script's directory. Each side runs three sequences per machine:
firmware boot, power cycle into a screen writer, and snapshot restoration.
Temporary binary traces under .work/ include RAM; do not distribute them.
"""
import argparse
import shutil
import struct
import subprocess
import tempfile
from contextlib import contextmanager
from pathlib import Path


DRIVER = Path(__file__).resolve().with_name('trace_machine.fs')
MODELS = (464, 664, 6128)
PHASES = ('boot', 'screen writer', 'restored')
BLOCKS = ('interrupts', 'picture', 'PCM', 'SNA header', 'RAM', 'CPU', 'CRTC', 'AY')
CELL = struct.Struct('=Q')


@contextmanager
def trace_file(work):
    # Close before Sigma opens it, including on Windows. Keep the trace
    # directly in .work; the test needs no per-directory ACL changes.
    with tempfile.NamedTemporaryFile(dir=work, prefix='cpc_', suffix='.bin', delete=False) as f:
        path = Path(f.name)
    try:
        yield path
    finally:
        path.unlink(missing_ok=True)


def trace(root, output, sigma, model, crtc, frames):
    if not (root / 'emu/cpc/cpc.fs').is_file():
        raise ValueError(f'no emu/cpc/cpc.fs under {root}')
    command = [sigma, str(DRIVER), str(MODELS.index(model)), str(crtc), str(frames), str(output)]
    result = subprocess.run(command, cwd=root, capture_output=True, text=True, timeout=600)
    if result.returncode or not output.stat().st_size:
        raise ValueError(f'trace failed under {root}: {result.stdout}{result.stderr}')


def block(stream, where):
    header = stream.read(CELL.size)
    if len(header) != CELL.size:
        raise ValueError(f'{where}: missing block size in {stream.name}')
    size, = CELL.unpack(header)
    if size > 768 * 272:
        raise ValueError(f'{where}: invalid block size {size}')
    data = stream.read(size)
    if len(data) != size:
        raise ValueError(f'{where}: truncated data in {stream.name}')
    return data


def compare(old, new, model, frames):
    ram_size = 131072 if model == 6128 else 65536
    for phase in PHASES:
        for frame in range(1, frames + 1):
            for name in BLOCKS:
                where = f'{phase}, frame {frame}, {name}'
                a, b = block(old, where), block(new, where)
                if len(a) != len(b):
                    raise ValueError(f'{where}: sizes {len(a)} and {len(b)}')
                if a != b:
                    i = next(i for i, (x, y) in enumerate(zip(a, b)) if x != y)
                    if name == 'interrupts':
                        times = [struct.unpack_from('=q', data, i // 8 * 8)[0] for data in (a, b)]
                        events = [('raise' if t > 0 else 'ack', abs(t) - 1) for t in times]
                        raise ValueError(f'{where}: event {i//8}: {events[0]} vs {events[1]}')
                    raise ValueError(f'{where}: byte {i:#x}: {a[i]:02X} vs {b[i]:02X}')
                # Exercise the fixture even when comparing one version to itself.
                if name == 'RAM' and len(a) != ram_size:
                    raise ValueError(f'{where}: expected {ram_size} bytes')
                if phase != 'boot' and frame == 1:
                    if name == 'interrupts':
                        times = [t for t, in struct.iter_unpack('=q', a)]
                        if not any(t > 0 for t in times) or not any(t < 0 for t in times):
                            raise ValueError(f'{where}: missing raise or acknowledgement')
                    if name == 'PCM' and not any(a):
                        raise ValueError(f'{where}: no sound')
                    if phase == 'screen writer' and name == 'RAM' and not any(a[0xc000:0x10000]):
                        raise ValueError(f'{where}: screen RAM was not written')
    if old.read(1) or new.read(1):
        raise ValueError('unexpected bytes at end of trace')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('old', type=Path)
    parser.add_argument('new', type=Path)
    parser.add_argument('--sigma', default='sigma')
    parser.add_argument('--frames', type=int, default=4, help='frames per sequence (default 4)')
    parser.add_argument('--model', type=int, choices=MODELS, help='default all three')
    parser.add_argument('--crtc', type=int, choices=(0, 1), help='default both')
    args = parser.parse_args()
    sigma = shutil.which(args.sigma)
    if not sigma or args.frames < 1:
        parser.error('specify a working --sigma and a positive --frames count')
    work = Path('.work').resolve()
    work.mkdir(exist_ok=True)
    for model in MODELS if args.model is None else [args.model]:
        for crtc in (0, 1) if args.crtc is None else [args.crtc]:
            label = f'CPC {model}, CRTC {crtc}'
            try:
                with trace_file(work) as old, trace_file(work) as new:
                    for root, path in ((args.old, old), (args.new, new)):
                        trace(root, path, Path(sigma).resolve(), model, crtc, args.frames)
                    with old.open('rb') as a, new.open('rb') as b:
                        compare(a, b, model, args.frames)
            except (OSError, ValueError, subprocess.TimeoutExpired) as error:
                raise SystemExit(f'{label}: {error}') from error
            print(f'{label}: {len(PHASES) * args.frames} frames identical')


if __name__ == '__main__':
    main()
