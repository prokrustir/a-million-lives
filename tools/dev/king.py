import json,urllib.request,random,re,sys,time,collections
exec(open(__file__.replace('king.py','bot.py')).read().split('random.seed')[0])
random.seed(int(sys.argv[1])); end=time.time()+float(sys.argv[2]); c=collections.Counter(); C=lambda t:[(int(a),b.strip()) for a,b in re.findall(r'\[(\d+)\] ([^\[]*)',t)]
def pick(t,w): return next((k for k,s in C(t) if s.startswith(w)),0)
def newlife():
    ok,t=u('open',page='find'); k=next(int(m) for m in re.findall(r'\[(\d+)\] list: [^\[]*A county or a crown',t)); ok,t=u('set',control=k,value='A crown'); ok,t=u('press',control=pick(t,'Search')); ks=[k for k,s in C(t) if 'ruler of' in s]
    ok,t=u('press',control=random.choice(ks)); return u('press',control=pick(t,'Live this life'))[1]
t=newlife(); print(t[:900]); heads=[]; months=0; shown=0; k0=0
while time.time()<end:
    ok,t=u('wait',months=random.choice([1,2,6])); months+=1
    h=t.split('\n')[0] if ok else t.split('\n')[2] if len(t.split('\n'))>2 else ''
    if not heads or heads[-1]!=h.split(',')[0]: heads.append(h.split(',')[0])
    if ok and random.random()<.5:
        d=u('open',page='deeds')[1]; ks=[k for k,s in C(d) if 'not now' not in s and not s.startswith(('list','field','box'))]
        if ks: ok,t=u('press',control=random.choice(ks),text='Bolko'); c['deed '+str(ok)]+=1
        for _ in range(2):
            if '[1] Back' in t: u('open',page='back')
        t2=u('look')[1]
        if 'window' in t2: u('open',page='back')
        continue
    if ok: continue
    m=t.split('\n')[0]; c[m]+=1; ok,t=u('open',page='back' if 'window' in m else 'life')
    body=t.split('Health · ')[0]; ks=[(k,s) for k,s in C(body) if 'not now' not in s and not s.startswith(('list','field'))]
    if 'over' in m or not ks:
        if shown<2: shown+=1; print('=== DEATH?',m,'\n',t[:1500])
        if not ks: t=newlife(); c['new']+=1; continue
    if ks:
        k,s=random.choice(ks) if 'over' not in m else ks[0]
        ok,t=u('press',control=k,text='Bolko'); c['answer '+str(ok)]+=1
        if not ok: c[t.split('\n')[0]]+=1
        if '[1] Back' in t: u('open',page='back')
print(months,c.most_common(20)); print(heads)
