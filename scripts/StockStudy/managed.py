"""Run the unchanged stock scripts against .NET test doubles. Optional --compile
checks the full runtime source against four installed Unity reference sets.
No Unity process or downloads. Compiler files stay in a temporary directory.
"""
import argparse
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"PracticeQA"))
import compile as compiler


def run(whole):
    with TemporaryDirectory(dir=HERE) as temp:
        compiler.WORK=Path(temp)
        root=compiler.DEFAULT_PROJECT/"Assets/Practice/Scripts"
        sources=[HERE/"Fixture.cs",root/"TreatmentTool.cs",root/"ScenarioCatalog.cs",root/"Encounter.cs",
                 root/"Incidents/CaseMetrics.cs",*sorted((root/"StationStock").glob("*.cs"))]
        refs=list((compiler.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        out=Path(temp)/"CheckStock.dll"
        compiler.compile_cs(out,sources,refs,[],executable=True)
        out.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        subprocess.run([str(compiler.DOTNET),str(out)],check=True,cwd=temp,env=compiler.environment())
        if whole:
            for platform in ("mac","mac-new","win","quest"):
                compiler.check(compiler.DEFAULT_PROJECT,platform)


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--compile",action="store_true")
    run(parser.parse_args().compile)
