"""Read only the Chennai window of ESA WorldCover 2021 at 10 m."""
import numpy as np
import rasterio
from pathlib import Path
from PIL import Image
from rasterio.windows import from_bounds

url = ('https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/'
       'ESA_WorldCover_10m_2021_v200_N12E078_Map.tif')
cache = Path('.local/landcover.npy')
if not cache.exists():
    with rasterio.Env(GDAL_DISABLE_READDIR_ON_OPEN='EMPTY_DIR', GDAL_HTTP_MAX_RETRY=3):
        with rasterio.open(url) as ds:
            window = from_bounds(80.025,12.85,80.355,13.235,ds.transform)
            classes = ds.read(1, window=window)
            np.save(cache,classes)
classes = np.load(cache)
assert classes.shape == (4620,3960)
# Four source pixels per texel. These are material weights, in linear space.
weights = np.zeros((256,3),dtype='uint8')
weights[[10,20,30,90],0] = [255,159,203,216]
weights[40,1] = 230
weights[50,2] = 255
img = Image.fromarray(weights[classes]).resize((1980,2310),Image.Resampling.BOX)
img.save('VroomUnity/Assets/StreamingAssets/Chennai/Cover.png')
