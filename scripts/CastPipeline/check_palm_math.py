"""Compare C# offsets with the Blender implementation using the local .NET SDK."""
import json
import random
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
from clearance import DEPTH, offset

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "PracticeQA"))
import compile as compiler


def run(out):
    out.mkdir(exist_ok=True, parents=True)
    compiler.WORK = out
    dll = out/'PalmClearanceTests.dll'
    runtime = compiler.DEFAULT_PROJECT/'Assets/Practice/Scripts/Cast/PalmClearance.cs'
    refs = [f'-r:{p}' for p in (compiler.NETSDK/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net8.0/*.dll')]
    subprocess.run([*compiler.compiler(), '-target:exe', '-optimize+', f'-out:{dll}', *refs,
                    str(runtime), str(HERE/'PalmClearanceTests.cs')], env=compiler.environment(), check=True)
    dll.with_suffix('.runtimeconfig.json').write_text(json.dumps({
        "runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": "8.0.0"}}
    }))
    rnd = random.Random(180)
    cases = out/'probes.txt'
    with cases.open('w') as stream:
        for _ in range(4096):
            probe = [rnd.uniform(-.16, .16), rnd.uniform(-.04, .2), rnd.uniform(-.07, .36),
                     *(rnd.uniform(-.066, .066) for _ in range(3)), rnd.choice(list(DEPTH.values()))]
            print(*probe, offset(*probe), file=stream)
    subprocess.run([str(compiler.DOTNET), str(dll), str(cases)], env=compiler.environment(), check=True)


if __name__ == '__main__':
    run(compiler.ROOT/'tmp/cast-motion/math')
