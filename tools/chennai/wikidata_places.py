"""Download nearby Wikidata coordinates and English labels in a single geographic query."""
import requests,json
from pathlib import Path
query="""SELECT DISTINCT ?item ?name ?loc WHERE {
  SERVICE wikibase:around {
    ?item wdt:P625 ?loc .
    bd:serviceParam wikibase:center "Point(80.211 13.043)"^^geo:wktLiteral .
    bd:serviceParam wikibase:radius "29" .
  }
  ?item rdfs:label ?name . FILTER(LANG(?name)="en")
} LIMIT 18000"""
r=requests.get('https://query.wikidata.org/sparql',params={'query':query,'format':'json'},
    headers={'User-Agent':'Vroom-ChennaiAtlas/0.1 (local geography research)'},timeout=80)
r.raise_for_status()
places={}
for v in r.json()['results']['bindings']:
    if v['loc']['value'].startswith('Point('):
        places[v['item']['value'].split('/')[-1]]=[v['name']['value'],*map(float,v['loc']['value'][6:-1].split())]
print(len(places))
Path('.local/wikidata.json').write_text(json.dumps(places),encoding='utf8')
