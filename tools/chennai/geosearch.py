"""Fetch geotagged Wikipedia articles near Chennai via the MediaWiki API."""
from pathlib import Path
import requests,json,time
out=Path('.local/wikigeo.json')
places={}
session=requests.Session()
session.headers.update({'User-Agent':'Vroom-ChennaiAtlas/0.1 (local city geography research)'})
for lat in (12.9,13.013,13.126,13.239):
    for lon in (80.067,80.185,80.285):
        params=dict(action='query',list='geosearch',gscoord=f'{lat}|{lon}',gsradius=10000,gslimit=500,format='json')
        for attempt in range(3):
            try:
                r=session.get('https://en.wikipedia.org/w/api.php',params=params,timeout=18)
                r.raise_for_status()
                for p in r.json()['query']['geosearch']:
                    places[p['pageid']]=[p['title'],p['lon'],p['lat']]
                print(len(places),flush=True)
                out.write_text(json.dumps(places),encoding='utf8')
                break
            except (ValueError,KeyError,requests.RequestException) as e:
                print(e,flush=True);time.sleep(5)
        time.sleep(1)
