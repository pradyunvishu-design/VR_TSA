using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    // Lightweight ambient pedestrians for atmosphere. They walk simple loops,
    // have no case logic, and avoid the player by giving way on collision.
    [DisallowMultipleComponent]
    public sealed class AmbientCrowd : MonoBehaviour
    {
        sealed class Walker
        {
            public Transform root;
            public Vector3[] points;
            public int index;
            public float speed;
            public float pause;
            public float sway;
        }

        readonly List<Walker> walkers = new List<Walker>();
        static Material shirt, pants, skin, accent;

        public static void SpawnForScene(Scene scene, int scenarioId)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<AmbientCrowd>()) return;
            var host = new GameObject("Ambient Crowd");
            SceneManager.MoveGameObjectToScene(host, scene);
            var crowd = host.AddComponent<AmbientCrowd>();
            crowd.Build(scenarioId);
        }

        void Build(int scenarioId)
        {
            EnsureMaterials();
            var routes = RoutesFor(scenarioId);
            for (int i = 0; i < routes.Length; i++)
                walkers.Add(MakeWalker(i, routes[i]));
        }

        static void EnsureMaterials()
        {
            if (shirt) return;
            shirt = Mat("Ambient shirt", new Color(.28f, .46f, .58f), .15f);
            pants = Mat("Ambient pants", new Color(.18f, .2f, .24f), .1f);
            skin = Mat("Ambient skin", new Color(.86f, .72f, .62f), .2f);
            accent = Mat("Ambient accent", new Color(.90f, .62f, .32f), .25f);
        }

        static Material Mat(string name, Color color, float gloss)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
            var m = new Material(shader) { name = "PULSE | " + name, hideFlags = HideFlags.DontSave };
            if (m.HasProperty("_Color")) m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            return m;
        }

        static Vector3[][] RoutesFor(int scenarioId)
        {
            if (scenarioId < 0)
            {
                return new[]
                {
                    new [] { new Vector3(-8f,0f,10f), new Vector3(8f,0f,10f), new Vector3(8f,0f,0f), new Vector3(-8f,0f,0f) },
                    new [] { new Vector3(10f,0f,-2f), new Vector3(2f,0f,-8f), new Vector3(-2f,0f,-8f), new Vector3(-10f,0f,-2f) },
                    new [] { new Vector3(0f,0f,-14f), new Vector3(6f,0f,-22f), new Vector3(0f,0f,-30f), new Vector3(-6f,0f,-22f) },
                    new [] { new Vector3(-11f,0f,6f), new Vector3(-4f,0f,14f), new Vector3(4f,0f,14f), new Vector3(11f,0f,6f) }
                };
            }
            switch (scenarioId)
            {
                case 0: return new[] { new [] { new Vector3(-3.8f,0f,1.2f), new Vector3(2.8f,0f,1.2f), new Vector3(2.8f,0f,-2.4f), new Vector3(-3.8f,0f,-2.4f) },
                    new [] { new Vector3(4.2f,0f,-1.2f), new Vector3(4.2f,0f,2.4f), new Vector3(.5f,0f,2.4f), new Vector3(.5f,0f,-1.2f) },
                    new [] { new Vector3(-5.2f,0f,-.4f), new Vector3(-1.4f,0f,2.8f), new Vector3(3.4f,0f,-.2f), new Vector3(-2.2f,0f,-3.1f) } };
                case 1: return new[] { new [] { new Vector3(-4f,0f,-2.2f), new Vector3(4f,0f,-2.2f), new Vector3(4f,0f,2.6f), new Vector3(-4f,0f,2.6f) },
                    new [] { new Vector3(1.5f,0f,3.4f), new Vector3(-3.5f,0f,3.4f), new Vector3(-3.5f,0f,.2f), new Vector3(1.5f,0f,.2f) },
                    new [] { new Vector3(-5f,0f,.8f), new Vector3(-.4f,0f,4.1f), new Vector3(5.1f,0f,1.2f), new Vector3(.6f,0f,-3.4f) } };
                case 2: return new[] { new [] { new Vector3(-6f,0f,2f), new Vector3(6f,0f,2f), new Vector3(6f,0f,-3f), new Vector3(-6f,0f,-3f) },
                    new [] { new Vector3(0f,0f,-5f), new Vector3(7f,0f,-1f), new Vector3(0f,0f,4f), new Vector3(-7f,0f,-1f) },
                    new [] { new Vector3(-8f,0f,.4f), new Vector3(-2f,0f,5.2f), new Vector3(8f,0f,.8f), new Vector3(2.4f,0f,-6.2f) } };
                case 3: return new[] { new [] { new Vector3(-2.4f,0f,-2.5f), new Vector3(2.4f,0f,-2.5f), new Vector3(2.4f,0f,2.8f), new Vector3(-2.4f,0f,2.8f) },
                    new [] { new Vector3(3.5f,0f,1.5f), new Vector3(-3.5f,0f,1.5f), new Vector3(-3.5f,0f,-1.5f), new Vector3(3.5f,0f,-1.5f) },
                    new [] { new Vector3(-4.4f,0f,.2f), new Vector3(.2f,0f,3.6f), new Vector3(4.6f,0f,-.4f), new Vector3(-.8f,0f,-3.4f) } };
                default: return new[] { new [] { new Vector3(-3.5f,0f,1.5f), new Vector3(3.5f,0f,1.5f), new Vector3(3.5f,0f,-2.5f), new Vector3(-3.5f,0f,-2.5f) },
                    new [] { new Vector3(0f,0f,3.2f), new Vector3(4f,0f,.2f), new Vector3(0f,0f,-3.2f), new Vector3(-4f,0f,.2f) },
                    new [] { new Vector3(-5.4f,0f,2.2f), new Vector3(-1.2f,0f,4.4f), new Vector3(5.2f,0f,1.6f), new Vector3(1.4f,0f,-4.1f) } };
            }
        }

        Walker MakeWalker(int index, Vector3[] points)
        {
            var root = new GameObject("Ambient walker " + (index + 1)).transform;
            root.SetParent(transform, false);
            root.localPosition = points[0];
            float tint = .85f + (index % 3) * .08f;
            var top = Mat("Ambient shirt " + index, new Color(.22f * tint, .42f * tint, .55f + index * .05f), .15f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root, false);
            body.transform.localPosition = new Vector3(0f, .95f, 0f);
            body.transform.localScale = new Vector3(.42f, .55f, .32f);
            Paint(body, top, false);
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root, false);
            head.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            head.transform.localScale = Vector3.one * .28f;
            Paint(head, skin, false);
            var sash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sash.name = "Accent";
            sash.transform.SetParent(root, false);
            sash.transform.localPosition = new Vector3(0f, 1.15f, .11f);
            sash.transform.localScale = new Vector3(.26f, .08f, .08f);
            Paint(sash, index % 2 == 0 ? accent : shirt, false);
            Arm(root, "Arm L", new Vector3(-.24f, 1.08f, 0f), top);
            Arm(root, "Arm R", new Vector3(.24f, 1.08f, 0f), top);
            var legs = GameObject.CreatePrimitive(PrimitiveType.Cube);
            legs.name = "Legs";
            legs.transform.SetParent(root, false);
            legs.transform.localPosition = new Vector3(0f, .38f, 0f);
            legs.transform.localScale = new Vector3(.28f, .72f, .2f);
            Paint(legs, pants, false);
            Shoe(root, "Shoe L", new Vector3(-.08f, .06f, .03f));
            Shoe(root, "Shoe R", new Vector3(.08f, .06f, .03f));
            return new Walker { root = root, points = points, index = 0, speed = .7f + (index % 3) * .12f, sway = Random.value * 10f };
        }

        static void Arm(Transform root, string name, Vector3 at, Material mat)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arm.name = name;
            arm.transform.SetParent(root, false);
            arm.transform.localPosition = at;
            arm.transform.localScale = new Vector3(.1f, .22f, .1f);
            Paint(arm, mat, false);
        }

        static void Shoe(Transform root, string name, Vector3 at)
        {
            var shoe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shoe.name = name;
            shoe.transform.SetParent(root, false);
            shoe.transform.localPosition = at;
            shoe.transform.localScale = new Vector3(.12f, .08f, .2f);
            Paint(shoe, pants, false);
        }

        static void Paint(GameObject go, Material mat, bool collider)
        {
            var r = go.GetComponent<Renderer>();
            if (r) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            var c = go.GetComponent<Collider>();
            if (!collider && c) { c.enabled = false; Destroy(c); }
        }

        void Update()
        {
            if (PracticeSession.Get() && PracticeSession.Get().loading) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            for (int i = 0; i < walkers.Count; i++)
            {
                var w = walkers[i];
                if (!w.root || w.points == null || w.points.Length < 2) continue;
                if (w.pause > 0f) { w.pause -= dt; continue; }
                Vector3 target = w.points[w.index];
                Vector3 pos = w.root.localPosition;
                Vector3 flat = target - pos; flat.y = 0f;
                float dist = flat.magnitude;
                if (dist < .08f)
                {
                    w.index = (w.index + 1) % w.points.Length;
                    w.pause = .25f + (i % 2) * .2f;
                    continue;
                }
                Vector3 step = flat / dist * Mathf.Min(dist, w.speed * dt);
                w.root.localPosition = pos + step;
                var look = flat.normalized;
                if (look.sqrMagnitude > .001f)
                    w.root.localRotation = Quaternion.Slerp(w.root.localRotation, Quaternion.LookRotation(look, Vector3.up), dt * 4f);
                w.root.localPosition += new Vector3(0f, Mathf.Sin((Time.time + w.sway) * 4f) * .002f, 0f);
            }
        }
    }
}
