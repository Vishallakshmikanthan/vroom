"""Compile the in-game street atlas, fast travel and provenance report."""
import pickle, re, csv, math, json, collections
from pathlib import Path
import shapely as S
from PIL import Image,ImageDraw
out=Path('VroomUnity/Assets/StreamingAssets/Chennai')
roads,terrain,places,metro,blocks=pickle.load(open('.local/geo.pkl','rb'))
def point(lon,lat):return (round((lon-80.2)*108484,2),round((lat-13)*110631,2))
x0,z0=point(80.029,12.855)
x1,z1=point(80.35,13.231)
W,H=3200,3840
def pix(P):return [((x-x0)/(x1-x0)*W,(z1-z)/(z1-z0)*H) for x,z in P]
land='#1b3038'
img=Image.new('RGB',(W,H),land);draw=ImageDraw.Draw(img)
for p in blocks:draw.polygon(pix(p.exterior.coords),'#263d45')
for p,k in sorted(terrain,key=lambda a:-a[1]):
    draw.polygon(pix(p.exterior.coords),{8:'#124c65',7:'#235147',6:'#867959',5:'#15546c'}[k])
    for r in p.interiors:draw.polygon(pix(r.coords),land)
ways=[]
for pts,c,w,name in sorted(roads,key=lambda a:a[1]):
    if c<=10:continue
    draw.line(pix(pts),'#42545b' if c==11 else '#ae9e7d',1 if c==11 else 2)
    ways.append(S.LineString(pts))
for p in metro:draw.line(pix(p.coords),'#55cab8',3)
img.save(out/'City.png')
idx=S.STRtree(ways)

models=[
 ('Central','MGR Chennai Central','w217845073',80.27547,13.08242,-9),
 ('Light','Chennai Lighthouse','w1552618806',80.27942,13.039699,75),
 ('Schmidt','Karl Schmidt Memorial','w379696345',80.272115,12.999425,78),
 ('Ripon','Ripon Building','r60184',80.271579,13.081893,-10.6),
 ('Santhome','San Thome Cathedral Basilica','w1115403900',80.277799,13.033606,104),
 ('Gopuram','Kapaleeshwarar Temple','w1548155931',80.270287,13.033596,-76)]
featured={'n256196848':'Tambaram','n249497705':'Besant Nagar','w22902280':'Marina Beach','n6285857248':'Guindy Metro','w154030370':'Express Avenue','r15321422':'Phoenix Marketcity Chennai','w1178009706':'Fort St. George','w34326333':'Madras High Court','w23894473':'Senate House','w209535268':'Valluvar Kottam','n295552094':'Anna Nagar Tower','n6285857241':'Chennai International Airport','r14377429':'Chepauk Palace','r15256242':'Victory War Memorial','n310981471':'Triumph of Labour Statue','w1089790865':'Fort Museum','n5849458088':'Anna Memorial','w1076727642':'Armenian Church of the Holy Virgin Mary','n5694124024':'M.G.R. Memorial'}
def norm(n):return re.sub('[^a-z0-9]','',n.lower().split(' (')[0])
names=collections.defaultdict(list)
for i,(n,t,x,z) in places.items():
    if norm(n):names[norm(n)].append(i)
pins={}
def add(i,name,group,model='',yaw=0,at=None):
    if i in pins:return
    x,z=at or places[i][2:]
    p=S.Point(x,z)
    way=ways[idx.nearest(p)]
    s=way.project(p);a=way.interpolate(s)
    u=way.interpolate(max(0,s-3));v=way.interpolate(s+3)
    angle=math.degrees(math.atan2(v.x-u.x,v.y-u.y))
    pins[i]=dict(name=name,group=group,source=i,x=x,z=z,sx=a.x,sz=a.y,angle=angle,model=model,yaw=yaw)
aliases={}
for model,n,i,lon,lat,a in models:
    add(i,n,'Landmark',model,a,point(lon,lat));aliases[norm(n)]=i
for i,n in featured.items():
    if i in places:add(i,n,'City highlights');aliases[norm(n)]=i
aliases.update({norm("Elliot's Beach"):'w379696345',norm('Senate House, University of Madras'):'w23894473',norm('Gandhi Statue, Marina'):'n310981680'})
aliases['tambaram']='n5286945822'
def railkey(n):
    return re.sub('(railwaystation|mrtsstation|metrostation|metro|mrts)$', '',norm(n)).replace('thiru','tiru').replace('triyur','tiyur')
stations=collections.defaultdict(list)
for i,(n,t,x,z) in places.items():
    if t.get('railway')=='station':stations[railkey(n),t.get('station')=='subway'].append(i)
online=collections.defaultdict(list)
for service,prefix in [('wikidata',''),('wikigeo','wp')]:
    path=Path('.local/'+service+'.json')
    if not path.exists():continue
    for id,(n,lon,lat) in json.loads(path.read_text()).items():
        x,z=point(lon,lat)
        if not (x0<x<x1 and z0<z<z1) or terrain[-1][0].contains(S.Point(x,z)):continue
        places[prefix+id]=(n,{},x,z)
        key=norm(re.sub(', (Chennai|Tamil Nadu)$', '',n))
        online[key].append(prefix+id)
for pair in """Thiruvottiyur MTC Bus Depot|w29200545
Vellayan Chettiar Higher Secondary School|Q7919160
Madhavaram Bus Terminus Metro|n14178350594
Manjambakkam Metro|n14185647962
Madhavaram MTC Depot|w29246499
Retteri Lake|w25474749
FES Matriculation Higher Secondary School|n1825978766
Yale-Hynmers Obelisk|w1103974957
Kasimedu Fishing Harbour|n7083947986
Kasi Viswanathar Temple, Ayanavaram|Q6374498
Perambur Bus Terminus|n9921938901
Thiruvalithayam (Vallishwarar) Temple|r21203773
Ambattur Industrial Estate|n7796477467
Sowmya Damodara Perumal Temple|w640885534
Kilpauk Medical College Hospital|n7252333314
Institute of Mental Health|w30973303
Chinmaya Vidyalaya, Anna Nagar|n1653993044
Amma Memorial|n9904715181
Kasturba Gandhi Hospital|w211423281
Moore Market Complex|w1115820281
Puratchi Thalaivar Dr M.G. Ramachandran Central Metro|n6285857253
Mandaveli MTC Depot|w28089285
Kamarajar Memorial House|n366795457
AVM Studios|w27434308
St. Thomas Mount National Shrine|Q136689599
Pazhavanthangal|n3187977875
Theosophical Society Headquarters|Q17070077
Kasturba Nagar|n5311755237
Grand Square Mall|w198258763
National Institute of Fashion Technology Chennai|w35572308
St. Michael's Academy|w30347107
Gleneagles Global Health City|w765605778
Perumbakkam MTC Depot|n9796683105
Pallikaranai Marshland|r15046539
Neelankarai Beach|w1373821452
Neervanna Perumal Temple|w369823071
Masilamaniswarar Temple|r21439944
Perungalathur|n4767159308
Urapakkam|n5287023930
Iyyappanthangal Metro|n13972514096
Iyyappanthangal MTC Depot|w125180610
Tambaram Bus Terminus|n340088810
Hindu College|n5274201067
Government Museum, Egmore|Q3536763
General Post Office, Rajaji Salai|Q5532112
Our Lady of Lourdes Shrine, Perambur|Q65285614
Luz Church|w1419893342
Madras Law College Old Building|w1122111817
Dr. Ambedkar Government Law College, old Parrys campus|Q5303959
Wallajah Big Mosque|w1080595427
Thyagaraja (Vadivudai Amman) Temple|w33071134
Higginbothams Building|w931353321
Kalaignar Memorial|w1080616303
Ayyappan Temple, Anna Nagar|Q15181228
Kamarajar Memorial, Guindy|n312011930
Ramanatheswarar Temple|Q126415846
Apollo Hospital, Greams Road|Q119040712
Marundeeswarar Temple|w680969892
ISKCON Chennai Temple|Q5974012""".splitlines():
    n,i=pair.split('|')
    if i in places:aliases[norm(n)]=i
matches=collections.Counter()
with open('docs/Chennai-coverage.csv','w',newline='',encoding='utf-8-sig') as f:
    report=csv.writer(f);report.writerow(['Zone','Name','Match method','Map name','Source id','Latitude','Longitude'])
    for b in json.load(open('chennai_all_zones.json',encoding='utf8'))['batches']:
        for e in b['entries']:
            n=e['name'];key=norm(n);ids=names[key]
            i=aliases.get(key);method='Curated'
            if e['subcategory'] in ('canal','river'):
                report.writerow([b['zone'],n,'Waterway','','','','']);matches['Waterway']+=1;continue
            if e['subcategory']=='bus_route':
                report.writerow([b['zone'],n,'Route','','','','']);matches['Route']+=1;continue
            metroStop=e['category']=='metro_stations'
            rail=metroStop or e['subcategory'] in ('railway_station','mrts_station','suburban_railway_station')
            if not i and rail:
                candidates=stations[railkey(n),metroStop]
                if len(candidates)==1:i=candidates[0];method='Station name and type'
            if not i and not rail and len(ids)==1 and len(key)>6:
                i=ids[0];method='Name only'
            if not i and not n.startswith('Kothawal Chavadi'):
                candidates=online[key] or online[key+'station']
                if candidates and len(key)>6 and all(math.dist(places[a][2:],places[candidates[0]][2:])<350 for a in candidates):
                    pick=candidates[0]
                    if not rail or 'station' in places[pick][0].lower():
                        i=pick;method='Wikipedia' if i.startswith('wp') else 'Wikidata'
            if i and i in places:
                mn,t,x,z=places[i]
                if i in pins:x,z=pins[i]['x'],pins[i]['z']
                add(i,n,('Metro' if metroStop else 'Railway' if rail else e['locality'] or 'Directory')+('  /  '+e['status'] if e.get('status') and e['status']!='operational' else ''))
            elif e.get('lat') and e.get('lon'):
                x,z=point(e['lon'],e['lat']);mn='';i='file'+str(matches['File']);places[i]=(n,{},x,z)
                method='File';add(i,n,'Supplied coordinates')
            else:
                report.writerow([b['zone'],n,'Unresolved','','','','']);matches['Unresolved']+=1;continue
            matches[method]+=1;report.writerow([b['zone'],n,method,mn,i,round(z/110631+13,7),round(x/108484+80.2,7)])
for i,(n,t,x,z) in places.items():
    if not n or not re.search('[a-zA-Z]',n):continue
    if 'historic' in t:add(i,n,'Heritage')
    elif t.get('railway')=='station':add(i,n,'Station')
    elif t.get('place') in ('town','neighbourhood','suburb','village','quarter'):add(i,n,'Neighbourhood')
    elif t.get('shop')=='mall':add(i,n,'Shopping')
print(matches,len(pins))
(out/'Places.json').write_text(json.dumps({'places':list(pins.values())},ensure_ascii=False,indent=1),encoding='utf8')
# Street name lookup and shoreline samples for driving and surf.
import struct
with (out/'Streets.bin').open('wb') as f:
    names={}
    records=[]
    for pts,c,w,n in roads:
        if c<11 or not n or not re.search('[A-Za-z]',n):continue
        for p,q in zip(pts,pts[1:]):
            records.append((*p,*q,names.setdefault(n,len(names))))
    f.write(struct.pack('<i',len(names)))
    for n in names:
        b=n.encode();f.write(struct.pack('<i',len(b)));f.write(b)
    f.write(struct.pack('<i',len(records)))
    for r in records:f.write(struct.pack('<4fi',*r))
    shore=list(terrain[-1][0].exterior.coords)[:-3]
    f.write(struct.pack('<i',len(shore)))
    for p in shore:f.write(struct.pack('<ff',*p))
