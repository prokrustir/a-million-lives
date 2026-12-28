"""Packs web/ and the engine into a single page, dist/index.html, that works from a link or as a file."""
import base64, json, pathlib
root = pathlib.Path(__file__).parent
web = root / 'web'
read = lambda n: (web / n).read_text(encoding='utf8')
wasm = base64.b64encode((root / 'target/wasm32-unknown-unknown/release/realm.wasm').read_bytes()).decode()
details = 'const DETAILS = ' + json.dumps(read('details.txt'), ensure_ascii=False) + ';\nconst SCENES = ' + json.dumps(read('scenes.txt'), ensure_ascii=False) + ';\n'
worker = details + read('speech.js') + "SPEECH.learn(LANG === 'pl' ? POLISH : '');\n" + '\n'.join(read(f + '.js') for f in ['names', 'engine', 'game', 'actions', 'events', 'careers', 'more', 'bonds', 'making', 'town', 'ages', 'bio', 'own', 'lessons', 'views', 'court', 'votes', 'estate', 'dark', 'worker'])
polish = read('polish.txt') + read('polish.html.txt')
assert '</script' not in polish
assert '</script' not in worker
page = read('page.html').replace('/*STYLE*/', read('style.css')).replace('/*WORKER*/', worker).replace('/*POLISH*/', polish).replace('/*WASM*/', wasm).replace('/*UI*/', 'const LAND = ' + json.dumps(read('land.glsl')) + ';\nconst UNITS = ' + json.dumps(read('units.txt')) + ';\nconst STYLES = ' + json.dumps(read('styles.txt')) + ';\n' + '\n'.join(read(f) for f in ['units.js', 'speech.js', 'portrait.js', 'scenery.js', 'map.js', 'extras.js', 'lands.js', 'ui.js']))
(root / 'dist').mkdir(exist_ok=True)
(root / 'dist/index.html').write_text(page, encoding='utf8')
print('dist/index.html', len(page) // 1024, 'KB')
