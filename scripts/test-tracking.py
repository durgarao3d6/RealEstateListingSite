from urllib.request import build_opener, HTTPCookieProcessor, Request
from urllib.error import HTTPError, URLError
import json, uuid, time
url='http://127.0.0.1:5101/'
client=build_opener(HTTPCookieProcessor())
def post(action,data={},status=204):
    req=Request(url+'events/'+action,json.dumps(data).encode(),{'Content-Type':'application/json','X-Logili':'1'})
    try:
        with client.open(req,timeout=10) as response:
            assert response.status==status
            return response.read()
    except HTTPError as error:
        assert error.code==status,(action,error.code)
def sessions():
    with open('.env') as f:
        key=next(line.strip().split('=',1)[1] for line in f if line.startswith('BRIDGE_KEY='))
    return json.load(client.open(Request(url+'internal/sessions',headers={'X-Bridge':key})))
for i in range(30):
    try:
        client.open(url+'health')
        break
    except URLError: time.sleep(1)
view=dict(kind='view',eventId=str(uuid.uuid4()),homeId=1,seconds=0)
post('record',view,401)
post('allow')
post('record',view,202)
post('record',view,202)
shared=json.loads(post('share',status=200))['reference']
assert len(shared)==64 and sessions()
sid=sessions()[0]['id']
post('withdraw')
post('record',view,401)
assert all(s['id']!=sid for s in sessions())
