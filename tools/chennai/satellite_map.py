"""Plot the satellite inputs on the same north-up metre grid as the game."""
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageColor
from heights import Grid,projection

grid = Grid()
cover = np.load('.local/landcover.npy')
palette = np.full((256,3), [213,201,172], dtype='uint8')
palette[10] = [61,110,85]
palette[[20,30,90]] = [133,166,120]
palette[40] = [181,187,120]
palette[50] = [202,189,167]
palette[80] = [42,96,115]
raster = np.empty((1300,1090,3),'uint8')
for b in range(0,1300,50):
    x,z = np.meshgrid(np.arange(1090)*32-18550,25550-np.arange(b,b+50)*32)
    lon,lat = 80.2+x/108484,13+z/110631
    e,n = projection.transform(lon,lat)
    i,j = ((grid.top-n)//4).astype(int),((e-grid.left)//4).astype(int)
    land = cover[((13.235-lat)*12000).astype(int),((lon-80.025)*12000).astype(int)]
    base = palette[land]
    # Sample each 32 m pixel across 64 observations to retain isolated tall roofs.
    block = np.zeros_like(i)
    for dz in range(-4,4):
        for dx in range(-4,4):
            block = np.maximum(block,np.where(grid.p[i+dz,j+dx]>=60,grid.h[i+dz,j+dx],0))
    for threshold,colour in [(30,'#f7f0de'),(80,'#f7bc71'),(150,'#df7045'),(300,'#923d42')]:
        base[block>=threshold] = ImageColor.getrgb(colour)
    raster[b:b+50] = base

image = Image.new('RGB',(1090,1480),'#112e37')
image.paste(Image.fromarray(raster),(0,105))
draw = ImageDraw.Draw(image)
def label(x,y,t,size,bold=False,outline=False):
    font = ImageFont.truetype('segoeuib.ttf' if bold else 'segoeui.ttf',size)
    draw.text((x,y),t,font=font,fill='#fff9ee',stroke_width=3 if outline else 0,stroke_fill='#112e37')
label(30,6,'Chennai    /    Satellite height estimates',36,True)
for k,(text,colour) in enumerate(zip(['3–8 m','8–15 m','15–30 m','30 m and above'],['#f7f0de','#f7bc71','#df7045','#923d42'])):
    x = 31+172*k
    draw.rectangle((x,70,x+19,85),fill=colour)
    label(x+30,63,text,18)
label(952,57,'North ↑',22,True)
for name,x,z in [('Tambaram',-9215,-8350),('Velachery',2116,-3582),('Guindy',1368,959),
                 ('Perambur',4558,12471),('Anna Nagar',796,9763),('Mylapore',7596,3501),
                 ('George Town',8922,10188),('Tiruvottiyur',10752,17811),('Adyar',6268,714)]:
    u,v = round((x+18550)/32),105+round((25550-z)/32)
    draw.ellipse((u-6,v-6,u+6,v+6),'#112e37','#fff9ee',2)
    label(u+11,v-16,name,21,True,True)
draw.line((850,1330,1006,1330),'white',4)
label(905,1294,'5 km',20,True,True)
label(24,1414,'Highest qualifying estimate in each 32 m cell. These are satellite inputs, before the game’s placement checks.',17)
label(24,1442,'Google Open Buildings Temporal 2023 (ODbL)   •   Modified ESA WorldCover 2021 (CC BY 4.0)',17)
image.save('docs/chennai-satellite.png')
