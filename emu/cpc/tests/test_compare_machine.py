"""Check snapshot audio against the AY model and detect picture and sound faults.

Run from the repository root with python emu/cpc/tests/test_compare_machine.py.
Only a temporary copy is changed. Use this on the reference implementation
when checking a faster version with compare_machine.py.
"""
import shutil
import struct
import subprocess
import tempfile
import unittest
from pathlib import Path

import compare_machine as machine
from ay_model import AY


ROOT = Path(__file__).resolve().parents[3]
FRAMES = 4


def copy_machine(dest):
    for name in ('cpc', 'z80', '6502'):
        source = ROOT / 'emu' / name
        target = dest / 'emu' / name
        target.mkdir(parents=True)
        for path in source.glob('*.fs'):
            shutil.copyfile(path, target / path.name)
    roms = Path('emu/cpc/roms')
    (dest / roms).mkdir()
    for path in (ROOT / roms).glob('*.ROM'):
        shutil.copyfile(path, dest / roms / path.name)


class MachineComparison(unittest.TestCase):
    def test_snapshot_audio(self):
        # Version 2, CPC 464, 64 KiB. High bits exercise the register masks.
        registers = bytes([73, 0xF1, 17, 0, 7, 2, 0xE3, 0x28, 15, 16, 12, 11, 1, 10])
        snapshot = bytearray(256 + 65536)
        snapshot[:8] = b'MV - SNA'
        snapshot[0x10] = 2
        snapshot[0x6B] = 64
        snapshot[0x5B:0x5B + len(registers)] = registers
        model = AY()
        for reg, value in enumerate(registers):
            model.write(0, reg, value)
        model.run_to(79872)
        with tempfile.TemporaryDirectory() as tmp:
            source, pcm = Path(tmp, 'test.sna'), Path(tmp, 'test.pcm')
            source.write_bytes(snapshot)
            subprocess.run(['sigma', 'emu/cpc/tests/snapshot_ay.fs', source, pcm],
                           cwd=ROOT, check=True, timeout=60)
            self.assertEqual(list(struct.iter_unpack('<hh', pcm.read_bytes())), model.samples)

    def test_faults(self):
        work = ROOT / '.work'
        work.mkdir(exist_ok=True)
        sigma = shutil.which('sigma')
        self.assertIsNotNone(sigma, 'sigma must be on PATH')
        with tempfile.TemporaryDirectory(dir=work, prefix='cpc-faults-') as tmp:
            candidate = Path(tmp)
            copy_machine(candidate)
            reference = candidate / 'reference.bin'
            actual = candidate / 'actual.bin'
            for model in machine.MODELS:
                for crtc in (0, 1):
                    with self.subTest(model=model, crtc=crtc):
                        machine.trace(ROOT, reference, sigma, model, crtc, FRAMES)
                        machine.trace(candidate, actual, sigma, model, crtc, FRAMES)
                        with reference.open('rb') as a, actual.open('rb') as b:
                            machine.compare(a, b, model, FRAMES)

                    for filename, before, after, block in FAULTS:
                        with self.subTest(model=model, crtc=crtc, fault=block):
                            path = candidate / 'emu/cpc' / filename
                            original = path.read_bytes()
                            self.assertEqual(original.count(before), 1, filename)
                            try:
                                path.write_bytes(original.replace(before, after))
                                machine.trace(candidate, actual, sigma, model, crtc, FRAMES)
                            finally:
                                path.write_bytes(original)
                            # A failed launch or a truncated trace is not a detected fault.
                            with reference.open('rb') as a, actual.open('rb') as b:
                                with self.assertRaisesRegex(ValueError, rf', {block}: byte '):
                                    machine.compare(a, b, model, FRAMES)


FAULTS = (
    # Move the write position one character right, keeping the bounds check.
    ('cpc.fs', b'BEAM-X @ DUP ROW-WIDTH', b'BEAM-X @ 1+ DUP ROW-WIDTH', 'picture'),
    # Keep the register write but skip the tone period refresh.
    ('ay.fs', b'2/ TONE-PERIOD! EXIT', b'DROP EXIT', 'PCM'),
)


if __name__ == '__main__':
    unittest.main()
