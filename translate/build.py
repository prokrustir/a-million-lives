"""Builds data/polish.txt from the translation files."""
import pathlib; HERE=pathlib.Path(__file__).resolve().parent; ROOT=HERE.parent
import json,re,sys
D=f'{HERE}/'
ids=json.load(open(D+'ids.json')); out={}
def norm(t): return t.replace('’',"'")
for f in 't1 t2 t3 t4'.split():
    for l in open(D+f+'.txt'):
        l=l.rstrip('\n')
        if '|' in l:
            i,t=l.split('|',1); out[ids[int(i)][1]]=t
for l in open(D+'extra.txt'):
    l=l.rstrip('\n')
    if ' => ' in l: a,b=l.split(' => ',1); out[norm(a)]=b
# details and scenes
en=[l.strip() for l in open(f'{ROOT}/data/details.txt') if l.strip() and l[0]!='#']
pl=[l.strip() for l in open(D+'details.pl') if l.strip()]
assert len(en)==len(pl)
for a,b in zip(en,pl):
    if a[0]!='[': out[norm(a.split('|',1)[1])]=b
import runpy; sc=runpy.run_path(D+'scn.py')
assert not sc['bad']
for a,b in sc['out'].items(): out[norm(a)]=b
# html templates of the web page: piece by piece
seg={}
for l in open(D+'web.txt'):
    l=l.rstrip('\n')
    if ' => ' in l: a,b=l.split(' => ',1); seg[a]=b
web={}; miss=set()
def piece(s):
    m=re.match(r'^(\s*)(.*?)(\s*)$',s,re.S); c=re.sub(r'\s+',' ',m[2])
    if not re.search('[A-Za-z]{2}',re.sub(r'\{\d+\}','',c)): return s
    t=seg.get(c) or out.get(c) or nouns.get(c)
    if t is None: miss.add(c); return s
    return m[1]+t+m[3]
nouns={}; nl=[]
for l in open(D+'nouns.txt'):
    l=l.rstrip('\n')
    if not l: continue
    d=0; f=['']
    for c in l:
        if c=='{': d+=1
        if c=='}': d-=1
        if c=='|' and d==0: f.append('')
        else: f[-1]+=c
    nouns[f[0]]=f[1]; nl.append(f)
# the page's own pieces of text, with the gaps of each piece numbered from 0: speech.js looks them up between the tags
def renumber(k,v):
    n={}
    for x in re.findall(r'\{(\d+)',k): n.setdefault(x,str(len(n)))
    f=lambda s:re.sub(r'\{(\d+)',lambda m:'{'+n[m[1]],s)
    return f(k),f(v)
for k,v in seg.items(): web.__setitem__(*renumber(k,v))
for f,k,e in ids:
    if f=='js:ui.js' and re.search(r'<[a-z/]',k): out.pop(k,None)
if miss: print('missing',miss)
e=lambda s:s.replace('\n','\\n').replace('\t',' ')
with open(f'{ROOT}/data/polish.txt','w') as o:
    for k,v in out.items(): o.write(e(k)+'\t'+e(v)+'\n')
    for f in nl: o.write('='+'\t'.join(e(x) for x in f)+'\n')
with open(f'{ROOT}/web/web/polish.html.txt','w') as o:
    for k,v in web.items(): o.write(e(k)+'\t'+e(v)+'\n')
import shutil; shutil.copy(f'{ROOT}/data/polish.txt',f'{ROOT}/web/web/polish.txt')
# check gaps
for k,v in out.items():
    n=len(set(re.findall(r'\{(\d+)\}',k)))
    for x in re.findall(r'\{(\d+)',v):
        if int(x)>=n: print('GAP',k[:80],'=>',v[:80])
    if re.search(r'\{\??[^}]*$',v): print('OPEN',v[:80])
print(len(out),len(nl),len(web))
