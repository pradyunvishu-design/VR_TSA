using UnityEngine;
using static First180.Practice.LandingPolicy;

namespace First180.Practice
{
    // Extend only the south boundary in the loaded instance. The clinical scene, cast
    // navigation mesh and return door keep their authored coordinates.
    internal static class ArrivalCourt
    {
        static readonly string[] Models = { "BookCourt", "MarketCourt", "FreightCourt", "DraftCourt", "SummitCourt" };
        internal const string Group = "Arrival court";

        internal static void Install(PracticeRoom room, PracticeSession session)
        {
            int id = room.scenarioId;
            if ((uint)id >= Models.Length || session.Presenting) return;
            Transform art = null;
            PracticePlayer player = null;
            foreach (var item in room.gameObject.scene.GetRootGameObjects())
            {
                if (item.name == "Location art") art = item.transform;
                if (!player) player = item.GetComponentInChildren<PracticePlayer>();
            }
            if (!art || !player || art.Find(Group)) return;
            var shell = art.Find("PULSE simulation enclosure");
            var finish = art.Find("Venue finishes");
            if (!finish) return;
            BoxCollider edge = null, rail = null;
            if (id == 4)
            {
                foreach (var part in art.GetComponentsInChildren<BoxCollider>())
                    if (part.name == "Trail boundary" && Mathf.Abs(part.bounds.center.z - Threshold) < .02f)
                        edge = part;
                    else if (part.name == "Rail" && part.bounds.size.x > 18) rail = part;
                if (!rail) return;
            }
            else if (shell && shell.Find("Entry"))
                edge = shell.Find("Entry").GetComponent<BoxCollider>();
            if (!edge || !edge.enabled || Mathf.Abs(edge.bounds.center.z - Threshold) > .03f ||
                edge.bounds.size.x < 19 || !VenueDesign.Install(art, Models[id], Group+" art")) return;

            float x = Entrance(id), gap = Opening(id);
            var root = new GameObject(Group).transform;
            root.SetParent(art,false);
            root.position = new Vector3(x,0,Threshold);
            art.Find(Group+" art").position=root.position;
            void Solid(string title, float px, float z, float w, float h, float depth, float bottom=0)
            {
                var shape = new GameObject(title).AddComponent<BoxCollider>();
                shape.transform.SetParent(root,false);
                shape.transform.localPosition = new Vector3(px,bottom+h*.5f,z);
                shape.size = new Vector3(w,h,depth);
            }

            var clip = new MaterialPropertyBlock();
            foreach(var renderer in finish.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.GetPropertyBlock(clip);
                clip.SetVector("_WingClipMin", new Vector4(x-gap,-.01f,Threshold-.71f,0));
                clip.SetVector("_WingClipMax", new Vector4(x+gap,2.91f,Threshold+.64f,0));
                // The old scree extends above the new deck. Keep the trees outside its perimeter.
                if (id==4 && renderer.name=="Lookout escarpment")
                {
                    clip.SetVector("_WingClipMin",new Vector4(x-6,-.2f,Threshold-CourtDepth,0));
                    clip.SetVector("_WingClipMax",new Vector4(x+6,3,Threshold+.35f,0));
                }
                clip.SetFloat("_WingClipOn", 1);
                renderer.SetPropertyBlock(clip);
            }
            if (id < 2 && shell.Find("Observation station"))
                foreach (var part in shell.Find("Observation station").GetComponentsInChildren<Renderer>())
                    part.enabled = false;
            var bounds = edge.bounds;
            edge.enabled = false;
            if (rail) rail.enabled = false;
            float left = x-gap-bounds.min.x, right = bounds.max.x-x-gap;
            Solid("West return",-gap-left/2,0,left,3,.2f);
            Solid("East return",gap+right/2,0,right,3,.2f);
            Solid(CourtFloor,0,-CourtDepth/2,12,.24f,CourtDepth,-.24f);
            Solid("Far edge",0,-7.56f,12.1f,3,.16f);
            foreach (int sign in new[]{-1,1})
            {
                float wing = 6-gap;
                Solid("Return rail",sign*(gap+wing/2),-.17f,wing,3,.38f);
                Solid("Door jamb",sign*gap,-.06f,.17f,3,.82f);
                Solid("Side edge",sign*5.93f,-3.8f,.24f,3,7.6f);
                if(id!=4) Solid("Cabinet",sign*4.25f,-7.09f,3.36f,2.2f,.86f);
                switch(id)
                {
                    case 0:
                        Solid("Bistro table",sign*4.13f,-3.56f,1.34f,.74f,1.34f);
                        foreach(int seat in new[]{-1,1}) Solid("Reading chair",sign*4.13f,-3.56f+seat*1.06f,.62f,.91f,.62f);
                        Solid("Planter",sign*5.23f,-5.93f,.66f,1.65f,.66f);
                        break;
                    case 1: Solid("Market stall",sign*4.13f,-3.58f,1.42f,1.2f,3.06f); break;
                    case 2: Solid("Freight island",sign*4.13f,-3.58f,1.48f,1.45f,3.27f); break;
                    case 3: Solid("Prototype bench",sign*4.13f,-3.58f,1.38f,1.35f,3.28f); break;
                    case 4: Solid("Summit island",sign*4.13f,-3.58f,1.68f,2.3f,2.48f); break;
                }
            }
            Physics.SyncTransforms();
            if (!session.certification)
                player.Teleport(new Vector3(x,.035f,Threshold-5.8f),0);
            room.court = root;
        }
    }

    public partial class PracticeRoom
    {
        internal Transform court;
    }
}
