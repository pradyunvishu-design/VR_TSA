using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace First180.Practice
{
    // Captures each imported reference pose before the clinical playable starts sampling it.
    // The reference follows the walking driver, even if its fallback skin later changes.
    internal sealed class MotionReference
    {
        readonly Dictionary<string, Pose> rest = new Dictionary<string, Pose>();
        internal MotionReference(Animator source)
        {
            foreach (var bone in source.GetComponentsInChildren<Transform>(true))
                rest[bone.name] = new Pose(bone.localPosition, bone.localRotation);
        }

        internal Pose Rest(Transform bone) => rest.TryGetValue(bone.name, out var pose)
            ? pose : new Pose(bone.localPosition, bone.localRotation);
    }

    // Scene ownership avoids static references to FBX, materials or animation graphs after a visit.
    [DisallowMultipleComponent]
    public sealed partial class PulseCastStage : MonoBehaviour
    {
        readonly Dictionary<string, MotionReference> origins = new Dictionary<string, MotionReference>();
        readonly Dictionary<string, Material> surfaces = new Dictionary<string, Material>();
        readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        readonly List<PulseCastActor> faces = new List<PulseCastActor>();
        PracticeRoom room;
        Shader surface;
        public IReadOnlyList<PulseCastActor> Actors => faces;
        public int BoundCount => faces.Count;
        public int RosterSeed { get; private set; }

        public void Capture(PracticeRoom owner)
        {
            room = owner;
            foreach (var patient in room.patients)
            {
                var source = patient ? patient.GetComponentInChildren<Animator>(true) : null;
                if (source) origins[ModelKey(source)] = new MotionReference(source);
            }
        }

        static string ModelKey(Animator source) => source.name.Replace("(Clone)", "").Trim();

        public void Mount(ScenarioRoutine routine, VisitPlan visit)
        {
            if (!routine || faces.Count != 0 || !room || visit == null) return;
            RosterSeed = visit.castSeed;
            var plan = visit.cast;
            surface = Resources.Load<Shader>("PulseCastSurface");
            if (!surface || !surface.isSupported) return;
            int total = Math.Min(CastRoster.WalkingCount, 3 + routine.WitnessCount);
            for (int i = 0; i < total; i++)
            {
                Transform actor = i < 3 ? room.patients[i].transform : routine.GetWitnessTransform(i - 3);
                var source = actor.GetComponentInChildren<Animator>(true);
                var prefab = Prefab(plan[i].name);
                if (!source || !prefab) continue;
                var mat = Surface(plan[i].name);
                if (!mat) continue;
                if (!origins.TryGetValue(ModelKey(source), out var reference))
                    reference = new MotionReference(source);
                MountDriver(actor, source, prefab, mat, plan[i], i, reference, routine);
            }
            SeatVisitors(plan);
            ApplyClothingVariations();
            FitWardrobe();
            if (room.scenarioId == 4 && room.patients.Length != 0 && room.patients[0])
                ActorFor(room.patients[0].transform)?.FitTrailLayers();
        }

        PulseCastActor MountDriver(Transform actor, Animator source, GameObject prefab, Material mat,
            CastMember member, int slot, MotionReference reference, ScenarioRoutine routine)
        {
            GameObject view = null;
            try
            {
                view = Instantiate(prefab, actor, false);
                view.name = member.name + " | animated cast";
                view.transform.localPosition = source.transform.localPosition;
                view.transform.localRotation = source.transform.localRotation;
                var importedAnimator = view.GetComponentInChildren<Animator>(true);
                if (importedAnimator) importedAnimator.enabled = false;
                var mounted = view.AddComponent<PulseCastActor>();
                string fault = mounted.Bind(room, routine, member, slot, source, reference, mat, RosterSeed);
                if (fault != null) throw new InvalidOperationException(fault);

                // Keep the source playable and all of its sockets. Fallback renderers are only
                // suppressed after the replacement rig and atlas have been validated together.
                foreach (var renderer in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    renderer.forceRenderingOff = true;
                var patient = actor.GetComponent<CasePatientAnimation>();
                if (patient) patient.SetCast(mounted);
                var witness = actor.GetComponent<CrowdBystander>();
                if (witness) witness.SetCast(mounted);
                faces.Add(mounted);
                return mounted;
            }
            catch (Exception fault)
            {
                if (view)
                {
                    view.SetActive(false);
                    Destroy(view);
                }
                Debug.LogWarning($"PULSE retained the original rig for {actor.name}. {member.name} failed validation. {fault.Message}", actor);
                return null;
            }
        }

        GameObject Prefab(string key)
        {
            if (!models.TryGetValue(key, out var model))
            {
                model = Resources.Load<GameObject>("PulseCast/" + key);
                models.Add(key, model);
            }
            return model;
        }

        Material Surface(string key)
        {
            if (surfaces.TryGetValue(key, out var existing)) return existing;
            var texture = Resources.Load<Texture2D>("PulseCast/" + key + "_Atlas");
            if (!texture) return null;
            var material = new Material(surface)
            {
                name = key + " | skin, clothing and hair",
                mainTexture = texture,
                hideFlags = HideFlags.DontSave
            };
            surfaces.Add(key, material);
            return material;
        }

        public PulseCastActor ActorFor(Transform anchor)
        {
            foreach (var face in faces)
                if (face && face.Anchor == anchor) return face;
            return null;
        }

        void OnDestroy()
        {
            foreach (var material in surfaces.Values) if (material) Object.Destroy(material);
            surfaces.Clear();
            faces.Clear();
            origins.Clear();
            models.Clear();
        }
    }
}
