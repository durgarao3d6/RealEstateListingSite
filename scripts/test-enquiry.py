from concurrent.futures import ThreadPoolExecutor
from urllib.request import urlopen,Request
from urllib.error import HTTPError
import json,uuid
def send(route,body,expected=200):
    req=Request('http://127.0.0.1:5100/requests/'+route,json.dumps(body).encode(),{'Content-Type':'application/json','X-Logili':'1'})
    try:
        with urlopen(req,timeout=15) as response:
            assert response.status==expected
            return json.load(response)
    except HTTPError as err:
        assert err.code==expected,(route,err.code)
payload=dict(scope=send('form',{})['scope'],key=str(uuid.uuid4()),buyer='Fictional buyer',contact='local@example.invalid',permission=True,homeId=1)
send('submit',dict(payload,permission=False),400)
send('submit',dict(payload,homeId=99),404)
with ThreadPoolExecutor(4) as pool:
    results=list(pool.map(lambda _:send('submit',payload),range(4)))
assert len({r['receipt'] for r in results})==1 and not results[0]['verified']
send('submit',dict(payload,homeId=2),409)
assert send('submit',dict(payload,key=str(uuid.uuid4())))!=results[0]
