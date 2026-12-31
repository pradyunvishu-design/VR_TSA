using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    // Look-at feedback for a doorway. It uses the same reach and ray filter as
    // selection, but never selects, blocks or adds a collider. Shared materials
    // stay untouched: the pulse lives in one reusable property block.
    [DisallowMultipleComponent, DefaultExecutionOrder(730)]
    public sealed class PortalGlow : MonoBehaviour
    {
        struct Face
        {
            public Renderer renderer;
            public Color rest, emission;
            public bool emissive;
        }

        const float Strength = .42f, Rate = 5.2f;
        static readonly Color Mint = new Color(.46f, .93f, .83f);
        static readonly int Tint = Shader.PropertyToID("_Color");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly List<Renderer> found = new List<Renderer>(32);

        // Every doorway reads one shared sample, so the cost stays at three rays
        // per frame at most, no matter how many exhibits are loaded.
        static readonly PracticePortal[] aimed = new PracticePortal[3];
        static int sampledFrame = -1;
        static Camera eye;
        static PracticeRoom room;
        static VRInteractionManager rig;

        readonly List<Face> faces = new List<Face>(16);
        MaterialPropertyBlock block;
        PracticePortal portal;
        float level;

        void Awake() => portal = GetComponent<PracticePortal>();

        void OnDisable()
        {
            level = 0f;
            Clear();
        }

        void LateUpdate()
        {
            var session = PracticeSession.Instance;
            if (!session || session.testMode || !portal)
            {
                if (faces.Count > 0) OnDisable();
                return;
            }
            Sample(session);
            bool on = aimed[0] == portal || aimed[1] == portal || aimed[2] == portal;
            if (!on && level <= 0f) return;
            level = Mathf.MoveTowards(level, on ? 1f : 0f, Time.unscaledDeltaTime / (on ? .16f : .28f));
            if (level <= 0f)
            {
                Clear();
                return;
            }
            if (faces.Count == 0) Collect();
            float wave = session.reducedMotion ? .7f : .7f + .3f * Mathf.Sin(Time.unscaledTime * Rate);
            Paint(level * wave);
        }

        static void Sample(PracticeSession session)
        {
            if (sampledFrame == Time.frameCount) return;
            sampledFrame = Time.frameCount;
            aimed[0] = aimed[1] = aimed[2] = null;
            // Use() refuses in these states, so the doorway should not invite a press.
            if (session.loading || session.Presenting || session.dashboard) return;
            if (!room) room = FindAnyObjectByType<PracticeRoom>();
            if (room && room.Paused) return;
            if (!eye || !eye.isActiveAndEnabled) eye = Camera.main;
            if (eye) aimed[0] = Probe(eye.transform);
            if (!VRInteractionManager.Active) return;
            if (!rig) rig = FindAnyObjectByType<VRInteractionManager>();
            if (!rig) return;
            aimed[1] = Probe(rig.AimPointer(0));
            aimed[2] = Probe(rig.AimPointer(1));
        }

        static PracticePortal Probe(Transform aim)
        {
            if (!aim || !Physics.Raycast(aim.position, aim.forward, out var hit, PracticePortal.SelectionRange,
                ~0, QueryTriggerInteraction.Collide)) return null;
            var target = hit.collider.GetComponentInParent<PracticePortal>();
            return target && target.CanSelect(hit.distance) ? target : null;
        }

        void Collect()
        {
            GetComponentsInChildren(false, found);
            foreach (var item in found)
            {
                // Lettering and window panes already own a property block. Leave
                // them alone so the font atlas and motion settings survive.
                if (!item.enabled || item.HasPropertyBlock() || item.TryGetComponent<TextMesh>(out _)) continue;
                var material = item.sharedMaterial;
                if (!material || !material.HasProperty(Tint)) continue;
                bool emissive = material.IsKeywordEnabled("_EMISSION") && material.HasProperty(Emission);
                faces.Add(new Face
                {
                    renderer = item,
                    rest = material.GetColor(Tint),
                    emissive = emissive,
                    emission = emissive ? material.GetColor(Emission) : Color.black
                });
            }
            found.Clear();
        }

        void Paint(float amount)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var face in faces)
            {
                if (!face.renderer) continue;
                var tint = Color.Lerp(face.rest, Mint, amount * Strength);
                tint.a = face.rest.a;
                block.Clear();
                block.SetColor(Tint, tint);
                if (face.emissive) block.SetColor(Emission, face.emission + Mint * (amount * Strength));
                face.renderer.SetPropertyBlock(block);
            }
        }

        void Clear()
        {
            foreach (var face in faces)
                if (face.renderer) face.renderer.SetPropertyBlock(null);
            faces.Clear();
        }
    }
}
