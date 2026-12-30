"""Run the real pose sampler using the local standalone .NET SDK."""
import json
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'PracticeQA'))
import compile as compiler

WORK = compiler.ROOT/'tmp/cast-motion/rook'
SOURCE = compiler.DEFAULT_PROJECT/'Assets/Practice/Scripts/RookMotion'


def samples():
    compiler.WORK = WORK/'check'
    dll = compiler.WORK/'RookPoseTests.dll'
    refs = list((compiler.NETSDK/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net8.0/*.dll'))
    compiler.compile_cs(dll, [SOURCE/'RookPose.cs', HERE/'Tests.cs'], refs, [], executable=True)
    dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({
        'runtimeOptions': {'tfm': 'net8.0', 'framework': {'name': 'Microsoft.NETCore.App', 'version': '8.0.0'}}
    }))
    path = WORK/'poses.json'
    subprocess.run([str(compiler.DOTNET), str(dll), str(path)], env=compiler.environment(), check=True)
    return json.loads(path.read_text())


if __name__ == '__main__':
    samples()
