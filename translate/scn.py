import pathlib; HERE=pathlib.Path(__file__).resolve().parent; ROOT=HERE.parent
import re,json
en=[];pl=[]
skip=False
for l in open(f'{ROOT}/data/scenes.txt'):
    l=l.rstrip('\n')
    if not l.strip() or l[0]=='#' or l[0]=='@': continue
    en.append(l)
pl=[l.rstrip('\n') for l in open(f'{HERE}/scenes.pl') if l.strip()]
out={}
bad=0
assert len(en)==len(pl),(len(en),len(pl))
for a,b in zip(en,pl):
    if (a[0]=='-')!=(b[0]=='-'): print('MIS',a[:60],'//',b[:60]); bad+=1; break
    if a[0]!='-':
        x=[s.strip() for s in a.split(' | ')];y=[s.strip() for s in b.split(' | ')]
    else:
        deed=None
        if ' ~ ' in b: b,deed=b.split(' ~ ')
        f=[s.strip() for s in a[1:].split(' | ')]
        x=[re.sub(r' \? \w+ \d+$','',f[0])]+f[2::2]; y=[s.strip() for s in b[1:].split(' | ')]
        d=[m for e in f[1::2] for m in re.findall(r'deed (.*)$',e)]
        if bool(d)!=bool(deed): print('DEED',a[:80],d,deed)
        for q in d: out[q]=deed.strip()
    if len(x)!=len(y): print('LEN',a[:90],'//',b[:90]); bad+=1; continue
    out.update(zip(x,y))
