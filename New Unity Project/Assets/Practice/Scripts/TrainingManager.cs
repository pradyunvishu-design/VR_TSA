using UnityEngine;

namespace First180.Practice
{
    // The cast retargets the treatment sockets at order 420.
    [DefaultExecutionOrder(490)]
    public class TrainingManager : MonoBehaviour
    {
        public string currentInstruction;
        public int attemptErrors,masteryScore;
        PracticeRoom room;
        TreatmentTarget[] targets;
        TreatmentTarget guidedSite;
        MeshRenderer guide;
        Mesh guideMesh;
        Material guideInk;
        TreatmentTool[] tools;
        Light[] guides;
        string previous;
        float refresh;

        void Start()
        {
            room=GetComponent<PracticeRoom>();
            targets=FindObjectsByType<TreatmentTarget>();
            tools=FindObjectsByType<TreatmentTool>();
            guides=new Light[tools.Length];
            // The authored spheres are hit volumes. Never render a solid
            // collider over a wound or under a user's hand.
            foreach(var target in targets)
                if(target.TryGetComponent<Renderer>(out var marker)) marker.enabled=false;
            for(int i=0;i<tools.Length;++i) guides[i]=tools[i].GetComponent<Light>();
            Update();
        }

        void Update()
        {
            if(!room) return;
            var visit=room.encounter;
            bool hints=!room.Assessment && visit!=null && visit.SelectedPatient==0 && !room.Suspended &&
                room.EmergencyActive && !room.SelectingPatient && !room.SelectingCondition && !visit.CareComplete;
            attemptErrors=visit?.Mistakes??0;
            masteryScore=room.result?.score??0;
            string action=hints?visit.NextAction:"";
            if(previous!=action || Time.unscaledTime>=refresh)
            {
                currentInstruction=hints?room.CurrentTrainingInstruction:"";
                refresh=Time.unscaledTime+.2f;
            }
            if(previous==action) return;
            previous=action;
            // Personal equipment and an unassisted visual check never need a trip to
            // a highlighted cart or a bright point on the patient's face.
            bool physical=hints && action is not ("safety" or "monitor" or "call");
            guidedSite=null;
            // The recovery exercise takes place at the carrier, off the patient.
            if(physical && action!="preserve")
                foreach(var site in targets)
                    if(site && site.patientId==0 && site.Accepts(action)) { guidedSite=site; break; }
            for(int i=0;i<tools.Length;++i)
                if(guides[i] && tools[i])
                    guides[i].enabled=physical && !tools[i].Gesture && tools[i].actionId==action;
        }

        // One depth-tested sight per room, without a collider. The cutouts
        // leave the patient, device tip and the centre of the reticle visible.
        void LateUpdate()
        {
            var eye=guidedSite && guidedSite.isActiveAndEnabled && room && !room.Suspended &&
                !room.Assessment && room.encounter.NextAction==previous ? Camera.main : null;
            if(!eye)
            {
                if(guide) guide.enabled=false;
                return;
            }
            if(!guide && !CreateGuide()) return;
            var point=guidedSite.transform.position;
            var toward=eye.transform.position-point;
            float distance=toward.magnitude;
            guide.enabled=distance>.18f && distance<5f;
            if(!guide.enabled) return;
            // Keep the same surface in both eyes. Do not draw through the
            // torso when the indicated contact belongs on the opposite side.
            var normal=toward/distance;
            guide.transform.SetPositionAndRotation(point+normal*.018f,
                Quaternion.LookRotation(normal,eye.transform.up));
            guide.transform.localScale=Vector3.one*Mathf.Clamp(distance*.052f,.053f,.10f);
        }

        bool CreateGuide()
        {
            var shader=Shader.Find("FIRST180/World lettering");
            if(!shader) return false;
            var root=new GameObject("Training • placement guide");
            root.transform.SetParent(transform,false);
            const int steps=12;
            var vertices=new Vector3[4*(steps+1)*4];
            var colors=new Color32[vertices.Length];
            var triangles=new int[4*steps*18];
            var edge=new Color32(7,34,40,210);
            var mint=new Color32(134,255,225,250);
            int v=0,t=0;
            for(int arc=0;arc<4;arc++)
            for(int i=0;i<=steps;i++)
            {
                float angle=(arc*90+15+i*60f/steps)*Mathf.Deg2Rad;
                var outward=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                for(int band=0;band<4;band++,v++)
                {
                    vertices[v]=outward*(band switch {0=>.88f,1=>.94f,2=>1.04f,_=>1.10f});
                    colors[v]=band==0 || band==3 ? edge : mint;
                    if(i==0 || band==0) continue;
                    triangles[t++]=v-5; triangles[t++]=v-4; triangles[t++]=v;
                    triangles[t++]=v-5; triangles[t++]=v; triangles[t++]=v-1;
                }
            }
            guideMesh=new Mesh {name="Open placement guide",vertices=vertices,colors32=colors,triangles=triangles};
            root.AddComponent<MeshFilter>().sharedMesh=guideMesh;
            guide=root.AddComponent<MeshRenderer>();
            guide.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            guide.receiveShadows=false;
            guideInk=new Material(shader){name="Training guide ink",color=Color.white};
            guide.sharedMaterial=guideInk;
            return true;
        }

        void OnDisable()
        {
            if(guide) guide.enabled=false;
        }

        void OnDestroy()
        {
            if(guideMesh) Destroy(guideMesh);
            if(guideInk) Destroy(guideInk);
        }
    }
}
