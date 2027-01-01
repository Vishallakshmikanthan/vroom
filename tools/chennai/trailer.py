"""Edit the numbered -chennaiFilm shots to a supplied 28 s cue at 140 BPM.
Usage: python trailer.py SHOT_FOLDER CUE V8_RECORDING ACCEL_RECORDING OUTPUT
Requires OpenCV, Pillow, numpy and ffmpeg with x264.
"""
from pathlib import Path
import subprocess as sp
import sys
import cv2
import numpy as np
from PIL import Image, ImageFont, ImageDraw

folder, cue, v8, road, output = map(Path, sys.argv[1:])
resources = Path("VroomUnity/Assets/Resources")
cv2.setNumThreads(3)
# First kick at 1.137s. The breakdown ends 32 beats later at 14.85s.
def beat(n):
    return round(215 + (1.137+n*60/140)*30)

# Cue points, first and last source frames. The edit skips obstructed takes.
cuts = [(0,'orbit',0,63),(63,'start',0,44),(107,'central',1,43),
        (146,'m4side',1,30),(177,'start',45,77),(211,'dusk',0,55)]
for b, shot, a, z in [
    (0,'bmw',0,43),(3,'m4chase',1,31),(5,'temple',0,37),(7,'church',4,40),
    (9,'ripon',2,42),(10,'palace',0,41),(11,'fort',0,35),
    (12,'audi',0,49),(16,'audichase',2,44),(19,'audiwide',0,23),
    (20,'light',0,50),(22,'gandhi',2,40),(24,'tower',0,37),(25,'stadium',0,43),
    (26,'r8',3,36),(28,'orbit',62,107),(30,'rear',20,52),
    (32,'rev',2,58),(36,'chase',0,42),(39,'pass',6,33),
    (41,'lambo',0,35),(43,'chase',42,78),(45,'rev',56,79),
    (46,'bmw',42,68),(47,'audi',43,68),(48,'lambo',33,53),
    (49,'audichase',42,70),(51,'m4chase',25,48),(53,'away',0,31),
    (55,'night',0,33),(57,'away',31,68),(59,'night',32,60),
    (60,'away',68,99)]:
    cuts.append((beat(b),shot,a,z))
cuts.append((1092,'',0,0))
labels={'start':('01','BMW M4 COMPETITION'),'audi':('02','AUDI R8'),'rev':('03','LAMBORGHINI REVUELTO')}
typeface=resources/'Rajdhani-Bold.ttf'
def font(n):
    return ImageFont.truetype(str(typeface),n)
def plate(title,number):
    pic=Image.new('RGBA',(1100,128))
    d=ImageDraw.Draw(pic)
    d.polygon([(0,103),(19,19),(26,19),(7,103)],fill='#29ffcd')
    d.text((45,7),'V R O O M    /    '+number,fill='#53ffdf',font=font(28),stroke_width=1,stroke_fill='#06212a')
    d.text((43,34),title,font=font(66),fill='#fff9ed',stroke_width=2,stroke_fill='#081a24')
    return np.asarray(pic)
def composite(frame,layer,x,y,opacity):
    h,w=layer.shape[:2]
    f=frame[y:y+h,x:x+w]
    alpha=layer[:,:,3:4].astype(np.float32)*(opacity/255)
    f[:]=f*(1-alpha)+layer[:,:,2::-1]*alpha
def title_card():
    im=Image.new('RGBA',(1920,1080),'#05131d')
    logo=Image.open(resources/'Vroom.png').convert('RGB').resize((500,500),Image.Resampling.LANCZOS)
    im.paste(logo,(710,120))
    d=ImageDraw.Draw(im)
    d.text((960,645),'VROOM',font=font(208),anchor='mm',fill='#fff8ef')
    d.text((960,795),'C H E N N A I',font=font(59),anchor='mm',fill='#2affce')
    return np.asarray(im)
card=title_card()
audio = (
    '[1:a]aresample=48000,asplit=2[main][lead];'
    '[lead]atrim=0:7.1667,asetpts=PTS-STARTPTS,lowpass=f=370,volume=0.43,afade=in:d=1.4,afade=out:st=6.75:d=0.4[bed];'
    '[main]volume=0.86,afade=out:st=27.25:d=0.75,adelay=7167:all=1[song];'
    '[2:a]aresample=48000,asplit=3[e1][e2][e3];'
    '[e1]volume=0.63,afade=out:st=5.8:d=1.9,adelay=1000:all=1[rev];'
    '[e2]atrim=1.5:5.8,asetpts=PTS-STARTPTS,volume=0.41,afade=in:d=0.5,afade=out:st=3:d=1.2,adelay=19500:all=1[drop];'
    '[e3]atrim=2:6.7,asetpts=PTS-STARTPTS,volume=0.4,afade=in:d=0.5,afade=out:st=2.5:d=2.15,adelay=31600:all=1[tail];'
    '[3:a]aresample=48000,atrim=16.4:26.2,asetpts=PTS-STARTPTS,volume=0.17,afade=in:d=0.6,afade=out:st=8.8:d=1,asplit=2[a][b];'
    '[a]adelay=7960:all=1[p1];[b]adelay=21850:all=1[p2];'
    '[bed][song][rev][drop][tail][p1][p2]amix=inputs=7:normalize=0,alimiter=limit=0.91:latency=1,apad[out]'
)
encoder=sp.Popen(['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pix_fmt','bgr24','-s','1920x1080','-r','30','-i','-',
                  '-i',cue,'-i',v8,'-i',road,'-filter_complex',audio,'-map','0:v','-map','[out]',
                  '-c:v','libx264','-preset','veryfast','-crf','20','-threads','8','-bf','0','-pix_fmt','yuv420p',
                  '-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709',
                  '-c:a','aac','-b:a','192k','-ar','48000','-ac','2','-t','36.4','-movflags','+faststart',output],stdin=sp.PIPE)
grade=np.clip((np.arange(256)/255)**.91*264-4,0,255).astype('uint8')
for k,(start,shot,a,z) in enumerate(cuts[:-1]):
    end=cuts[k+1][0]
    tag=None
    if shot in labels:
        num,title=labels.pop(shot)
        tag=plate(title,num)
    for n in range(start,end):
        t=(n-start)/max(1,end-start-1)
        punch=max(0,1-(n-start)/6)**2 if k else 0
        speed=.78*t+.22*(1-(1-t)**3)
        frame=cv2.imread(str(folder/shot/f'{round(a+speed*(z-a)):04}.jpg'))
        if frame is None: raise FileNotFoundError(shot)
        frame=cv2.LUT(frame,grade)
        inset=int(66*punch+14*t)
        if inset:frame=cv2.resize(frame[inset:-inset,inset*16//9:-(inset*16//9)],(1920,1080))
        if k in (3,7,14,21,26,35) and punch:
            frame=cv2.blur(frame,(1+int(66*punch),1))
        if n<28:frame=cv2.convertScaleAbs(frame,alpha=n/28)
        if 652<=n<beat(32):frame=cv2.convertScaleAbs(frame,alpha=max(0,(657-n)/5))
        if start in (beat(0),beat(12),beat(32),beat(48),beat(55)) and n-start<3:
            frame=cv2.convertScaleAbs(frame,alpha=1,beta=94*(1-(n-start)/3)**2)
        if tag is not None:
            composite(frame,tag,110+int(55*punch),819,min(1,(n-start)/4,(end-n)/4))
        if n>=beat(60):
            composite(frame,card,0,0,min(1,(n-beat(60)+1)/5))
        if n>1073:frame=cv2.convertScaleAbs(frame,alpha=(1092-n)/19)
        encoder.stdin.write(frame.tobytes())
encoder.stdin.close()
if encoder.wait(): raise RuntimeError("Trailer encode failed")
