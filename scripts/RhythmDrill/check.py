"""Exercise the production cadence estimator and motion gate with Unity's bundled SDK."""
import json
from pathlib import Path
import subprocess
import sys

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'PracticeQA'))
import compile as compiler


def controls(scripts, path):
    source = (scripts / 'RhythmDrill/RhythmDrill.cs').read_text()

    def section(start, end):
        a = source.index("        " + start)
        return source[a:source.index("        " + end, a + 1)]

    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text('namespace First180.Practice { partial class RhythmDrill {\n'
                    + section('enum Page', 'static RhythmDrill live')
                    + section('internal static void Track', 'void FreeCursor')
                    + section('void RequireRelease', 'void SetPage')
                    + section('void MainAction', 'void ResetReady')
                    + section('void LostTracking', 'void Update')
                    + '} }\n')


def run():
    compiler.WORK = compiler.ROOT / 'tmp/rhythm/check'
    model = compiler.DEFAULT_PROJECT / 'Assets/Practice/Scripts/RhythmDrill/CadenceRound.cs'
    dll = compiler.WORK / 'RhythmTests.dll'
    refs = list((compiler.NETSDK / 'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net8.0/*.dll'))
    production = compiler.WORK / 'Inputs.cs'
    scripts = model.parent.parent
    controls(scripts, production)
    compiler.compile_cs(dll, [model, scripts / 'Hands/ControllerLayout.cs', production,
                              HERE / 'Tests.cs', HERE / 'InputTests.cs'], refs, [], executable=True)
    dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({
        'runtimeOptions': {'tfm': 'net8.0', 'framework': {'name': 'Microsoft.NETCore.App', 'version': '8.0.0'}}
    }))
    subprocess.run([str(compiler.DOTNET), str(dll)], env=compiler.environment(), check=True)


if __name__ == '__main__':
    run()
