"""Run production case, hinge, insert and tool interactions in managed test doubles."""
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
import json

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"PracticeQA"))
import compile as qa


def doubles():
    # Reuse the stock fixture's scene graph. Add the unit box, world-space
    # transforms and vector members needed for the hinge and delivery tests.
    src=(HERE.parent/"StockStudy/Fixture.cs").read_text().split("namespace First180.Practice")[0]
    src=src.replace("public static Vector3 up", """
        public float y {get;set;}=y;
        public float sqrMagnitude=>x*x+y*y+z*z;
        public static Vector3 operator -(Vector3 a,Vector3 b)=>a+(-b);
        public static Vector3 operator -(Vector3 a)=>a*(-1);
        public static Vector3 ProjectOnPlane(Vector3 v,Vector3 up)=>new(v.x,0,v.z);
        public static Vector3 down=>new(0,-1,0);
        public static Vector3 up""")
    src=src.replace("public static Quaternion identity", """
        public static Quaternion LookRotation(Vector3 d)=>new(0,MathF.Atan2(d.x,d.z)*180/MathF.PI,0);
        public static Quaternion identity""")
    src=src.replace("public Vector3 lossyScale", """
        public Vector3 position=>parent?parent.position+localPosition:localPosition;
        public Quaternion rotation=>localRotation;
        public Vector3 InverseTransformDirection(Vector3 v)=>v;
        public void SetPositionAndRotation(Vector3 p,Quaternion q){localPosition=p;localRotation=q;}
        public Vector3 lossyScale""")
    src=src.replace("class Mesh:Object {}", "class Mesh:Object { public Mesh bounds=>this; public Vector3 size=>Vector3.one; }")
    src=src.replace("class Camera:Component {}", "class Camera:Component { public static Camera main=>null; }")
    return src


def run():
    paths=qa.DEFAULT_PROJECT/"Assets/Practice/Scripts"
    files=[paths/(file+".cs") for file in ("FieldKit/ResponseKit","FieldKit/KitMechanism",
           "FieldKit/CaseAccessTray","TreatmentTool","Incidents/DeliveryPoint")]
    with TemporaryDirectory(dir=HERE) as temp:
        qa.WORK=Path(temp)
        shim=qa.WORK/"Scene.cs"
        shim.write_text(doubles())
        assembly=qa.WORK/"CaseAccess.dll"
        refs=list((qa.NETSDK/"packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0/*.dll"))
        qa.compile_cs(assembly,[shim,HERE/"Checks.cs",*files],refs,[],executable=True)
        assembly.with_suffix(".runtimeconfig.json").write_text(json.dumps({"runtimeOptions":{
            "tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}))
        subprocess.run([str(qa.DOTNET),str(assembly)],check=True,cwd=temp,env=qa.environment())


if __name__=="__main__":run()
