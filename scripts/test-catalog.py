import json, time, urllib.request, urllib.error
base='http://127.0.0.1:5100/api/v1/properties'
def get(query,expected=200):
    try:
        with urllib.request.urlopen(base+query,timeout=15) as response:
            assert response.status==expected
            return json.load(response)
    except urllib.error.HTTPError as e:
        assert e.code==expected,(query,e.code)
for _ in range(45):
    try:
        if get('/1'):break
    except urllib.error.URLError:time.sleep(1)
else: raise RuntimeError('API unavailable')
assert get('/1')['price']==8500000
assert [h['id'] for h in get('?city=Vijayawada&beds=3&max=8500000')['homes']]==[2,1]
assert not get('?city=missing')['homes']
assert [h['id'] for h in get('?kind=House&locality=Patamata')['homes']]==[1,4]
a=get(''); b=get('?page=1')
assert a['hasMore'] and not b['hasMore']
assert len(set(h['id'] for h in a['homes']+b['homes']))==12
get('?page=-1',400)
get('/99999',404)
get("/99",404)
