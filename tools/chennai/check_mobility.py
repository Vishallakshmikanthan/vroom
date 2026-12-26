"""Cross-check packaged route metadata, geometry and rail alignments."""
from pathlib import Path
import json,struct
import numpy as np

root=Path('VroomUnity/Assets/StreamingAssets/Chennai')
services=json.loads((root/'Services.json').read_text(encoding='utf8'))
def integer(f):return struct.unpack('<i',f.read(4))[0]
def polyline(f,n):
    data=np.frombuffer(f.read(n*8),'<f4').reshape(n,2)
    assert n>1 and np.isfinite(data).all()
    return np.linalg.norm(np.diff(data,axis=0),axis=1).sum()
with (root/'Bus.bin').open('rb') as f:
    count=integer(f)
    assert count==len(services['routes'])
    for route in services['routes']:
        rel,length,n=integer(f),integer(f),integer(f)
        actual=polyline(f,n)
        assert abs(actual-length)<2
        assert route['number'] and route['origin'] and route['destination']
        assert route['marks'][0]['m']==0
        for key in ('calls','marks'):
            previous=-1
            for sample in route[key]:
                assert previous<sample['m']<=actual+1 and sample['area']
                previous=sample['m']
    assert not f.read()
print(count,'continuous bus paths with matching boards')
with (root/'Suburban.bin').open('rb') as f:
    lines=integer(f)
    for index in range(lines):assert polyline(f,integer(f))>700
    assert not f.read()
print(lines,'continuous rail sections')
with (root/'Decks.bin').open('rb') as f:
    count=integer(f)
    items=np.fromfile(f,dtype=[('ends','<f4',(2,3)),('width','<f4'),('pier','u1')])
    assert len(items)==count and np.isfinite(items['ends']).all()
    delta=items['ends'][:,1]-items['ends'][:,0]
    grade=abs(delta[:,2])/np.linalg.norm(delta[:,:2],axis=1)
    assert grade.max()<.067 and items['width'].min()>=1.2
    assert len(set(item['name'] for item in services['extra']))==len(services['extra'])
    print(count,'bridge segments, maximum sampled grade',round(100*float(grade.max()),2),'%')
