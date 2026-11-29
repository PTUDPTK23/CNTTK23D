"""Integration checks; run against the API of one snapshot. No third-party Python packages."""
import concurrent.futures, datetime, json, sys, urllib.request, urllib.error

base=sys.argv[1].rstrip('/') if len(sys.argv)>1 else 'http://localhost:5200'
checks=[]
def call(method,path,data=None):
    body=json.dumps(data).encode() if data is not None else None
    req=urllib.request.Request(base+path,data=body,method=method,headers={'Content-Type':'application/json'})
    try: response=urllib.request.urlopen(req,timeout=10)
    except urllib.error.HTTPError as e: response=e
    with response:
        raw=response.read()
        try: result=json.loads(raw) if raw else None
        except ValueError: result=raw.decode(errors='replace')
        return response.status,result,response.headers

def expect(label,response,code):
    actual=response[0]
    if actual!=code: raise AssertionError(f'{label}: expected {code}, got {actual}: {response[1]}')
    checks.append({'check':label,'expected':code,'actual':actual,'passed':True})
    return response[1]

info=expect('health',call('GET','/'),200)
profile=info['profile']
kind={'Thinh':'QuyTrinh','Duy':'HoSo','Anh':'BaoCao'}[profile]
data=dict(title='Integration test document',content='Document content prepared for integration workflow checks.',creator='integration.creator',approver='integration.approver',category=kind,dueAt=(datetime.datetime.now(datetime.timezone.utc)+datetime.timedelta(days=1)).isoformat())
created_response=call('POST','/documents',data)
created=expect('create returns 201',created_response,201)
id=created['id']
assert created_response[2]['Location']==f'/documents/{id}'
assert created['status']=='Draft' and len(created['history'])==1
expect('read by id',call('GET',f'/documents/{id}'),200)
expect('missing document',call('GET','/documents/00000000-0000-0000-0000-000000000000'),404)
expect('missing fields',call('POST','/documents',{'title':''}),400)
expect('self approval rejected',call('POST','/documents',dict(data,approver=data['creator'])),400)
expect('unknown category',call('POST','/documents',dict(data,category='Unknown')),400)
expect('cannot approve Draft',call('POST',f'/documents/{id}/approve',{'actor':data['approver']}),409)
expect('wrong submit actor',call('POST',f'/documents/{id}/submit',{'actor':'other'}),403)
expect('submit',call('POST',f'/documents/{id}/submit',{'actor':data['creator']}),200)
expect('submit twice',call('POST',f'/documents/{id}/submit',{'actor':data['creator']}),409)
expect('reject requires reason',call('POST',f'/documents/{id}/reject',{'actor':data['approver'],'reason':''}),400)
expect('wrong approver',call('POST',f'/documents/{id}/approve',{'actor':data['creator']}),403)
approved=expect('approve',call('POST',f'/documents/{id}/approve',{'actor':data['approver']}),200)
assert approved['status']=='Approved' and len(approved['history'])==3
expect('approve twice',call('POST',f'/documents/{id}/approve',{'actor':data['approver']}),409)
listing=expect('filter status and approver',call('GET','/documents?status=Approved&approver=integration.approver'),200)
assert id in [d['id'] for d in listing] and all(d['status']=='Approved' for d in listing)
expect('invalid filter',call('GET','/documents?status=Unknown'),400)
second=expect('create rejection branch',call('POST','/documents',data),201)
id2=second['id']
expect('submit rejection branch',call('POST',f'/documents/{id2}/submit',{'actor':data['creator']}),200)
rejected=expect('reject with reason',call('POST',f'/documents/{id2}/reject',{'actor':data['approver'],'reason':'Need to supplement the required information.'}),200)
assert rejected['status']=='Rejected' and len(rejected['history'])==3
expect('resubmit policy',call('POST',f'/documents/{id2}/submit',{'actor':data['creator']}),200 if profile=='Anh' else 409)
third=expect('create concurrent branch',call('POST','/documents',data),201)
id3=third['id']
expect('submit concurrent branch',call('POST',f'/documents/{id3}/submit',{'actor':data['creator']}),200)
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
    responses=list(pool.map(lambda _:call('POST',f'/documents/{id3}/approve',{'actor':data['approver']}),range(2)))
assert sorted(r[0] for r in responses)==[200,409],responses
checks.append(dict(check='concurrent approval only one succeeds',passed=True))
if profile=='Duy':
    expect('due date mandatory',call('POST','/documents',dict(data,dueAt=None)),400)
    expect('past due date invalid',call('POST','/documents',dict(data,dueAt='2020-01-01T00:00:00Z')),400)
if profile=='Anh':
    expect('content at least 20 characters',call('POST','/documents',dict(data,content='short')),400)
    expect('reject reason at least 10 characters',call('POST',f'/documents/{id2}/reject',{'actor':data['approver'],'reason':'short'}),400)
result={'profile':profile,'week':info['week'],'checks':checks,'approvedId':id,'checkedAt':datetime.datetime.now(datetime.timezone.utc).isoformat()}
print(json.dumps(result,ensure_ascii=True,indent=2))
