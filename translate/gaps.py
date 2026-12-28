"""Lists every text of both versions that has no Polish yet."""
import pathlib; HERE=pathlib.Path(__file__).resolve().parent; ROOT=HERE.parent
import glob,re,lex
norm=lambda t:t.replace('’',"'")
have=set()
for l in open(f'{ROOT}/data/polish.txt'):
    a=l.rstrip('\n').split('\t'); have.add(norm(a[0].lstrip('=') ).replace('\\n','\n'))
html={norm(l.split('\t')[0]).replace('\\n','\n') for l in open(f'{ROOT}/web/web/polish.html.txt')}
def texty(t): return bool(re.search(r'[A-Za-z]{2}',re.sub(r'\{\d+\}','',t))) and (' ' in re.sub(r'\{\d+\}','X',t).strip() or re.match(r'^[A-Z{].*[a-z.!?]',t))
seen={}
def go(files,js):
    for p in files:
        n=p.split('/')[-1]
        if n in('names.js','portrait.js','map.js','scenery.js','Portrait.cs','Speech.cs','speech.js','lex.js'): continue
        s=open(p).read()
        for a,b,t,e,d,k in lex.literals(s,js):
            if not texty(t): continue
            t=norm(t)
            if js and re.search(r'<[a-z/]',t):
                for q in re.split(r'<[^>]*>',t):
                    q=re.sub(r'\s+',' ',q).strip(); m={}
                    for x in re.findall(r'\{(\d+)',q): m.setdefault(x,str(len(m)))
                    q=re.sub(r'\{(\d+)',lambda z:'{'+m[z[1]],q)
                    if re.search('[A-Za-z]{2}',re.sub(r'\{\d+\}','',q)) and q not in html and q not in have: seen.setdefault('H '+q,(n,[]))
            elif t not in have and (not js or t not in html): seen.setdefault(t,(n,[re.sub(r'\s+',' ',x)[:50] for x in e]))
go(sorted(glob.glob(f'{ROOT}/game/*.cs')+glob.glob(f'{ROOT}/ui/*.cs')),False); go(sorted(glob.glob(f'{ROOT}/web/web/*.js')),True)
last=''
for t,(n,e) in seen.items():
    if n!=last: print('##',n); last=n
    print(t.replace('\n','\\n')+(f"  «{' ; '.join(e)}»" if e else ''))
