using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // One combined, non-interactive surface per cart. Use the actual loaded stock,
    // including substitutions and the uniform four-sided layout in assessment.
    internal sealed class InstrumentDeck : MonoBehaviour
    {
        static readonly string[] Types={"safety","call","monitor","water","pressure","tourniquet",
            "protect","shelter","backblows","thrusts","rub","loosen","epinephrine","preserve"};
        static readonly int Focus=Shader.PropertyToID("_Focus");
        readonly List<TreatmentTool> stock=new List<TreatmentTool>(12);
        readonly List<Renderer> replaced=new List<Renderer>(28);
        Mesh mesh;
        Material finish;
        MeshRenderer display;
        PracticeRoom room;
        PracticePlayer player;
        VRInteractionManager rig;
        TreatmentManager care;
        ResponseKit kit;
        LineRenderer left,right;
        MaterialPropertyBlock properties;
        Vector4 focus=new Vector4(-1,-1,0,0);

        internal static void Install(PracticeRoom owner)
        {
            var manager=owner.GetComponent<TreatmentManager>();
            if (!manager || owner.scenarioId<0) return;
            var shader=Resources.Load<Shader>("InstrumentDeck");
            var sheet=Resources.Load<Texture2D>("DeckPrint");
            if (!sheet || !shader || sheet.width!=2048 || sheet.height!=1024 ||
                (!shader.isSupported && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)) return;
            var roots=owner.gameObject.scene.GetRootGameObjects();
            PracticePlayer visitor=null;
            Transform main=null;
            foreach(var root in roots)
            {
                if (!visitor) visitor=root.GetComponentInChildren<PracticePlayer>();
                if (root.name=="Interactive response equipment") main=root.transform;
            }
            for(int i=0;i<2;i++)
            {
                var box=manager.Kit(i);
                if (!box) continue;
                var cart=box.transform.parent;
                if (!cart || cart.name!="Response cart" || cart.GetComponent<InstrumentDeck>()) continue;
                var top=cart.Find("Instrument worktop");
                if (!top || top.localScale!=new Vector3(2.62f,.09f,2.05f) || cart.lossyScale!=Vector3.one) continue;
                var uniform=cart.Find("Assessment supplies");
                var gear=uniform ? uniform : i==0 ? main : cart.parent.Find("South response equipment");
                if (!gear || !gear.gameObject.activeInHierarchy) continue;
                var deck=cart.gameObject.AddComponent<InstrumentDeck>();
                deck.room=owner;
                deck.kit=box;
                deck.care=manager;
                deck.player=visitor;
                if (visitor) deck.rig=visitor.GetComponent<VRInteractionManager>();
                if (!deck.Build(gear,uniform!=null,sheet,shader)) Destroy(deck);
            }
        }

        bool Build(Transform gear,bool exam,Texture2D sheet,Shader shader)
        {
            var vertices=new List<Vector3>(112);
            var surface=new List<Vector4>(112);
            var print=new List<Vector4>(112);
            var indices=new List<int>(168);
            int target=99;
            void Plate(Vector3 at,Quaternion turn,float w,float h,int kind,int cell=0,bool pale=false)
            {
                int start=vertices.Count;
                for (int i=0;i<4;i++)
                {
                    float x=(i>=2 ? .5f : -.5f)*w;
                    float z=(i==1 || i==2 ? .5f : -.5f)*h;
                    vertices.Add(at+turn*new Vector3(x,0,z));
                    surface.Add(new Vector4(x,z,w*.5f,h*.5f));
                    print.Add(new Vector4(kind,target,cell,pale?1:0));
                }
                indices.Add(start);indices.Add(start+1);indices.Add(start+2);
                indices.Add(start);indices.Add(start+2);indices.Add(start+3);
            }

            void Label(Vector3 at,Quaternion turn,float w,int cell,bool flat=false)
            {
                var tilt=flat ? turn : turn*Quaternion.Euler(-10,0,0);
                at.y=flat ? .8995f : .902f+w*.023f;
                Plate(at,tilt,w,w*.263f,2,cell);
            }

            var identity=Quaternion.identity;
            var reverse=Quaternion.Euler(0,180,0);
            Plate(Vector3.up*.896f,identity,2.598f,2.028f,0);
            foreach (Transform piece in gear)
            {
                if (!piece.TryGetComponent<TreatmentTool>(out var tool)) continue;
                int id=System.Array.IndexOf(Types,tool.actionId);
                if (id<0 || id==13 && piece.gameObject.activeSelf) return false;
                var point=transform.InverseTransformPoint(piece.position);
                if (Mathf.Abs(point.y-.98f)>.01f || Mathf.Abs(point.x)>1.1f || Mathf.Abs(point.z)>.82f) return false;
                point.y=.897f;
                var turn=Quaternion.Inverse(transform.rotation)*piece.rotation;
                if (!piece.gameObject.activeSelf)
                {
                    // A personal trainer or recovery container does not live on this shelf.
                    // No grab cue, label or fake spare at its old position.
                    target=99;
                    Label(point,identity,.584f,id==12 ? 19 : 20,true);
                    continue;
                }
                target=stock.Count;
                stock.Add(tool);
                bool dark=id==1 || id==5 || id==7;
                if (exam && tool.Gesture)
                {
                    Plate(point,turn,.384f,.266f,1);
                    Label(point,turn,.348f,id);
                }
                else
                {
                    float w=exam ? .387f : .778f;
                    float h=exam ? .446f : .602f;
                    Plate(point+turn*Vector3.back*(exam?.051f:.056f),turn,w,h,1,0,dark);
                    Label(point+turn*Vector3.back*(exam?.198f:.249f),turn,exam?.34f:.529f,id);
                }
            }
            if (stock.Count < 4 || exam && stock.Count!=12) return false;
            target=stock.Count;
            Plate(new Vector3(.85f,.897f,.65f),reverse,.794f,.602f,1);
            Label(new Vector3(.85f,0,.913f),reverse,.367f,17,true);
            target=99;
            if (exam) Label(Vector3.zero,identity,.747f,18,true);
            else
            {
                // Use free rear bays only. The workshop has a tool in both.
                bool clear=true;
                foreach(var tool in stock)
                {
                    var p=transform.InverseTransformPoint(tool.transform.position);
                    if (p.z>.4f && p.x>-.35f) clear=false;
                }
                if (clear) Label(new Vector3(0,0,.662f),reverse,.617f,16,true);
            }
            mesh=new Mesh { name="Instrument inserts" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,surface);
            mesh.SetUVs(1,print);
            mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            finish=new Material(shader){ mainTexture=sheet };
            var obj=new GameObject("Printed instrument deck");
            obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            display=obj.AddComponent<MeshRenderer>();
            display.sharedMaterial=finish;
            display.shadowCastingMode=ShadowCastingMode.Off;
            properties=new MaterialPropertyBlock();
            // Preserve all original text, geometry and collision for the fallback.
            foreach(var r in gear.GetComponentsInChildren<MeshRenderer>())
                if (r.name=="Equipment label" || r.name=="Stock label" || r.name=="Enamel") Hide(r);
            if (!exam)
                foreach(Transform part in transform)
                    if (part.name.EndsWith(" tray label",System.StringComparison.Ordinal) &&
                        part.TryGetComponent<MeshRenderer>(out var r)) Hide(r);
            return true;
        }

        void Hide(Renderer source)
        {
            if (source.forceRenderingOff) return;
            replaced.Add(source);
            source.forceRenderingOff=true;
        }

        int Aim(Ray ray,float reach)
        {
            if (!Physics.Raycast(ray,out var hit,reach,~0,QueryTriggerInteraction.Collide)) return -1;
            var tool=hit.collider.GetComponentInParent<TreatmentTool>();
            if (tool && care.AvailableTool(tool)) return stock.IndexOf(tool);
            if (kit && kit.Available && kit.transform.parent==transform &&
                hit.collider.TryGetComponent<ScenarioProp>(out var prop) && prop.Available(hit.distance) &&
                hit.collider.transform==kit.Handle) return stock.Count;
            return -1;
        }

        int Beam(Transform hand,ref LineRenderer beam)
        {
            if (!hand || !hand.gameObject.activeInHierarchy) return -1;
            if (!beam) beam=hand.GetComponent<LineRenderer>();
            if (!beam || !beam.enabled || beam.positionCount!=2) return -1;
            var origin=beam.GetPosition(0);
            var delta=beam.GetPosition(1)-origin;
            if (delta.sqrMagnitude<.0001f) return -1;
            return Aim(new Ray(origin,delta),Mathf.Min(2.5f,delta.magnitude+.008f));
        }

        void LateUpdate()
        {
            if (!display || !player || !room || !care) return;
            int a=-1,b=-1;
            var eye=player.view;
            if (eye && !room.Suspended && !care.held && !room.WorkspaceOpen &&
                !(room.Talk && room.Talk.OwnsInput) && (eye.transform.position-transform.position).sqrMagnitude<23f)
            {
                if (VRInteractionManager.Active && rig)
                {
                    a=Beam(rig.leftHand,ref left);
                    b=Beam(rig.rightHand,ref right);
                }
                else if (!VRInteractionManager.Active)
                {
                    var look=eye.transform;
                    a=Aim(new Ray(look.position,look.forward),3);
                }
            }
            if (focus.x==a && focus.y==b) return;
            focus=new Vector4(a,b,0,0);
            properties.SetVector(Focus,focus);
            display.SetPropertyBlock(properties);
        }

        void OnDestroy()
        {
            foreach (var source in replaced) if (source) source.forceRenderingOff=false;
            if (display) Destroy(display.gameObject);
            if (mesh) Destroy(mesh);
            if (finish) Destroy(finish);
        }
    }
}
