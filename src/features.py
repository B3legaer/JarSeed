from pathlib import Path
from PIL import Image
import json
import sys
if len(sys.argv) != 2:
    raise SystemExit("Usage: python features.py PATH_TO_OMNITREIGN")
base=Path(sys.argv[1]).resolve()
db=json.loads((base/'omnitreign/data/relics.json').read_text('utf8'))['items']
with (Path(__file__).parent/'icons.bin').open('wb') as out:
    for color in range(4):
        for shape in range(3):
            for size in range(3):
                row=db[str(2010000+color*100+shape*10+size)]
                im=Image.open(base/'omnitreign/web'/row['icon'].strip('/')).convert('RGBA')
                bg=Image.new('RGB',im.size,(10,14,22))
                bg.paste(im,mask=im.getchannel('A'))
                out.write(bg.resize((12,12),Image.Resampling.BOX).tobytes())
