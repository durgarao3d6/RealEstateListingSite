from urllib.request import build_opener, HTTPCookieProcessor, Request
from urllib.error import HTTPError, URLError
import json, uuid, time, subprocess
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
def sessions(query=''):
    with open('.env') as f:
        key=next(line.strip().split('=',1)[1] for line in f if line.startswith('BRIDGE_KEY='))
    return json.load(client.open(Request(url+'internal/sessions'+query,headers={'X-Bridge':key})))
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
assert len(sessions('?session='+sid)[0]['events'])==1
# Simulate the passage of 31 minutes in this isolated test fixture only.
sql=f"UPDATE tracking.Sessions SET Started=DATEADD(minute,-31,Started), LastSeen=DATEADD(minute,-31,LastSeen) WHERE Id='{uuid.UUID(sid)}'"
subprocess.run(['docker','compose','exec','-T','db','bash','-c',
    'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d LogiliTracking -Q "$1"',
    'clock',sql],check=True)
post('record',dict(view,eventId=str(uuid.uuid4())),202)
assert sessions()[0]['returningBrowser'] and sessions()[0]['id']!=sid
post('withdraw')
post('record',view,401)
assert all(s['id']!=sid for s in sessions())
