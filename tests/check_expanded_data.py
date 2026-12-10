from urllib.request import Request,build_opener,HTTPCookieProcessor
from urllib.error import HTTPError
from http.cookiejar import CookieJar
from decimal import Decimal
from datetime import date
import sys,json
base=sys.argv[1].rstrip('/')
def get(path,session=None,body=None):
    client=session or build_opener()
    try:
        with client.open(Request(base+path,data=json.dumps(body).encode() if body is not None else None,headers={'Content-Type':'application/json'} if body is not None else {}),timeout=12) as r:
            data=r.read(); return json.loads(data,parse_float=Decimal) if data else None
    except HTTPError as e: return e.code
students=get('/api/students'); groups=get('/api/groups'); assert len(students)==64 and len(groups)==12,(students,groups)
now = date.today()
months = [f'{n//12:04}-{n%12+1:02}' for n in range(now.year*12+now.month-4,now.year*12+now.month)]
for month in months:
    b=get('/api/billing?month='+month); r=get('/api/reports/monthly?month='+month)
    for k in ('expected','collected','outstanding'):
        assert b[k]==r[k] and r[k]==sum(g[k] for g in r['byGroup']),(month,k,r[k],sum(g[k] for g in r['byGroup']))
    assert len(r['byMethod'])==3 and r['collected']==sum(m['total'] for m in r['byMethod'])
    assert r['expected']==r['collected']+r['outstanding'] and r['attendance']['records']>0 and r['topAbsentees']
    assert len(b['rows'])==sum(b[k] for k in ('paidCount','partialCount','unpaidCount'))
    print(month,len(b['rows']),*[b[k] for k in ('expected','collected','outstanding')],r['attendance']['records'],r['newStudents'])
for group in groups:
    a=get('/api/attendance?groupId='+str(group['id'])); assert a['date']==a['recentDates'][0] and len(a['recentDates'])>=8 and all(r['status'] for r in a['rows'])
assert get('/api/practice/state')==401
counts={}
sessions={}
for role in ('Manager','Reception','Guardian'):
    session=build_opener(HTTPCookieProcessor(CookieJar())); sessions[role]=session
    assert get('/api/practice/start',session,{'role':role})=={'role':role}
    s=get('/api/practice/state',session); counts[role]={k:len(v) for k,v in s.items() if isinstance(v,list)}
    assert all(v>=2 for k,v in counts[role].items() if k!='students'),counts
    if role=='Guardian': assert set(s)=={'role','students','attendance','exams'} and len(s['students'])==1 and all(r['name']==s['students'][0]['name'] for r in s['attendance']+s['exams']); assert get('/api/practice/edit/students',session,{'id':0,'name':'اختبار'})==403
    else: assert len(s['students'])==64 and len(s['payments'])==7 and len(s['whatsapp'])==5 and ('teachers' in s)==(role=='Manager')
    if role=='Reception': assert get('/api/practice/edit/groups',session,{'id':0,'name':'اختبار'})==403
m=sessions['Manager']; first=get('/api/practice/state',m)['students'][0]; assert get('/api/practice/edit/students',m,{'id':first['id'],'name':'طالب اختبار مؤقت','detail':'تجربة'}) is None; assert get('/api/practice/state',m)['students'][0]['name']!='' and get('/api/practice/state',m)['students'][0]['name']=='طالب اختبار مؤقت'; assert get('/api/practice/state',sessions['Reception'])['students'][0]==first
assert get('/api/practice/edit/flags',m,{'id':0,'name':'whatsapp','detail':'off'}) is None
assert 'whatsapp' not in get('/api/practice/state',m) and get('/api/practice/edit/whatsapp',m,{'id':0,'name':'اختبار'})==403
assert get('/api/practice/leave',m,{}) is None and get('/api/practice/state',m)==401
assert get('/api/billing/generate?month=2026-12',None,{})==403
print(counts)
