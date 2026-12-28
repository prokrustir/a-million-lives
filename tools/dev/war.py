exec(open(__file__.replace('war.py','king.py')).read().split('t=newlife(); print')[0])
import random; random.seed(11)
t=newlife(); t=u('open',page='deeds')[1]; print(t[:1800]); t=u('open',page='realm')[1]; print('#####',t[:2600]); 

def realm(): return u('open',page='realm')[1]
i=0; n=0; land=''
for r in range(30):
    t=realm(); w=[k for k,s in C(t) if s in('War ·','War')]
    if not w: break
    if r>=len(w): break
    ok,t=u('press',control=w[r])
    if 'do not touch' in t: continue
    print('##### WAR',t[:420]); 
    if '== Realm' not in t: ks=C(t); ok,t=u('press',control=ks[0][0]); print('  ->',t[:300])
    t=realm(); t=u('press',control=pick(t,'Call the levies'))[1]; print('  levies ->',t[:260]); t=realm(); t=u('press',control=pick(t,'Seek battle'))[1]; print([s for k,s in C(t) if 'Keep back' in s or 'Seek' in s])
    break
for i in range(60):
    ok,t=u('wait',months=1)
    if 'The enemy: ' in t: print('##### BATTLE',i,t[:1500]); break
    if not ok:
        t=u('open',page='life')[1]
        if 'The enemy: ' in t: print('##### BATTLE',i,t[:1500]); break
        ks=[k for k,s in C(t.split('Health · ')[0]) if 'not now' not in s]
        if ks: t=u('press',control=ks[0],text='Ada')[1]
print(i,t[:300]); t=u('open',page='life')[1]; t=u('press',control=pick(t,'Hair, clothes'))[1]; print(t[:900])
