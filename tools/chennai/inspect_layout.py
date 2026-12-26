"""Draw the current streamed footprints at the Tambaram railway corridor."""
from pathlib import Path
import struct
from PIL import Image,ImageDraw
def draw(path,name):
 im=Image.new('RGB',(1600,870),'#172326');g=ImageDraw.Draw(im)
 def uv(p):return (800+2*(p[0]+8900),435-2*(p[1]+8200))
 records=[]
 with open(path,'rb') as f:
    *_,n=struct.unpack('<4fI',f.read(20))
    for _ in range(n):
        i,j,num=struct.unpack('<iiI',f.read(12))
        if abs(i*256+8900)>780 or abs(j*256+8200)>680:
            f.seek(num,1);continue
        data=f.read(num);a=0
        while a<num:
            k,h,v,m=struct.unpack_from('<BfHH',data,a);a+=9
            pts=[uv(struct.unpack_from('<ff',data,a+j*8)) for j in range(v)]
            a+=8*v
            if k<5:pts=pts[:struct.unpack_from('<H',data,a)[0]]
            records.append((k,h,pts));a+=2*m
 for k,h,p in sorted(records,key=lambda r:r[0]):
    if k<5:g.polygon(p,'#acb7ac' if k!=4 else '#698483')
    if 10<=k<=13:g.line(p,'#395058' if k<=11 else '#8199a1',max(1,int(h*2)),joint='curve')
    if k in (14,15):g.line(p,'#ffb567',4)
    if k in (30,31):g.circle(p[0],4,'#5fc28a')
 im.save('.local/'+name+'.png')
draw('.local/World-raw.bin','rail-before')
draw('VroomUnity/Assets/StreamingAssets/Chennai/World.bin','rail-current')
