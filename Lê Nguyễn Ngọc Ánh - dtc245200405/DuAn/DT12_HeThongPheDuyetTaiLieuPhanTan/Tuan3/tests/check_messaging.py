"""Run after starting RabbitMQ, Document.Api and Notification.Service (week 3)."""
import datetime, json, sys, time, urllib.request

api=sys.argv[1].rstrip('/') if len(sys.argv)>1 else 'http://localhost:5200'
notifications=sys.argv[2].rstrip('/') if len(sys.argv)>2 else 'http://localhost:5201'
def get(url):
    with urllib.request.urlopen(url,timeout=5) as r: return json.load(r)
def post(path,data):
    req=urllib.request.Request(api+path,data=json.dumps(data).encode(),headers={'Content-Type':'application/json'},method='POST')
    with urllib.request.urlopen(req,timeout=5) as r: return json.load(r)
profile=get(api+'/')['profile']
creator='messaging.'+str(datetime.datetime.now(datetime.timezone.utc).timestamp())
approver='reviewer.'+creator
doc=post('/documents',dict(title='Messaging integration',content='Document for RabbitMQ delivery integration checks.',creator=creator,approver=approver,category={'Thinh':'QuyTrinh','Duy':'HoSo','Anh':'BaoCao'}[profile],dueAt='2099-12-01T00:00:00Z'))
post('/documents/'+doc['id']+'/submit',{'actor':creator})
post('/documents/'+doc['id']+'/approve',{'actor':approver})
for recipient in [creator,approver]:
    deadline=time.monotonic()+30
    while True:
        inbox=get(notifications+'/notifications?recipient='+recipient)
        own=[n for n in inbox if n['documentId']==doc['id']]
        if {'Submitted','Approved'} <= {n['status'] for n in own}: break
        if time.monotonic()>deadline: raise AssertionError('No broker delivery for '+recipient)
        time.sleep(.5)
    assert len(own)==2,own
    assert len({n['eventId'] for n in own})==2
assert get(notifications+'/notifications?recipient=unrelated.integration.user')==[]
print(json.dumps(dict(passed=True,documentId=doc['id'],recipients=[creator,approver],states=['Submitted','Approved']),indent=2))
