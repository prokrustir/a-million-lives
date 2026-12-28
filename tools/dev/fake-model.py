import json,random
from http.server import *
n=0
class H(BaseHTTPRequestHandler):
    def log_message(s,*a): pass
    def do_POST(s):
        global n; n+=1; b=json.loads(s.rfile.read(int(s.headers['Content-Length'])))
        open('/tmp/fake-model.log','a').write(json.dumps({'n':n,'path':s.path,'model':b['model'],'tools':len(b['tools']),'msgs':[(m['role'],len(str(m.get('content')))) for m in b['messages']][-4:],'total':len(json.dumps(b)),'last':str(b['messages'][-1].get('content'))[:150]})+'\n')
        if n==3: s.send_response(429); s.send_header('Retry-After','1'); s.end_headers(); return
        c=random.choice([('look',{}),('open',{"page":"deeds"}),('wait',{'months':1}),('press',{'control':random.randint(1,12)}),('map',{}),('screenshot',{})])
        import re; txt=str(b['messages'][-1].get('content')); N=[int(x) for x in re.findall(r'\[(\d+)\] (?!list|field|box)',txt)]
        if 'needs your answer' in txt or 'This life is over' in txt or 'dead' in txt[:400]: c=('press',{'control':random.choice(N)}) if N and '== Life' in txt or 'A window' in txt and N else ('open',{'page':'life'})
        elif random.random()<.35: c=('wait',{'months':1})
        m={'role':'assistant','content':'I shall look around first.','tool_calls':[{'id':f'c{n}','type':'function','function':{'name':c[0],'arguments':json.dumps(c[1])}}]}
        if n%7==0: m={'role':'assistant','content':'Just thinking aloud.'}
        o=json.dumps({'choices':[{'message':m,'finish_reason':'tool_calls'}]}).encode(); s.send_response(200); s.send_header('Content-Type','application/json'); s.send_header('Content-Length',str(len(o))); s.end_headers(); s.wfile.write(o)
ThreadingHTTPServer(('127.0.0.1',7799),H).serve_forever()
