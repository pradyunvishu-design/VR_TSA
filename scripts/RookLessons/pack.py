"""Pack the studio's supersampled RGB renders. Only the atlas is required by a player."""
from pathlib import Path
import uuid
from PIL import Image
import numpy as np
from shots import ALL

ROOT=Path(__file__).resolve().parents[2]
ASSETS=ROOT/'New Unity Project/Assets/Practice'
ART=ASSETS/'Resources/RookLessons/Gestures.png'
DOC=ROOT/'Design/PracticeDevelopment/Immersive/RookLessons'
TMP=ROOT/'tmp/rook-lessons'
WIDTH=488
HEIGHT=384


def source(name,index):
    with Image.open(TMP/'frames'/f'{name}{index}.png') as image:
        assert image.size==(WIDTH*2,HEIGHT*2) and image.mode=='RGB'
        return np.array(image.resize((WIDTH,HEIGHT),Image.Resampling.LANCZOS))


def packed(shot_list):
    # Twelve-pixel edge extrusions. A four-pixel allowance at the two outside
    # ends completes a power-of-two texture without shrinking the fifth row.
    assert len(shot_list)==20
    rows=[]
    for y in range(5):
        margin=(12+4*(y==0),12+4*(y==4))
        row=[np.pad(shot_list[4*y+x],(margin,(12,12),(0,0)),mode='edge') for x in range(4)]
        rows.append(np.concatenate(row,axis=1))
    result=np.concatenate(rows,axis=0)
    assert result.shape==(2048,2048,3)
    return Image.fromarray(result)


def importer():
    # Preserve all identity files, even when rebuilding.
    meta=Path(str(ART)+'.meta')
    if meta.exists():return
    template=(ASSETS/'Resources/FieldKit/FieldPrint.png.meta').read_text().split('\n',2)[2]
    assert 'isReadable: 0' in template and 'maxTextureSize: 2048' in template
    template=template.replace('alphaUsage: 1','alphaUsage: 0').replace('aniso: 4','aniso: 1')
    android=template.split('  - serializedVersion: 4\n    buildTarget: WebGL\n',1)[1].split('  spriteSheet:')[0]
    android=android.replace('textureFormat: -1','textureFormat: 50').replace('overridden: 0','overridden: 1')
    template=template.replace('  spriteSheet:', '  - serializedVersion: 4\n    buildTarget: Android\n'+android+'  spriteSheet:')
    guid=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/pradyunvishu-design/VR_TSA/'+ART.relative_to(ASSETS).as_posix())
    meta.write_text('fileFormatVersion: 2\nguid: '+guid.hex+'\n'+template)


def sheet(shot_list):
    size=(328,258)
    pad=6
    x,y=size[0]+pad,size[1]+pad
    board=Image.new('RGB',(x*4+pad,y*5+pad),(12,31,46))
    for i,shot in enumerate(shot_list):
        thumb=Image.fromarray(shot).resize(size,Image.Resampling.LANCZOS)
        board.paste(thumb,(pad+x*(i%4),pad+y*(i//4)))
    return board


if __name__=='__main__':
    shots=[source(name,index) for name,index in ALL]
    DOC.mkdir(parents=True,exist_ok=True)
    ART.parent.mkdir(parents=True,exist_ok=True)
    packed(shots).save(ART,optimize=True)
    importer()
    sheet(shots).save(DOC/'ContactSheet.jpg',quality=94,subsampling=0,optimize=True)
    print(f'{len(shots)} opaque frames packed, {ART.stat().st_size:,} bytes')
