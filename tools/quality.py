#!/usr/bin/env python3
"""Measures how complex the methods are, and fails when a change makes that worse. Uses only the analyzers that come with the .NET SDK.
  python3 tools/quality.py            compare with tools/quality/baseline.json
  python3 tools/quality.py --update   write what there is now as the new baseline
A method within the limits of tools/quality/CodeMetricsConfig.txt is fine. One beyond them must be in the baseline, and no worse than it says there."""
import json, os, re, subprocess, sys, tempfile
from pathlib import Path
from urllib.parse import unquote, urlparse

ROOT = Path(__file__).resolve().parent.parent
HOME = ROOT / 'tools' / 'quality'; BASELINE = HOME / 'baseline.json'
# rule: its name, and whether a higher number is worse
RULES = {'CA1502': ('complexity', True), 'CA1505': ('maintainability', False), 'CA1506': ('coupling', True)}

def measure():
    """Every method beyond a limit: {(metric, 'folder/Method'): [(value, file, line), ...]}, the worst first."""
    with tempfile.TemporaryDirectory() as tmp:
        log = Path(tmp) / 'build.sarif'
        # everything is compiled anew, because the analyzers say nothing about what is already built
        done = subprocess.run(['dotnet', 'build', 'MillionLives.csproj', '--no-incremental', '-v', 'q', '-nologo', '-p:EnableNETAnalyzers=true',
            f'-p:CustomAfterMicrosoftCommonTargets={HOME / "quality.targets"}', f'-p:ErrorLog={log}%2cversion=2.1'], cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        if done.returncode or not log.exists():
            print('\n'.join(l for l in done.stdout.splitlines() if ' warning ' not in l)); sys.exit('The build failed, so nothing was measured.')
        results = [r for run in json.loads(log.read_text('utf-8-sig'))['runs'] for r in run['results'] if r['ruleId'] in RULES]
    found = {}
    for r in results:
        said = re.match(r"'(.+?)' .*?'(\d+)'", r['message']['text'])
        if not said: sys.exit('This message of the analyzer is not understood: ' + r['message']['text'])
        place = r['locations'][0]['physicalLocation']; uri = place['artifactLocation']['uri']
        path = Path(unquote(urlparse(uri).path)) if uri.startswith('file:') else ROOT / unquote(uri)
        file = path.resolve().relative_to(ROOT).as_posix()
        # by folder and not by file, so that a method may move to another file of its class; methods of one name share an entry
        found.setdefault((RULES[r['ruleId']][0], f"{file.split('/')[0]}/{said[1]}"), []).append((int(said[2]), file, place['region']['startLine']))
    for metric, worse in RULES.values():
        for (m, _), l in found.items():
            if m == metric: l.sort(key=lambda v: v[0], reverse=worse)
    if not found: sys.exit('Nothing at all was measured. The rules did not reach the compiler.')
    return found

def main():
    if sys.argv[1:] not in ([], ['--update']): sys.exit(__doc__)
    found = measure()
    if sys.argv[1:]:
        out = {metric: {name: [v[0] for v in l] for (m, name), l in sorted(found.items()) if m == metric} for metric, _ in RULES.values()}
        BASELINE.write_text(json.dumps(out, indent=1).replace('[\n   ', '[').replace(',\n   ', ', ').replace('\n  ]', ']') + '\n', 'utf-8'); print(f'Wrote {BASELINE.relative_to(ROOT)}'); return
    old = json.loads(BASELINE.read_text('utf-8')); bad = []; better = 0; counts = []
    for metric, up in RULES.values():
        was = old.get(metric, {}); now = {name: l for (m, name), l in found.items() if m == metric}
        for name, l in now.items():
            before = was.get(name, [])
            for k, (value, file, line) in enumerate(l):
                if k >= len(before): bad.append((file, line, name, metric, 'within the limit', value))
                elif value != before[k] and (value > before[k]) == up: bad.append((file, line, name, metric, before[k], value))
                elif value != before[k]: better += 1
        better += sum(max(0, len(b) - len(now.get(name, []))) for name, b in was.items())
        counts.append((metric, sum(map(len, was.values())), sum(map(len, now.values()))))
    lines = ['| Methods beyond the limit | Baseline | Now |', '| --- | --- | --- |'] + [f'| {m} | {a} | {b} |' for m, a, b in counts]
    if bad: lines += ['', '| Worse than before | Metric | Was | Now |', '| --- | --- | --- | --- |'] + [f'| `{n}` {f}:{l} | {m} | {a} | {b} |' for f, l, n, m, a, b in bad]
    lines += ['', 'Make these methods simpler, or, if the change is worth it, run `python3 tools/quality.py --update` and commit the baseline.' if bad else 'Nothing has become worse.']
    if better: lines += ['', f'{better} became better. `python3 tools/quality.py --update` keeps it that way.']
    print('\n'.join(lines))
    if os.environ.get('GITHUB_STEP_SUMMARY'):
        with open(os.environ['GITHUB_STEP_SUMMARY'], 'a', encoding='utf-8') as s: s.write('## Code quality\n\n' + '\n'.join(lines) + '\n')
    if os.environ.get('GITHUB_ACTIONS'):
        for f, l, n, m, a, b in bad: print(f'::error file={f},line={l},title=Code quality::{n}: {m} was {a}, now {b}')
    sys.exit(1 if bad else 0)

main()
