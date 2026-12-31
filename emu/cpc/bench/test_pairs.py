"""Tests without Sigma or game data. Run python emu/cpc/bench/test_pairs.py."""
import argparse
import contextlib
import io
import json
import shutil
import subprocess
import unittest
import uuid
from pathlib import Path
from unittest.mock import patch

import pairs
import quick


def sample(old, new):
    return {'old': {'us': old}, 'new': {'us': new}}


class Statistics(unittest.TestCase):
    def test_median_of_ratios_and_noise_rank(self):
        # Reversing the larger timings leaves the two medians equal.
        rows = [sample(100, 101)] * 4 + [sample(101, 100)] * 4
        rows += [sample(200, 206), sample(400, 1000)]
        stats = pairs.summary(rows, True)
        self.assertEqual(stats['old_us_per_frame'], stats['new_us_per_frame'])
        self.assertEqual(stats['ratio'], 1.01)
        self.assertEqual(stats['noise'], 0.03)
        self.assertFalse(stats['stable'])
        rows[-2] = sample(200, 204)
        self.assertTrue(pairs.summary(rows, True)['stable'])

    def test_thresholds(self):
        self.assertTrue(pairs.summary([sample(100, 103)] * 10, False)['within_3_percent'])
        self.assertFalse(pairs.summary([sample(100, 104)] * 10, False)['within_3_percent'])
        self.assertEqual(pairs.summary([sample(100, 4792320)] * 10, False)['new_speed'], 2.5)


def workspace(test):
    # Inherit the workspace ACL also in Windows restricted-token sessions.
    root = Path(__file__).resolve().parents[3] / '.work' / f'pairs-{uuid.uuid4().hex}'
    root.mkdir(parents=True)
    test.addCleanup(shutil.rmtree, root)
    return root


class Workspace(unittest.TestCase):
    def test_version_includes_ppm(self):
        root = workspace(self)
        speed = root / pairs.SPEED
        speed.parent.mkdir(parents=True)
        speed.write_text('test')
        ppm = root / 'emu/cpc/tests/ppm.fs'
        ppm.parent.mkdir()
        ppm.write_text('version one')
        first = pairs.version(root)
        ppm.write_text('version two')
        self.assertNotEqual(first['benchmark'], pairs.version(root)['benchmark'])


class Quick(unittest.TestCase):
    def setUp(self):
        root = workspace(self)
        media = root / 'input'
        media.write_bytes(b'data')
        self.args = argparse.Namespace(baseline=root / 'pairs.json', out=root / 'quick.json',
                                       all=False, timeout=7)
        info = dict(roms='roms', benchmark='bench')
        self.env = dict(old=info, new=info, sigma_sha256='s', machine='m', cpu='cpu',
                        system='os', power='p', options=pairs.OPTIONS, frames=pairs.FRAMES)
        row = {side: dict(us=us, pc=5) for side, us in [('old', 300), ('new', 900)]}
        self.data = dict(environment=self.env,
                         inputs=pairs.inputs([f'{t}={media}' for t in pairs.TITLES]),
                         pairs={t+'/fixed': [row] for t in pairs.TITLES})
        pairs.save(self.args.baseline, self.data)
        stack = contextlib.ExitStack()
        self.addCleanup(stack.close)
        stack.enter_context(contextlib.redirect_stdout(io.StringIO()))
        stack.enter_context(patch.object(pairs, 'environment', return_value=self.env))
        self.measure = stack.enter_context(patch.object(pairs, 'measure'))

    def test_three_runs(self):
        self.measure.side_effect = [dict(us=u, pc=5) for u in (1200, 3000, 600)]
        quick.run(self.args)
        result = json.loads(self.args.out.read_text(encoding='utf-8'))['fixed']
        self.assertEqual(list(result), ['rtype'])
        self.assertEqual(result['rtype']['ratio'], 2)
        self.assertEqual(result['rtype']['us_per_frame'], 2)
        self.assertEqual(self.measure.call_count, 3)

    def test_all_fixed(self):
        self.args.all = True
        self.measure.return_value = dict(us=600, pc=5)
        quick.run(self.args)
        self.assertEqual([c.args[2:4] for c in self.measure.call_args_list],
                         [(t, 'fixed') for t in pairs.TITLES for _ in range(3)])

    def test_wrong_pc(self):
        self.measure.return_value = dict(us=600, pc=6)
        with self.assertRaisesRegex(ValueError, 'PC'):
            quick.run(self.args)
        self.assertFalse(self.args.out.exists())


class Runner(unittest.TestCase):
    def setUp(self):
        root = workspace(self)
        self.media = root / 'test input'
        self.media.write_bytes(b'test')
        self.args = argparse.Namespace(input=[f'alien={self.media}'], out=root / 'output',
                                       limit=1, section='both', timeout=7)
        self.env = dict(old={'root': 'old'}, new={'root': 'new'}, sigma='sigma')
        stack = contextlib.ExitStack()
        self.addCleanup(stack.close)
        stack.enter_context(contextlib.redirect_stdout(io.StringIO()))
        stack.enter_context(patch.object(pairs, 'environment', return_value=self.env))
        self.mock = stack.enter_context(patch.object(subprocess, 'run'))
        self.mock.return_value = self.output()

    @staticmethod
    def output(text='BENCH us= 6000000  pc=123  ', code=0):
        return subprocess.CompletedProcess([], code, '600 pictures...\n' + text + '\n', '')

    def read(self, name='pairs'):
        return json.loads((self.args.out / (name + '.json')).read_text(encoding='utf-8'))

    def test_resume_and_summary(self):
        pairs.run(self.args)
        self.assertFalse(self.read('summary')['complete'])
        self.assertEqual(self.mock.call_args_list[0].args[0],
                         ['sigma', pairs.SPEED, '--6128', '--crtc', '1', str(self.media)])
        self.assertEqual(self.mock.call_args.kwargs['timeout'], 7)
        self.args.input = [f'{t}={self.media}' for t in pairs.TITLES]
        self.args.limit = None
        pairs.run(self.args)
        self.assertEqual(self.mock.call_count, 160)
        self.assertEqual([c.kwargs['cwd'] for c in self.mock.call_args_list[2:22]],
                         ['old', 'new', 'new', 'old'] * 5)
        self.assertEqual(self.mock.call_args.args[0][-3:], ['--scene', 'zollowers', str(self.media)])
        self.assertEqual(self.read()['inputs']['alien']['sha256'], pairs.sha(self.media))
        stats = self.read('summary')
        self.assertEqual(len(stats['complete']), 8)
        self.assertEqual(stats['fixed_geomean'], 1)
        self.assertFalse(stats['fixed_target_met'])
        self.assertTrue(stats['all_within_3_percent'])
        pairs.run(self.args)
        self.assertEqual(self.mock.call_count, 160)

    def test_interrupted_pair_does_not_count(self):
        pairs.run(self.args)
        self.mock.side_effect = [self.output(), subprocess.TimeoutExpired(['sigma'], 7)]
        with self.assertRaises(subprocess.TimeoutExpired):
            pairs.run(self.args)
        self.assertEqual(len(self.read()['pairs']['alien/fixed']), 1)
        self.mock.side_effect = None
        pairs.run(self.args)
        self.assertEqual(self.read()['pairs']['alien/fixed'][1]['order'], ['new', 'old'])

    def test_changed_input_or_environment(self):
        pairs.run(self.args)
        self.env['power'] = 'different'
        with self.assertRaisesRegex(ValueError, 'environment'):
            pairs.run(self.args)
        del self.env['power']
        self.media.write_bytes(b'other')
        with self.assertRaisesRegex(ValueError, 'input changed'):
            pairs.run(self.args)
        self.assertEqual(self.mock.call_count, 2)

    def test_failure_and_pc_mismatch(self):
        for result in (self.output('stopped: error'), self.output(code=1),
                       self.output('BENCH us=1 pc=2\nBENCH us=1 pc=2'),
                       self.output('BENCH us=0 pc=1'), self.output('BENCH us=1 pc=65536')):
            self.mock.return_value = result
            with self.assertRaises(ValueError):
                pairs.run(self.args)
        self.mock.side_effect = [self.output(), self.output('BENCH us=1 pc=124')]
        with self.assertRaisesRegex(ValueError, 'PC mismatch'):
            pairs.run(self.args)
        self.assertFalse((self.args.out / 'pairs.json').exists())


if __name__ == '__main__':
    unittest.main()
