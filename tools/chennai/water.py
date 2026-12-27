"""Approximate depth from distance to mapped banks. The grid is for gameplay."""
from pathlib import Path
import gzip,struct
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import distance_transform_edt
from heights import root, records

step = 2
ox,oz = -18600,-16100
width,height = 17500,20900
img=Image.new('L',(width,height))
draw=ImageDraw.Draw(img)
roads=[]
for _,kind,w,pts in records():
    if kind not in (5,8,11,12,13,16):continue
    line=[(round((x-ox)/step),round((y-oz)/step)) for x,y in pts.tolist()]
    if kind in (5,8):draw.polygon(line,2 if kind==8 else 1)
    elif kind==16:draw.line(line,1,max(1,round(w/step)),joint='curve')
    else:roads.append((line,max(2,round((w+2)/step))))
# Bridge crossings, ramps and surface causeways stay passable.
for line,w in roads:draw.line(line,0,w,joint='curve')
del roads,draw
print('Rasterized water bodies')
# Sparse 128 m blocks, decimetres. Keep a full bank search beyond the seams.
blocks=0
with (root/'Water.bin').open('wb') as f:
    f.write(struct.pack('<iii',ox,oz,0))
    for y in range(0,height,1024):
        for x in range(0,width,1024):
            piece=img.crop((x-64,y-64,x+1088,y+1088))
            if piece.getbbox() is None:continue
            a=np.asarray(piece)
            dist=distance_transform_edt(a!=0)[64:-64,64:-64]
            tag=a[64:-64,64:-64]
            dm=np.clip((dist-.48)*np.where(tag==2,2.15,3.45),0,np.where(tag==2,125,70)).round().astype('u1')
            for i in range(0,1024,64):
                for j in range(0,1024,64):
                    block=dm[i:i+64,j:j+64]
                    if not block.any():continue
                    raw=gzip.compress(block.tobytes(),compresslevel=4,mtime=0)
                    f.write(struct.pack('<HHH',(x+j)//64,(y+i)//64,len(raw)))
                    f.write(raw)
                    blocks+=1
    f.seek(8)
    f.write(struct.pack('<I',blocks))
print(blocks,'water blocks')

