// Execute both production entry points and check every transform / renderer write on the fixture.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using First180.Practice;

sealed partial class Rig
{
    readonly Scene scene=new();
    readonly Dictionary<int,Transform> objects=new();
    readonly Dictionary<int,MeshRenderer> draw=new();
    readonly Dictionary<int,float> target=new();
    readonly HashSet<int> hidden=new();
    readonly HashSet<int> pins=new();
    readonly PracticeRoom room;
    static readonly FixtureFitBuild processor=new();

    Rig(int index)
    {
        var systems=new GameObject {scene=scene,name="Systems"};
        systems.Add(new Transform());
        room=systems.Add(new PracticeRoom {scenarioId=index});
        scene.roots.Add(systems);
        Load(index);
    }

    void Node(int id,int parent,string name,int flags,Vector3 position,float yaw,Vector3 scale)
    {
        var host=new GameObject {name=name,flags=(StaticEditorFlags)flags,scene=scene};
        var tr=host.Add(new Transform {start=position,lossyScale=scale,rotation=new(yaw)});
        objects[id]=tr;
        if (parent==0) scene.roots.Add(host);
        else { tr.parent=objects[parent];tr.parent.children.Add(tr); }
    }

    void Surface(int id,string path,Vector3 center,Vector3 size,string material)
    {
        var host=objects[id].gameObject;
        host.Add(new MeshFilter {sharedMesh=new Mesh {bounds=(center,size),name=path==""?"Cube":"default",path=path}});
        draw[id]=host.Add(new MeshRenderer {sharedMaterial=new UnityEngine.Object {path=material}});
    }

    void Support(int id,Vector3 center,Vector3 size) =>
        objects[id].gameObject.Add(new BoxCollider {center=center,size=size});

    void Expect(int item,float height,int dish,int table)
    {
        expected.Add((item,dish,table));
        pins.Add(item);pins.Add(dish);target.Add(item,height);
        if (table!=0) { hidden.Add(dish);pins.Add(table); }
    }

    public void Verify(int passes)
    {
        foreach (var (id,tr) in objects)
        {
            bool moved=passes!=0 && target.ContainsKey(id);
            float y=moved?target[id]:tr.start.y;
            if (tr.writes!=(moved?1:0) || Math.Abs(tr.position.y-y)>.000001f ||
                tr.start.x!=tr.position.x || tr.start.z!=tr.position.z)
                throw new Exception($"Unexpected writes or position at {id}, count {tr.writes}, y {tr.position.y} expected {y}");
            if (!draw.TryGetValue(id,out var renderer)) continue;
            bool suppress=passes!=0 && hidden.Contains(id);
            if (renderer.writes!=(suppress?1:0) || renderer.enabled==suppress)
                throw new Exception($"Unexpected renderer writes at {id}");
        }
    }

    static int NegativeTests(int index)
    {
        var methods=new List<Action<Rig,int>> {
            (r,i)=>r.objects[i].start.y+=.002f,
            (r,i)=>r.objects[i].lossyScale.x+=.01f,
            (r,i)=>r.objects[i].rotation=new(r.objects[i].rotation.angle+2f),
            (r,i)=>r.objects[i].gameObject.flags=0,
            (r,i)=>r.objects[i].gameObject.Add(new BoxCollider()),
            (r,i)=>r.objects[i].parent.gameObject.Add(new Component()),
            (r,i)=>r.objects[i].gameObject.name+=" moved",
            (r,i)=>r.objects[i].gameObject.activeInHierarchy=false,
            (r,i)=>r.draw[i].isPartOfStaticBatch=true,
            (r,i)=>r.objects[i].GetComponents<MeshFilter>()[0].sharedMesh.bounds=default,
            (r,i)=>{
                var mesh=r.objects[i].GetComponents<MeshFilter>()[0].sharedMesh;
                mesh.path="Assets/moved.obj";mesh.name="different";
            },
            (r,i)=>r.objects[i].children.Add(new Transform()),
            (r,i)=>r.objects[i].parent.children.Add(r.objects[i]),
        };
        int n=0;
        // Each touched or inspected pin belongs to at least one setting. Invalidating
        // one must block that exact setting and never hide a bowl without its salad.
        var reference=new Rig(index);
        foreach (var pin in reference.pins)
        {
            var cases=new List<Action<Rig,int>>(methods);
            if (!reference.expected.Any(x=>x.table==pin))
            {
                cases.Add((r,i)=>r.draw[i].sharedMaterial.path="Assets/user artwork.mat");
                cases.Add((r,i)=>r.draw[i].visible=false);
            }
            else if (reference.objects[pin].name!="Tray slide")
            {
                cases.Add((r,i)=>{
                    var tr=r.objects[i];
                    if (tr.name=="default") tr=tr.parent.parent;
                    tr.GetComponents<BoxCollider>()[0].size.x+=.03f;
                });
            }
            foreach (var change in cases)
            {
                var r=new Rig(index);
                change(r,pin);
                processor.OnProcessScene(r.scene,new BuildReport());
                foreach (var group in r.expected)
                {
                    bool skip=group.item==pin || group.dish==pin || group.table==pin;
                    if (skip && r.objects[group.item].writes!=0)
                        throw new Exception($"Unsafe placement on altered pin {pin}, test {n}");
                    if (group.table!=0 && r.objects[group.item].writes!=r.draw[group.dish].writes)
                        throw new Exception($"Unpaired hide on {pin}, test {n}");
                }
                n++;
            }
        }
        return n;
    }

    readonly List<(int item,int dish,int table)> expected=new();

    static void Main()
    {
        foreach (var index in new[]{0,1})
        {
            var r=new Rig(index);
            BuildPipeline.isBuildingPlayer=false;
            Application.started=EditorApplication.isPlayingOrWillChangePlaymode=false;
            processor.OnProcessScene(r.scene,null);
            FixtureFit.Apply(r.room);
            r.Verify(0);
            EditorApplication.isPlayingOrWillChangePlaymode=true;
            processor.OnProcessScene(r.scene,new BuildReport()); // AssetBundle context
            r.Verify(0);
            processor.OnProcessScene(r.scene,null);
            r.Verify(1);
            Application.started=true;
            FixtureFit.Apply(r.room);
            FixtureFit.Apply(r.room);
            r.Verify(1);
            var fallback=new Rig(index);
            FixtureFit.Apply(fallback.room);
            FixtureFit.Apply(fallback.room);
            fallback.Verify(1);
            Application.started=EditorApplication.isPlayingOrWillChangePlaymode=false;
            BuildPipeline.isBuildingPlayer=true;
            var baked=new Rig(index);
            processor.OnProcessScene(baked.scene,new BuildReport());
            processor.OnProcessScene(baked.scene,new BuildReport());
            baked.Verify(1);

            var changed=new Rig(index);
            changed.scene.path+=" copy";
            processor.OnProcessScene(changed.scene,new BuildReport());
            changed.Verify(0);
            var wrong=new Rig(index);
            wrong.room.scenarioId=3;
            processor.OnProcessScene(wrong.scene,new BuildReport());
            wrong.Verify(0);
            int tests=NegativeTests(index);
            Console.WriteLine($"PASS scene {index} • {r.target.Count} moved and {r.hidden.Count} suppressed exactly once, "+
                $"{r.objects.Count} transforms checked, {tests} altered-pin tests");
        }
    }
}
