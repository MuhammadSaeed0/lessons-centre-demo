"""Run against the clean, read-only prospect build: python3 tests/check_practice.py [base-url]."""
import concurrent.futures, http.cookiejar, json, sys, urllib.error, urllib.request
base = sys.argv[1] if len(sys.argv) > 1 else 'http://127.0.0.1:5080'
def browser():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def req(op, path, code=200, data=None, method=None, headers=None):
    request = urllib.request.Request(base+path, data=None if data is None else json.dumps(data).encode(), method=method, headers=({'Content-Type':'application/json'} if data is not None else {}) | (headers or {}))
    try: r = op.open(request)
    except urllib.error.HTTPError as e: r = e
    with r:
        raw = r.read()
        assert r.status == code, (path, r.status, raw[:200])
        return json.loads(raw) if raw and 'json' in r.headers.get('Content-Type','') else raw
A,B,G,R,U=[browser() for _ in range(5)]
assert req(U,'/api/demo/options')['canWrite'] is False
assert len(req(U,'/api/students'))==64
assert len(req(U,'/api/groups'))==12
assert b'<app-root>' in req(U,'/')
for route in ('attendance','billing','report','practice'):
    assert b'<app-root>' in req(U,'/'+route)
for route in ('/api/attendance','/api/billing/payments','/api/billing/generate','/api/demo/reset'):
    req(U,route,403,{})
req(U,'/api/centre/brand',403,{},method='PUT')
req(U,'/api/practice/state',401)
req(U,'/api/practice/edit/students',401,{'id':0,'name':'blocked'})
req(U,'/api/practice/start',403,{'role':'Manager'},headers={'Sec-Fetch-Site':'cross-site'})
for b,role in ((A,'Manager'),(B,'Manager'),(G,'Guardian'),(R,'Reception')):
    assert req(b,'/api/practice/start',200,{'role':role})['role']==role
P='/api/practice/'
for feature in ('attendance','exams','whatsapp','payments','teachers','branches'):
    assert len(req(A,P+'state')[feature])>=2
    if feature in ('attendance','exams'):
        state=req(G,P+'state')
        assert len(state[feature])>=2 and all(r['name']==state['students'][0]['name'] for r in state[feature])
assert 'teachers' not in req(R,P+'state')
req(A,P+'edit/students',200,{'id':0,'name':'اختبار افتراضي','detail':'صف وهمي'})
for b,size in ((A,65),(B,64),(G,1),(R,64)):
    assert len(req(b,P+'state')['students'])==size
assert len(req(U,'/api/students'))==64
req(R,P+'edit/groups',403,{'id':0,'name':'blocked'})
req(G,P+'edit/attendance',403,{'id':0,'name':'blocked'})
assert 'groups' not in req(G,P+'state')
for feature in ('whatsapp','payments','teachers','branches','exams','attendance'):
    req(A,P+'edit/'+feature,200,{'id':0,'name':'سجل وهمي','detail':'تجربة فقط'})
    assert req(A,P+'state')[feature][-1]['name']=='سجل وهمي'
    assert not any(x['name']=='سجل وهمي' for x in req(B,P+'state')[feature])
req(A,P+'edit/flags',200,{'id':0,'name':'exams','detail':'off'})
req(A,P+'edit/exams',403,{'id':0,'name':'blocked'})
assert 'exams' in req(B,P+'state')['flags']
req(A,P+'leave',204,{})
req(A,P+'state',401)
print('Prospect build passed: shared writes denied, cookie required, role permissions, isolated sessions, feature gating, local-only simulations, logout, SPA routes.')
