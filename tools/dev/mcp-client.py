import asyncio
from mcp import Client
async def go(mode):
    async with Client("http://127.0.0.1:7707/mcp",mode=mode) as c:
        t=await c.list_tools(); print(mode,[x.name for x in t.tools])
        r=await c.call_tool('look',{}); print(r.content[0].text[:160].replace('\n','|'), r.is_error if hasattr(r,'is_error') else r)
        r=await c.call_tool('press',{'control':9999}); print('err?',getattr(r,'is_error',None),r.content[0].text[:80])
        r=await c.call_tool('screenshot',{}); print([ (x.type,len(getattr(x,'data','') or '')) for x in r.content])
for m in ['auto','legacy']:
    try: asyncio.run(go(m))
    except Exception as e: import traceback; traceback.print_exc()
