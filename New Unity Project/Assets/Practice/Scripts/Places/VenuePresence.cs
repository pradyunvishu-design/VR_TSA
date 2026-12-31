using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    // Scene life inspired by VR presence: floating motes, a key light, and a
    // short emergency tone shift. No colliders, no scoring, no diagnosis hints.
    [DefaultExecutionOrder(540)]
    [DisallowMultipleComponent]
    public sealed class VenuePresence : MonoBehaviour
    {
        PracticeRoom room;
        PracticeSession session;
        ParticleSystem motes;
        Light key, rim;
        Transform follow;
        Color keyRest, rimRest, fogRest, ambientRest;
        float keyIntensity, rimIntensity;
        bool fogWas, captured, incident, paused;
        int venue = -1;

        public static void Install(PracticeRoom owner)
        {
            if (!owner) return;
            var live = PracticeSession.Get();
            if (live && live.testMode) return;
            if (owner.GetComponent<VenuePresence>()) return;
            owner.gameObject.AddComponent<VenuePresence>().Bind(owner, owner.scenarioId);
        }

        public static void InstallLobby(Scene lobby)
        {
            if (!lobby.IsValid() || !lobby.isLoaded) return;
            var live = PracticeSession.Get();
            if (live && live.testMode) return;
            foreach (var root in lobby.GetRootGameObjects())
                if (root.GetComponent<VenuePresence>()) return;
            var host = new GameObject("PULSE presence");
            SceneManager.MoveGameObjectToScene(host, lobby);
            host.AddComponent<VenuePresence>().Bind(null, -1);
        }

        void Bind(PracticeRoom owner, int scenarioId)
        {
            room = owner;
            session = PracticeSession.Get();
            venue = scenarioId;
            follow = Camera.main ? Camera.main.transform : transform;
            CaptureLook();
            ApplyLook();
            BuildLights();
            BuildMotes();
        }

        void CaptureLook()
        {
            fogWas = RenderSettings.fog;
            fogRest = RenderSettings.fogColor;
            ambientRest = RenderSettings.ambientLight;
            captured = true;
        }

        void ApplyLook()
        {
            // Outdoor ridge gets a thin cold haze. Interiors keep their authored fog.
            if (venue != 4) return;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .012f;
            RenderSettings.fogColor = new Color(.62f, .72f, .80f);
            RenderSettings.ambientLight = Color.Lerp(ambientRest, new Color(.48f, .58f, .68f), .28f);
        }

        void BuildLights()
        {
            key = MakeLight("PULSE key light", KeyColor(), KeyRange(), KeyIntensity());
            rim = MakeLight("PULSE rim light", RimColor(), RimRange(), RimIntensity());
            keyRest = key.color;
            rimRest = rim.color;
            keyIntensity = key.intensity;
            rimIntensity = rim.intensity;
        }

        Light MakeLight(string name, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        void BuildMotes()
        {
            var go = new GameObject("PULSE motes");
            go.transform.SetParent(transform, false);
            motes = go.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true;
            main.playOnAwake = false;
            main.prewarm = true;
            main.maxParticles = venue == 4 ? 72 : 48;
            main.startLifetime = venue == 3 ? 1.4f : 5.5f;
            main.startSpeed = venue == 3 ? .55f : .04f;
            main.startSize = venue == 3 ? .035f : venue == 4 ? .07f : .045f;
            main.startColor = MoteColor();
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = venue == 3 ? .35f : venue == 4 ? .08f : -.01f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = motes.emission;
            emission.rateOverTime = venue == 3 ? 14f : venue == 4 ? 18f : 8f;
            var shape = motes.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = venue == 3 ? new Vector3(4.2f, 1.6f, 4.2f) : new Vector3(7.5f, 3.4f, 7.5f);
            var fade = motes.colorOverLifetime;
            fade.enabled = true;
            var curve = new Gradient();
            curve.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.7f, .22f),
                    new GradientAlphaKey(.45f, .7f), new GradientAlphaKey(0f, 1f) });
            fade.color = curve;
            var renderer = motes.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MoteMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            motes.Play(false);
        }

        void LateUpdate()
        {
            if (!follow) follow = Camera.main ? Camera.main.transform : null;
            if (!follow) return;
            bool reduced = session && session.reducedMotion;
            bool hold = room && room.Suspended;
            if (hold != paused)
            {
                paused = hold;
                if (motes)
                {
                    if (paused) motes.Pause(false);
                    else motes.Play(false);
                }
            }
            Vector3 eye = follow.position;
            Vector3 ahead = eye + follow.forward * 1.6f + Vector3.up * .15f;
            if (motes) motes.transform.position = ahead;
            if (key)
            {
                key.transform.position = eye + follow.right * -.55f + follow.forward * 1.1f + Vector3.up * .35f;
                float pulse = reduced ? 0f : .08f * Mathf.Sin(Time.time * 1.4f);
                key.intensity = keyIntensity * (incident ? .72f : 1f) * (1f + pulse);
                key.color = incident ? Color.Lerp(keyRest, new Color(1f, .72f, .42f), .45f) : keyRest;
            }
            if (rim)
            {
                rim.transform.position = eye + follow.right * .8f + follow.forward * .2f + Vector3.up * .9f;
                float strobe = venue == 2 && !reduced ? .5f + .5f * Mathf.Sin(Time.time * 6.4f) : 1f;
                rim.intensity = rimIntensity * (incident ? 1.15f : .85f) * strobe;
                rim.color = incident ? Color.Lerp(rimRest, new Color(1f, .38f, .22f), .4f) : rimRest;
            }
            bool next = room && room.EmergencyActive;
            if (next != incident)
            {
                incident = next;
                if (venue == 4)
                    RenderSettings.fogDensity = incident ? .016f : .012f;
            }
        }

        // In a scenario this component shares its GameObject with PracticeRoom and
        // CareStage, so only the objects it created may be switched off. The venue
        // fog stays put. Motes do not play on awake and need an explicit restart.
        internal void Conceal(bool hide)
        {
            if (key) key.gameObject.SetActive(!hide);
            if (rim) rim.gameObject.SetActive(!hide);
            if (!motes) return;
            motes.gameObject.SetActive(!hide);
            if (!hide && !paused && motes.gameObject.activeInHierarchy) motes.Play(false);
        }

        void OnDisable()
        {
            RestoreLook();
        }

        void OnDestroy()
        {
            RestoreLook();
        }

        void RestoreLook()
        {
            if (!captured) return;
            RenderSettings.fog = fogWas;
            RenderSettings.fogColor = fogRest;
            RenderSettings.ambientLight = ambientRest;
            captured = false;
        }

        Color KeyColor() => venue switch
        {
            0 => new Color(1f, .86f, .68f),
            1 => new Color(.92f, .95f, 1f),
            2 => new Color(1f, .78f, .48f),
            3 => new Color(1f, .90f, .72f),
            4 => new Color(.78f, .88f, 1f),
            _ => new Color(.72f, .92f, 1f)
        };

        Color RimColor() => venue switch
        {
            2 => new Color(1f, .42f, .18f),
            3 => new Color(.45f, .72f, 1f),
            4 => new Color(.55f, .78f, 1f),
            _ => new Color(.35f, .86f, .82f)
        };

        Color MoteColor() => venue switch
        {
            0 => new Color(1f, .92f, .78f, .22f),
            1 => new Color(.86f, .93f, 1f, .18f),
            2 => new Color(.92f, .88f, .74f, .20f),
            3 => new Color(1f, .72f, .32f, .55f),
            4 => new Color(.92f, .96f, 1f, .42f),
            _ => new Color(.70f, .94f, .92f, .16f)
        };

        float KeyRange() => venue == 4 ? 7.5f : 5.4f;
        float RimRange() => venue == 2 ? 6.2f : 4.4f;
        float KeyIntensity() => venue == 4 ? .85f : .62f;
        float RimIntensity() => venue == 2 ? 1.15f : .48f;

        static Material moteMat;
        static Texture2D moteTex;

        static Material MoteMaterial()
        {
            if (moteMat) return moteMat;
            var shader = Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
            moteMat = new Material(shader) { name = "PULSE | motes", hideFlags = HideFlags.DontSave };
            moteTex = SoftDot();
            if (moteMat.HasProperty("_MainTex")) moteMat.mainTexture = moteTex;
            if (moteMat.HasProperty("_Color")) moteMat.color = Color.white;
            if (moteMat.HasProperty("_Mode")) moteMat.SetFloat("_Mode", 2f);
            moteMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            moteMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            moteMat.SetInt("_ZWrite", 0);
            moteMat.DisableKeyword("_ALPHATEST_ON");
            moteMat.EnableKeyword("_ALPHABLEND_ON");
            moteMat.renderQueue = 3000;
            return moteMat;
        }

        static Texture2D SoftDot()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "PULSE mote",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float dx = (x + .5f) / 8f - 1f;
                float dy = (y + .5f) / 8f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, true);
            return tex;
        }
    }
}
