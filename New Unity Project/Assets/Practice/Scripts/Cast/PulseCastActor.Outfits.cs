using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        static readonly int OuterLayer = Shader.PropertyToID("_OuterLayer");
        [SerializeField] Uniform uniform;
        public Uniform Clothing => uniform;
        public SkinnedMeshRenderer CloseClothing { get; private set; }
        public SkinnedMeshRenderer FarClothing { get; private set; }

        // Use only the two assigned skins. No garment armature, playback controller
        // or duplicate joint hierarchy is instantiated. Clinical sockets remain on
        // the person and both LOD levels bind to the same moving bones.
        internal bool FitClothing(GameObject source, Uniform style, Material finish)
        {
            if (uniform != Uniform.Everyday || !source || !finish || style == Uniform.Everyday || Member.Infant)
                return false;
            bool needsMask = style == Uniform.Work || style == Uniform.Cold;
            if (needsMask && (!nearView.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord2) ||
                !distanceView.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord2))) return false;
            var levels = GetComponent<LODGroup>();
            if (!levels) return false;
            SkinnedMeshRenderer near = null, far = null;
            string prefix = style.ToString();
            foreach (var skin in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.name == prefix + "_LOD0") near = skin;
                if (skin.name == prefix + "_LOD1") far = skin;
            }
            if (!Remap(near, out var high) || !Remap(far, out var low)) return false;
            var clothes = new GameObject(prefix + " | fitted layers").transform;
            clothes.SetParent(transform, false);
            try
            {
                CloseClothing = Attach(near, high, nearView, clothes);
                FarClothing = Attach(far, low, distanceView, clothes);
                levels.SetLODs(new[]
                {
                    new LOD(.155f, new Renderer[] { nearView, CloseClothing }),
                    new LOD(.005f, new Renderer[] { distanceView, FarClothing })
                });
                // Change the mask only after the meshes, material, levels and mapped
                // skeleton are all present. Never blank the fallback body on load.
                if (needsMask)
                {
                    var mask = style == Uniform.Work ? new Vector4(1, 0, 0, 0) : new Vector4(0, 1, 0, 0);
                    var properties = symptoms ?? new MaterialPropertyBlock();
                    nearView.GetPropertyBlock(properties);
                    properties.SetVector(OuterLayer, mask);
                    nearView.SetPropertyBlock(properties);
                    distanceView.SetPropertyBlock(properties);
                }
                uniform = style;
                return true;
            }
            catch (Exception error)
            {
                clothes.gameObject.SetActive(false);
                Destroy(clothes.gameObject);
                var properties = symptoms ?? new MaterialPropertyBlock();
                nearView.GetPropertyBlock(properties);
                properties.SetVector(OuterLayer, Vector4.zero);
                nearView.SetPropertyBlock(properties);
                distanceView.SetPropertyBlock(properties);
                InstallLevels(nearView.sharedMaterial);
                Debug.LogWarning("Could not bind " + prefix + " on " + Member.name + ". " + error.Message, this);
                return false;
            }

            SkinnedMeshRenderer Attach(SkinnedMeshRenderer skin, Transform[] mapped,
                SkinnedMeshRenderer body, Transform parent)
            {
                var target = new GameObject(skin.name);
                target.transform.SetParent(parent, false);
                var frame = source.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                Vector3 x = frame.GetColumn(0), y = frame.GetColumn(1), z = frame.GetColumn(2);
                if (Mathf.Abs(frame.determinant) < 1e-12f || y.sqrMagnitude < 1e-10f || z.sqrMagnitude < 1e-10f)
                    throw new InvalidOperationException("Invalid FBX layer dimensions");
                target.transform.localPosition = frame.GetColumn(3);
                target.transform.localRotation = Quaternion.LookRotation(z, y);
                target.transform.localScale = new Vector3(frame.determinant < 0 ? -x.magnitude : x.magnitude,
                    y.magnitude, z.magnitude);
                var renderer = target.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = skin.sharedMesh;
                renderer.sharedMaterial = finish;
                renderer.bones = mapped;
                renderer.rootBone = skin.rootBone && Bone(skin.rootBone.name) ? Bone(skin.rootBone.name) : body.rootBone;
                renderer.updateWhenOffscreen = false;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.quality = body.quality;
                renderer.shadowCastingMode = body.shadowCastingMode;
                renderer.receiveShadows = true;
                // Local bounds in the imported clothing mesh can be tiny at rest.
                // Both FBXs use the same armature coordinates. Enclose arm reach too.
                var local = skin.localBounds;
                local.Encapsulate(body.localBounds);
                renderer.localBounds = local;
                return renderer;
            }
        }

        bool Remap(SkinnedMeshRenderer layer, out Transform[] mapped)
        {
            mapped = null;
            if (!layer || !layer.sharedMesh || layer.sharedMesh.subMeshCount != 1) return false;
            var joints = layer.bones;
            if (joints == null || joints.Length == 0 || joints.Length != layer.sharedMesh.bindposeCount) return false;
            mapped = new Transform[joints.Length];
            for (int i = 0; i < joints.Length; ++i)
            {
                if (!joints[i] || !bones.TryGetValue(joints[i].name, out var bound) || !bound) return false;
                mapped[i] = bound;
            }
            return true;
        }
    }
}
