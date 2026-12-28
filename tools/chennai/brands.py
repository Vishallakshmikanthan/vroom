"""Match reviewed marks to OSM brands and explicit trading names only."""
import re

# Keys refer to the artwork in StreamingAssets/Chennai/Logos.json.
NAMES = {
    'fed':'federal bank|the federal bank', 'loyola':'loyola college',
    'med':'university of madras|university of madras chepauk',
    'vit':'vit chennai|vellore institute of technology chennai',
    'srm':'srm institute of science and technology|srm university',
    'apolloH':'apollo hospital|apollo hospitals|apollo hospitals tondiarpet',
    'fortis':'fortis hospital|fortis malar hospital', 'hnm':'h&m',
    'benz':'mercedes benz', 'mitsu':'mitsubishi electric', 'nissan':'nissan',
    'itc':'itc grand chola|itc grand chola hotel', 'taj':'taj coromandel|taj club house|taj connemara',
    'zoho':'zoho|zoho corporation', 'amazon':'amazon|amazon india',
    'bank':'karnataka bank', 'dhan':'dhanlaxmi bank', 'uco':'uco bank',
    'rbl':'rbl bank', 'bandhan':'bandhan bank', 'nilgiris':'nilgiris|nilgiris supermarket',
    'lg':'lg electronics|lg showroom', 'mi':'xiaomi|mi store', 'tata':'tata motors',
    'jio':'reliance jio|jio|jio store', 'vodafone':'vodafone idea|vi store',
    'hero':'hero motocorp', 'bajaj':'bajaj auto', 'yamaha':'yamaha|yamaha motors',
    'maruti':'maruti suzuki|maruti suzuki india limited',
    'aavin':'aavin|aavin milk parlour|aavin milk shop|aavin parlour|aavin milk booth|aavin milk|aavin central dairy|aavin dairy factory',
    'sbi':'state bank of india|sbi', 'hdfc':'hdfc bank', 'indian':'indian bank',
    'iob':'indian overseas bank|iob', 'icici':'icici bank', 'canara':'canara bank',
    'axis':'axis bank', 'kotak':'kotak mahindra bank|kotak bank', 'kvb':'karur vysya bank',
    'union2':'union bank of india', 'pnb':'punjab national bank', 'bob':'bank of baroda',
    'central':'central bank of india', 'boi':'bank of india', 'cub':'city union bank',
    'indus':'indusind bank', 'idbi':'idbi bank', 'yes':'yes bank',
    'tmb':'tamilnad mercantile bank limited|tamilnad mercantile bank',
    'lic':'life insurance corporation|life insurance corporation of india|lic',
    'medplus2':'medplus|medplus pharmacy', 'apollo':'apollo pharmacy',
    'a2b':'adyar ananda bhavan|a2b|adyar ananda bhavan sweets and snacks',
    'kfc':'kfc|kentucky fried chicken', 'dominos':"dominos|dominos pizza",
    'mc':'mcdonalds', 'ccd':'cafe coffee day', 'mch':'madras coffee house',
    'sks':'sri krishna sweets', 'ganga':'ganga sweets', 'hsb':'saravana bhavan|hotel saravana bhavan',
    'subway':'subway', 'baskin':'baskin robbins', 'ibaco':'ibaco|ibaco ice cream',
    'starbucks':'starbucks|starbucks coffee', 'murugan':'murugan idli shop|murugan idly shop',
    'pizza':'pizza hut', 'wow':'wow momo', 'burger':'burger king', 'chai':'chai kings',
    'copper':'copper kitchen', 'shree':'shree mithai', 'writers':'writers cafe',
    'thala':'dindigul thalappakatti restaurant|dindigul thalappakatti|thalappakatti',
    'sangeetha':'sangeetha veg restaurant|sangeetha vegetarian restaurant|sangeetha veg',
    'anjappar':'anjappar|anjappar chettinad restaurant', 'taco':'taco bell',
    'waffle':'the belgian waffle co|belgian waffle', 'dmart':'dmart',
    'reliancefresh':'reliance fresh', 'kpn':'kpn fresh', 'sathya':'sathya agencies',
    'poorvika':'poorvika|poorvika mobiles', 'lenskart':'lenskart|lenskart.com',
    'naturals':'naturals|naturals salon|naturals salon and spa', 'green':'green trends',
    'tvs':'tvs|tvs motors|tvs motor company', 'mrf':'mrf|mrf tyres',
    'royal':'royal enfield', 'airtel':'airtel|airtel store|bharti airtel',
    'gRT':'grt jewellers|grt jewels', 'nalli':'nalli|nalli silks|nalli silk sarees',
    'kalyan':'kalyan jewellers', 'thang':'thangamayil jewellery', 'chennaisilks':'the chennai silks',
    'vr':'vr mall chennai|vr chennai|vr mall', 'ea':'express avenue|express avenue mall',
    'vrbatalogothumbnail':'bata', 'vrnikethumbnail':'nike', 'vrcrocsthumbnail':'crocs',
    'vrlouis':'louis philippe', 'vrmarks':'marks & spencer', 'vrvan':'van heusen',
    'vrus':'us polo assn|us polo', 'vrpeter':'peter england', 'vrramraj':'ramraj cotton',
    'vrhealth':'health & glow', 'vrhomecenter':'home centre|homecentre',
    'tcs':'tata consultancy services|tcs', 'infy':'infosys|infosys limited',
    'hcl':'hcl technologies|hcl tech|hcl', 'cts':'cognizant|cognizant technology solutions',
    'delhivery':'delhivery', 'wipro':'wipro|wipro limited|wipro technologies',
    'tidel':'tidel park|tidel park chennai', 'rmz':'rmz millenia|rmz millenia business park',
    'olympia':'olympia tech park|olympia technology park', 'dlf':'dlf cybercity chennai|dlf it park',
    'sundaram':'sundaram finance|sundaram finance limited', 'ashok':'ashok leyland|ashok leyland limited',
    'anna':'anna university', 'iit':'indian institute of technology madras|iit madras|iitm',
}
for key in 'adidas asics fastrack hamleys hidesign higginbothams jockey lenovo levis manyavar puma samsung soch spar tasmac'.split():
    NAMES['vr'+key] = key
for key in 'skechers lifestyle tanishq raymond sony nokia honda hyundai ford suzuki ibm accenture capgemini decathlon bosch zara reebok'.split():
    NAMES[key] = key

def norm(s):
    return re.sub('[^a-z0-9]', '', s.lower())

LOOKUP = {norm(alias):key for key,names in NAMES.items() for alias in names.split('|')}

def logo_for(name,group,brand=''):
    if group.startswith('Bus '):
        return 'mtc' if 'mtc' in name.lower() else None
    if group=='Post Office':
        return 'ip'
    if group in ('Office','Public office','Industry','Commercial complex'):
        if re.match(r'^bsnl\b',name,re.I):
            return 'bsnl'
        if re.match(r'^hcl tech',name,re.I):
            return 'hcl'
        if re.match(r'^mtc\b|\bmtc (?:bus )?depot',name,re.I):
            return 'mtc'
        if re.match(r'^wipro\b',name,re.I):
            return 'wipro'
    if group=='Cinema' and re.match(r'^inox\b',name,re.I):
        return 'inox'
    if group=='Fuel' or group=='Industry' and norm(name) in ('indianoil','indianoilcorporation','hindustanpetroleum'):
        return {'indianoil':'ioc','indianoilcorporation':'ioc','iocl':'ioc','bharatpetroleum':'bpmark',
                'bpcl':'bpmark','hp':'hpmark','hindustanpetroleum':'hpmark','hpcl':'hpmark','shell':'shell'}.get(norm(brand or name))
    if group=='Cinema' and re.match(r'^pvr\b',name,re.I):
        return 'pvr'
    if group in ('Shopping','Shop','Fashion & jewellery','Showroom','Commercial complex'):
        if re.fullmatch(r'max( fashions?)?',name,re.I):
            return 'max'
        if re.fullmatch(r'(reliance )?trends( woman)?',name,re.I):
            return 'vrril'
        if name.lower().startswith('pantaloons'):
            return 'panta'
        if re.match(r'^pothys\b',name,re.I):
            return 'pothys'
        if re.match(r'^(?:super )?saravana stores\b',name,re.I):
            return 'ss' if name.lower().startswith('super') else 'ssW'
    if group in ('Apartment','Mall','Commercial complex') and re.match(r'^casa ?grand\b',name,re.I):
        return 'casagrand'
    if group in ('Office','Industry') and re.match(r'^(tcs|tata consultancy services)\b',name,re.I):
        return 'tcs'
    return LOOKUP.get(norm(brand)) or LOOKUP.get(norm(name))
