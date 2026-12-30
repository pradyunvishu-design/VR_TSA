"""Check the real C# frame selector without opening the Unity Editor.

Requires the installed Unity managed references, Python 3, Pillow and NumPy.
If tmp/rook-lessons/frames exists, check each available master pixel for pixel.
"""
import json
from pathlib import Path
import re
import subprocess
import sys
import numpy as np
from PIL import Image
from pack import ART,ASSETS,DOC,ROOT,TMP,source,packed
from shots import ALL,CLIPS

HERE=Path(__file__).resolve().parent
CODE=ASSETS/'Scripts/RookLessons'
sys.path.insert(0,str(ROOT/'scripts/PracticeQA'))
import compile as qa
from check_asset_paths import inspect


def rects():
    qa.WORK=TMP/'qa'
    qa.WORK.mkdir(parents=True,exist_ok=True)
    script=CODE/'RookLessons.cs'
    editor=qa.WORK/'ImporterValue.cs'
    editor.write_text('public class Verify { public const int value=1/((int)UnityEditor.TextureImporterFormat.ASTC_6x6==50?1:0); }')
    qa.compile_cs(qa.WORK/'Runtime.dll',[script],qa.references(False),qa.BASE+qa.TARGETS['quest'])
    qa.compile_cs(qa.WORK/'Importer.dll',[script,editor],qa.references(True),qa.BASE+qa.TARGETS['editor'])
    target=qa.WORK/'AtlasQA.dll'
    refs=list((qa.NETSDK/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net8.0/*.dll'))
    qa.compile_cs(target,[script,HERE/'AtlasQA.cs'],refs,['PULSE_ROOK_TEST'],executable=True)
    settings={'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':'8.0.0'}}}
    target.with_suffix('.runtimeconfig.json').write_text(json.dumps(settings))
    def run(*args):
        return subprocess.check_output([str(qa.DOTNET),str(target),*args],env=qa.environment(),text=True)
    for problem in ('missing','height','width'):run(problem)
    lines=run(*CLIPS).splitlines()
    assert len(lines)==len(ALL)
    for line,pair in zip(lines,ALL):
        key,index,*coords=line.split()
        assert (key,int(index))==pair
        yield tuple(int(value) for value in coords)


def images():
    with Image.open(ART) as src:
        assert src.size==(2048,2048) and src.mode=='RGB' and not src.info
        pixels=np.array(src)
    shots=[]
    matches=0
    for slot,(x,y,w,h) in enumerate(rects()):
        # Unity UV origin at bottom left, PNG at upper left.
        top=pixels.shape[0]-y-h
        assert (x,top,w,h)==(12+slot%4*512,16+slot//4*408,488,384)
        crop=pixels[top:top+h,x:x+w,:]
        name,index=ALL[slot]
        if (TMP/'frames'/f'{name}{index}.png').exists():
            assert np.array_equal(crop,source(name,index)),(name,index)
            matches+=1
        assert all(not np.array_equal(prev,crop) for prev in shots)
        shots.append(crop)
    assert np.array_equal(pixels,np.asarray(packed(shots)))
    print('PASS',len(shots),'unique bottom-left UVs, all edge gutters, cache and failures,',matches,'local RGB matches')


def checks():
    paths=[Path(str(p)+'.meta') for p in (CODE,ART.parent)]
    for folder in (HERE,CODE,ART.parent,DOC):
        paths.extend(p for p in folder.rglob('*') if p.is_file() and '__pycache__' not in p.parts)
    importer=ART.with_suffix('.png.meta').read_text()
    for entry in ('isReadable: 0','enableMipMap: 1','alphaUsage: 0','sRGBTexture: 1','wrapU: 1','wrapV: 1',
                  'buildTarget: Android','textureFormat: 50','overridden: 1','maxTextureSize: 2048'):
        assert entry in importer,entry
    ids={}
    for path in paths:
        assert inspect(path.read_bytes(),path.suffix.lower()),path.name
        if path.suffix in ('.md','.py','.cs','.meta'):
            assert not re.search(r'[ \t]+$',path.read_text(),re.M),path
        if path.suffix=='.meta':
            ids[re.search('^guid: ([0-9a-f]{32})$',path.read_text(),re.M)[1]]=path
    expected=[CODE,ART.parent,ART,*CODE.glob('*.cs')]
    assert set(ids.values())=={Path(str(p)+'.meta') for p in expected}
    assert len(ids)==6
    for path in ASSETS.parent.rglob('*.meta'):
        if path.is_file():
            match=re.search('^guid: (.+)$',path.read_text(),re.M)
            if match and match[1] in ids:assert ids[match[1]]==path
    print('PASS',len(paths),'file checks, six unique GUIDs, Android ASTC 6x6 importer')


if __name__=='__main__':
    images()
    checks()
