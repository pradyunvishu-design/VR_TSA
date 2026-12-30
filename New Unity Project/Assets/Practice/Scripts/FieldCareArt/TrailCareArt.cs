// Stand-alone visual layers for already rigged practice adults. No automatic state or interaction.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class TrailCareArt : MonoBehaviour
    {
        const string Label = "Trail care layers";
        static readonly string[] Layers = { "ShoulderDrape", "Separators", "Dressing" };

        public Transform ShoulderGrip { get; private set; }
        public Transform HandGrip { get; private set; }
        public bool Valid => ShoulderGrip && HandGrip && wrap && spacers && cover;

        SkinnedMeshRenderer wrap, spacers, cover;

        /// <summary>Mount against the existing actor skeleton, leaving the body and clothing intact.</summary>
        public static TrailCareArt Create(PulseCastActor actor)
        {
            if (!actor || actor.Member == null || !actor.Member.Adult || !actor.CloseView) return null;
            var previous = actor.transform.Find(Label);
            if (previous && previous.TryGetComponent(out TrailCareArt old)) return old;
            var cold = actor.Bone("ColdHandTarget");
            var shoulder = actor.Bone("ClothingTarget");
            if (!cold || !actor.LeftHand || cold.parent != actor.LeftHand || !shoulder) return null;
            if (!Read(actor.Member.name, actor.Bone, out var model, out string problem))
            {
                Debug.LogWarning(problem, actor);
                return null;
            }
            var root = new GameObject(Label);
            root.layer = actor.gameObject.layer;
            root.transform.SetParent(actor.transform, false);
            var art = root.AddComponent<TrailCareArt>();
            art.ShoulderGrip = shoulder;
            art.HandGrip = cold;
            art.wrap = art.Attach(model, 0, actor.CloseView);
            art.spacers = art.Attach(model, 1, actor.CloseView);
            art.cover = art.Attach(model, 2, actor.CloseView);
            return art;
        }

        /// <summary>Only these renderers change. The owner controls symptoms, coverage and any fallback.</summary>
        public void Set(bool insulated, bool separators, bool covered)
        {
            if (!Valid) return;
            wrap.enabled = insulated;
            spacers.enabled = separators;
            cover.enabled = covered;
        }

        public static bool ValidatePack(out string problem)
        {
            foreach (var member in CastRoster.Members)
            {
                if (!member.Adult) continue;
                var source = Resources.Load<GameObject>("PulseCast/" + member.name);
                problem = "PULSE body missing for " + member.name;
                if (!source) return false;
                var bones = new Dictionary<string, Transform>();
                foreach (var bone in source.GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
                if (!bones.TryGetValue("ColdHandTarget", out var finger) || !finger.parent ||
                    finger.parent.name != "Hand_L" || !bones.ContainsKey("ClothingTarget")) return false;
                Transform Lookup(string key) => bones.TryGetValue(key, out var joint) ? joint : null;
                if (!Read(member.name, Lookup, out _, out problem)) return false;
            }
            problem = string.Empty;
            return true;
        }

        SkinnedMeshRenderer Attach(Model model, int slot, SkinnedMeshRenderer body)
        {
            var node = new GameObject(Layers[slot]);
            node.layer = gameObject.layer;
            node.transform.SetParent(transform, false);
            Matrix4x4 frame = model.frames[slot];
            Vector3 x = frame.GetColumn(0), y = frame.GetColumn(1), z = frame.GetColumn(2);
            node.transform.localPosition = frame.GetColumn(3);
            node.transform.localRotation = Quaternion.LookRotation(z, y);
            node.transform.localScale = new Vector3(frame.determinant < 0 ? -x.magnitude : x.magnitude,
                y.magnitude, z.magnitude);
            var skin = node.AddComponent<SkinnedMeshRenderer>();
            skin.enabled = false;
            skin.sharedMesh = model.skins[slot].sharedMesh;
            skin.sharedMaterial = model.finish;
            skin.bones = model.maps[slot];
            skin.rootBone = model.roots[slot] ? model.roots[slot] : body.rootBone;
            skin.quality = body.quality;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            skin.skinnedMotionVectors = false;
            skin.updateWhenOffscreen = false;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            Bounds bounds = model.skins[slot].localBounds;
            bounds.Encapsulate(body.localBounds);
            skin.localBounds = bounds;
            return skin;
        }

        sealed class Model
        {
            internal Material finish;
            internal readonly SkinnedMeshRenderer[] skins = new SkinnedMeshRenderer[Layers.Length];
            internal readonly Transform[][] maps = new Transform[Layers.Length][];
            internal readonly Transform[] roots = new Transform[Layers.Length];
            internal readonly Matrix4x4[] frames = new Matrix4x4[Layers.Length];
        }

        static bool Read(string id, Func<string, Transform> find, out Model result, out string problem)
        {
            result = null;
            problem = "PULSE fitted trail textiles unavailable for " + id;
            var source = Resources.Load<GameObject>("FieldCareArt/Trail_" + id);
            var finish = RecoveryArt.Surface();
            if (!source || !finish) return false;
            var parts = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (parts.Length != Layers.Length) return false;
            var model = new Model { finish = finish };
            for (int i = 0; i < Layers.Length; ++i)
            {
                problem = "PULSE trail mesh or bind markers missing for " + id + " " + Layers[i];
                var layer = Array.Find(parts, entry => entry.name == Layers[i]);
                if (!layer || !layer.sharedMesh || layer.sharedMesh.vertexCount == 0 ||
                    layer.sharedMesh.subMeshCount != 1) return false;
                Transform[] original = layer.bones;
                if (original == null || original.Length == 0 ||
                    original.Length != layer.sharedMesh.bindposeCount) return false;
                var remapped = new Transform[original.Length];
                for (int k = 0; k < original.Length; ++k)
                {
                    if (!original[k]) return false;
                    remapped[k] = find(original[k].name);
                    if (!remapped[k]) return false;
                }
                var frame = source.transform.worldToLocalMatrix * layer.transform.localToWorldMatrix;
                if (!float.IsFinite(frame.determinant) || Mathf.Abs(frame.determinant) < 1e-12f) return false;
                model.frames[i] = frame;
                model.maps[i] = remapped;
                model.roots[i] = layer.rootBone ? find(layer.rootBone.name) : null;
                model.skins[i] = layer;
            }
            result = model;
            problem = string.Empty;
            return true;
        }
    }
}
