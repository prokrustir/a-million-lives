import json,urllib.request,random,re,sys,time,collections
def u(n,**a):
    r=urllib.request.Request('http://localhost:7707/call/'+n,json.dumps(a).encode(),{'Content-Type':'application/json'})
    try: d=json.load(urllib.request.urlopen(r,timeout=100))
    except urllib.error.HTTPError as e: d=json.load(e)
    return d['ok'],d['text']
random.seed(int(sys.argv[1])); end=time.time()+float(sys.argv[2]); bad=collections.Counter(); seen=collections.Counter(); deaths=0; n=0; last=''; dates=set(); big=0; slow=0
ok,t=u('open',page='find')
def nums(t): return [(int(a),b) for a,b in re.findall(r'\[(\d+)\] ([^\[]*)',t)]
while time.time()<end:
    n+=1; r=random.random(); N=nums(t); lines=t.split('\n'); big=max(big,len(t)); t0=time.time()
    if r<.55 and N:
        k,w=random.choice(N); act=('press',k,w[:50])
        if w.startswith('list:'): o=re.search(r'\(of: (.*)\)',w); v=random.choice(o[1].split(' | ')) if o else 'x'; ok,t=u('set',control=k,value=v); act=('set',k,w[:30],v)
        elif w.startswith('field:'): ok,t=u('set',control=k,value=random.choice(['Anna','30','zz','','12']))
        else: ok,t=u('press',control=k,text=random.choice(['','Bolko']))
    elif r<.75: act=('wait',); ok,t=u('wait',months=random.choice([1,1,3,12]))
    elif r<.95: p=random.choice('life deeds people family market realm world find menu back faith person town province god'.split()); act=('open',p); ok,t=u('open',page=p,name=random.choice(['','a','Arddara','Hearth']) if p in('faith','person','town','province','realm') else '')
    else: act=('map',); ok,t=u('map')
    slow=max(slow,time.time()-t0)
    if not ok: bad[t.split('\n')[0][:110]]+=1
    if 'wrong inside' in t: print('!!',act,t[:300])
    m=re.search(r'^(.*?) · .*?(\w+ \d{4})',t); 
    if m and m[1]!=last and not m[1].startswith('A world'): last=m[1]
    for w in re.findall(r'== (.*?) ==',t): seen[w]+=1
    d=re.search(r'(January|July) (\d{4})',t); 
    if d: dates.add(int(d[2]))
    if len(sys.argv)>3 and n%int(sys.argv[3])==0: print('#####',n,act,ok); print(t[:2500])
print(n,'steps, years',min(dates or[0]),max(dates or[0]),'longest',big,'slowest %.1f'%slow); print(bad.most_common(25)); print(seen.most_common(30))
