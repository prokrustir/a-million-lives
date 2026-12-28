"""Finds string literals in C# and JS and turns interpolated ones into templates: "a {0} b" plus the expressions."""
import re
def literals(s, js):
    """yield (start, end, template, [expr], depth, kind)"""
    out=[]
    def scan(i, end, depth):
        prev=''
        while i<end:
            c=s[i]
            if s.startswith('//',i): 
                j=s.find('\n',i); i=end if j<0 else j; continue
            if s.startswith('/*',i): i=s.index('*/',i)+2; continue
            if js:
                if c in '\'"':
                    j=i+1
                    while s[j]!=c: j+=2 if s[j]=='\\' else 1
                    out.append((i,j+1,unesc(s[i+1:j]),[],depth,c)); i=j+1; prev='x'; continue
                if c=='`': i=interp(i,i+1,'`',depth); prev='x'; continue
                if c=='/' and (prev in '(,=:[!&|?{};\n' or prev==''):
                    j=i+1; cl=False
                    while s[j]!='/' or cl:
                        if s[j]=='\\': j+=1
                        elif s[j]=='[': cl=True
                        elif s[j]==']': cl=False
                        j+=1
                    i=j+1; prev='x'; continue
            else:
                if c=="'":
                    j=i+1
                    while s[j]!="'": j+=2 if s[j]=='\\' else 1
                    i=j+1; prev='x'; continue
                if s.startswith('$"',i): i=interp(i,i+2,'"',depth); prev='x'; continue
                if s.startswith('@"',i):
                    j=i+2
                    while s[j]!='"' or s[j+1]=='"': j+=2 if s[j]=='"' else 1
                    i=j+1; continue
                if c=='"':
                    j=i+1
                    while s[j]!='"': j+=2 if s[j]=='\\' else 1
                    out.append((i,j+1,unesc(s[i+1:j]),[],depth,'"')); i=j+1; prev='x'; continue
            if not c.isspace(): prev=c
            i+=1
        return i
    def interp(st,i,q,depth):
        t='';ex=[]
        while s[i]!=q:
            if s[i]=='\\': 
                if s[i+1]=='u': t+=chr(int(s[i+2:i+6],16)); i+=6
                else: t+=unesc(s[i:i+2]); i+=2
                continue
            if js and s.startswith('${',i) or not js and s[i]=='{' and s[i+1]!='{':
                b=i+(2 if js else 1); j=close(b); ex.append(s[b:j]); t+='{%d}'%(len(ex)-1); scan(b,j,depth+1); i=j+1; continue
            if not js and s[i] in '{}': t+=s[i]; i+=2; continue
            t+=s[i]; i+=1
        out.append((st,i+1,t,ex,depth,'$')); return i+1
    def close(i):
        d=0
        while True:
            c=s[i]
            if c in '"\'`' and (js or c=='"' or c=="'"):
                if js and c=='`' or not js and c=='"' and s[i-1]=='$':
                    i+=1
                    while s[i]!=c:
                        if s[i]=='\\': i+=2; continue
                        if js and s.startswith('${',i): i=close(i+2)+1; continue
                        if not js and s[i]=='{': i=close(i+1)+1; continue
                        i+=1
                else:
                    i+=1
                    while s[i]!=c: i+=2 if s[i]=='\\' else 1
            elif js and c=='/' and s[i-1] in '(,': 
                i+=1; cl=False
                while s[i]!='/' or cl:
                    if s[i]=='\\': i+=1
                    elif s[i]=='[': cl=True
                    elif s[i]==']': cl=False
                    i+=1
            elif c in '{([': d+=1
            elif c in '})]':
                if d==0 and c=='}': return i
                d-=1
            i+=1
    scan(0,len(s),0); return sorted(out)
def unesc(t):
    return re.sub(r'\\(u[0-9a-fA-F]{4}|.)',lambda m: chr(int(m[1][1:],16)) if m[1][0]=='u' and len(m[1])==5 else {'n':'\n','t':'\t'}.get(m[1],m[1]),t,flags=re.S)
