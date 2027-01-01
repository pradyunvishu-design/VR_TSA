using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    // Connect the authored exhibits to the practice session after the additive load.
    public class LobbyConnections : MonoBehaviour
    {
        public bool Ready { get; private set; }
        public GalleryWing Wing { get; private set; }
        AsyncOperation adding;
        internal bool Adding=>adding!=null && !adding.isDone;
        [Tooltip("Preview single-layer Editor photographs instead of the paired room views.")]
        public bool useScenePhotos;
        readonly Renderer[] panes = new Renderer[5];
        bool staticView, lastPhotos;
        PracticeSession session;

        void Awake()
        {
            session=PracticeSession.Get();
            session.loadingHub=this;
        }

        void LateUpdate()
        {
            if (!Ready || !session || staticView == session.reducedMotion && lastPhotos == useScenePhotos) return;
            BindPanes();
        }

        void BindPanes()
        {
            staticView = session.reducedMotion;
            lastPhotos = useScenePhotos;
            foreach (var location in ScenarioCatalog.All)
            {
                var pane=panes[location.id];
                if (!pane) continue;
                var view = useScenePhotos ? null : WindowViews.Load(location.id);
                if (!view) view = Resources.Load<Material>("LocationViews/" + location.scene);
                if (!view && useScenePhotos) view = WindowViews.Load(location.id);
                var original=pane.transform.parent.Find("Scenario Symbol");
                if (original) original.gameObject.SetActive(!view);
                pane.enabled = view;
                if (!view) continue;
                if (pane.sharedMaterial != view) pane.sharedMaterial = view;
                WindowViews.SetReducedMotion(pane, staticView);
            }
        }
        // Terminal failure is distinct from readiness. A learner can use the
        // case list, but rehearsal cannot restore a profile into a broken hub.
        public bool Failed { get; private set; }
        public IEnumerator Start()
        {
            var setup = ConnectGallery();
            while (true)
            {
                bool more;
                try { more = setup.MoveNext(); }
                catch (System.Exception error)
                {
                    Failed = true;
                    Debug.LogException(error, this);
                    break;
                }
                if (!more) break;
                yield return setup.Current;
            }
        }

        IEnumerator ConnectGallery()
        {
            // The training shell already owns the player, camera and input. At handoff it
            // only needs the review environment. Reload the original gallery on return.
            if (session.dashboard)
            {
                var panel = FindAnyObjectByType<SpatialPanel>();
                if (panel && panel.PrepareReviewStudio())
                {
                    Ready = true;
                    yield break;
                }
            }
            const string lobbyName = "FIRST180_Lobby";
            if (!Application.CanStreamedLevelBeLoaded(lobbyName))
            {
                throw new System.InvalidOperationException("Gallery scene missing. Training is available from the menu.");
            }
            adding=SceneManager.LoadSceneAsync(lobbyName,LoadSceneMode.Additive);
            if (adding == null) throw new System.InvalidOperationException("Gallery load was rejected.");
            yield return adding;
            var lobby=SceneManager.GetSceneByName(lobbyName);
            if (!lobby.isLoaded) throw new System.InvalidOperationException("Gallery did not finish loading.");
            var hub = FindAnyObjectByType<PracticeRoom>();
            // The optional exploration wing opens the south wall of the lobby.
            // Build it before the sign scan so its lettering joins the atlas.
            Wing = GalleryWing.Build(lobby, hub && hub.scenarioId < 0 ? hub : null);
            var signs=new List<TextMesh>();
            Transform hall = null;
            foreach(var root in lobby.GetRootGameObjects())
            {
                if (root.name == "PULSE - TRAINING LOBBY") hall = root.transform;
                signs.AddRange(root.GetComponentsInChildren<TextMesh>(true));
                foreach(var camera in root.GetComponentsInChildren<Camera>(true)) camera.enabled=false;
                foreach(var listener in root.GetComponentsInChildren<AudioListener>(true)) listener.enabled=false;
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                {
                    FitGallerySurface(t);
                    for(int i=0;i<ScenarioCatalog.All.Length;i++)
                    {
                        string prefix=(i+1).ToString("00")+" - ";
                        if(!t.name.StartsWith(prefix) || !t.name.Contains(ScenarioCatalog.All[i].title.ToUpperInvariant())) continue;
                        var p=t.gameObject.AddComponent<PracticePortal>();p.scenarioId=i;p.label=ScenarioCatalog.All[i].title;
                        foreach(var text in t.GetComponentsInChildren<TextMesh>())if(text.name=="Offline Label")text.text="WALK UP OR SELECT";
                        AddLocationView(t, ScenarioCatalog.All[i]);
                        var entrance=new GameObject("Runtime entrance / "+p.label);
                        entrance.transform.SetParent(t,false);entrance.transform.localPosition=new Vector3(0,1.2f,-0.8f);
                        var trigger=entrance.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(3,2.4f,2);
                        var body=entrance.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
                        entrance.AddComponent<PortalEntryTrigger>().portal=p;
                        Debug.Log("Connected lobby entrance: "+t.name);
                    }
                }
            }
            BindPanes();
            BindGalleryLettering(signs);
            GalleryDesign.Apply(lobby);
            if (Wing) Wing.OpenFinishes(hall);
            if (hub && hub.scenarioId < 0)
            {
                hub.WelcomeVisitors(lobby);
                hub.OpenGallery(lobby);
            }
            // Re-enter the gallery at the doorway the learner left from. Applying
            // it before Ready clears session.loading keeps input and the trigger
            // volumes from seeing a one-frame stop at the overview spawn.
            var player = FindAnyObjectByType<PracticePlayer>();
            if (player && !session.dashboard) session.RestoreHubEntrance(player);
            Ready=true;
        }
        void BindGalleryLettering(List<TextMesh> signs)
        {
            // The built-in TextMesh shader draws signs through opaque world-space menus.
            var material=Resources.Load<Material>("PracticeGalleryLettering");
            var fallbackFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach(var sign in signs)
            {
                if (!sign.font) sign.font=fallbackFont;
                sign.GetComponent<MeshRenderer>().sharedMaterial=material;
            }
            var atlas=gameObject.AddComponent<WorldSignAtlas>();
            atlas.signs=signs.ToArray();
            atlas.Refresh();
        }
        static void FitGallerySurface(Transform surface)
        {
            if (surface.name!="Gallery Floor" && surface.name!="Inset Floor" && surface.name!="Tree Well" && surface.name!="Soil Bed") return;
            if (!surface.TryGetComponent<CapsuleCollider>(out var capsule) || !surface.TryGetComponent<MeshFilter>(out var mesh)) return;
            // Wide, shallow cylinder primitives expand their capsule collider into a dome.
            capsule.enabled=false;
            var floor=surface.gameObject.AddComponent<MeshCollider>();
            floor.sharedMesh=mesh.sharedMesh;
        }
        void AddLocationView(Transform exhibit, ScenarioDefinition destination)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = destination.location + " window";
            plate.transform.SetParent(exhibit,false);
            plate.transform.localPosition = new Vector3(0,3.55f,-.268f);
            plate.transform.localScale = new Vector3(2.12f,1.06f,1);
            var surface=plate.GetComponent<Collider>();
            surface.enabled=false;
            Destroy(surface);
            var pane=plate.GetComponent<Renderer>();
            pane.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            pane.receiveShadows=false;
            panes[destination.id]=pane;
            var label = exhibit.Find("Training Label");
            if (label && label.TryGetComponent<TextMesh>(out var text)) text.text = destination.location.ToUpperInvariant();
        }
    }
}
