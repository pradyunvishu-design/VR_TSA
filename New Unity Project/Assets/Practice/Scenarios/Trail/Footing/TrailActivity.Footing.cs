using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // Read after the cast's visual leg solve. No camera or controller tracking.
    [DefaultExecutionOrder(590)]
    public sealed partial class TrailActivity
    {
        RidgeTracks tracks;
        Mesh footprintMesh;
        MeshRenderer footprints;
        float lastTrailTick;

        partial void PrepareTracks()
        {
            if (!weather || !Room.CastStage) return;
            var finishes = weather.transform;
            if (!finishes.parent || finishes.childCount == 0) return;
            var ground = finishes.GetChild(0).Find("Snow and boot tracks");
            var flakes = finishes.parent.Find("North Ridge winter refuge/Drifting snow outside shelter");
            if (!ground || !flakes) return;
            var snow = ground.GetComponent<MeshRenderer>();
            var field = flakes.GetComponent<ParticleSystemRenderer>();
            if (!snow || !snow.enabled || !field || !field.sharedMaterial ||
                !field.sharedMaterial.shader || !field.sharedMaterial.shader.isSupported) return;
            if (!SurveyedPanel(snow)) return;

            tracks = new RidgeTracks();
            var host = new GameObject("Fresh boot marks");
            host.transform.SetParent(Contents, true);
            footprintMesh = new Mesh { name = "North Ridge | recent tracks" };
            footprintMesh.MarkDynamic();
            footprintMesh.vertices = tracks.positions;
            footprintMesh.uv = tracks.uv;
            footprintMesh.colors32 = tracks.colors;
            footprintMesh.triangles = tracks.indices;
            footprintMesh.bounds = new Bounds(new Vector3(0f, RidgeTracks.Height, -7.1f), new Vector3(19.6f, .04f, 32.8f));
            host.AddComponent<MeshFilter>().sharedMesh = footprintMesh;
            footprints = host.AddComponent<MeshRenderer>();
            footprints.enabled = false;
            footprints.sharedMaterial = field.sharedMaterial;
            footprints.shadowCastingMode = ShadowCastingMode.Off;
            footprints.receiveShadows = false;
            footprints.lightProbeUsage = LightProbeUsage.Off;
            footprints.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static bool SurveyedPanel(MeshRenderer snow)
        {
            var bounds = snow.bounds;
            if ((bounds.min - new Vector3(-9.96f, .001f, -26.31f)).sqrMagnitude < .000001f &&
                (bounds.max - new Vector3(9.96f, .001f, 9.99f)).sqrMagnitude < .000001f) return true;

            // The optional VenueCellCatalog moves the two snow triangles into slot 14.
            // Only accept its measured pair of batches at the surveyed world transform.
            var ridge = snow.transform.parent.Find("Snowline and glacier cirque");
            if (!ridge || !Batch(snow.transform, 3232) || !Batch(ridge, 9075)) return false;
            var panel = ridge.GetComponent<MeshRenderer>();
            if (!panel || !panel.enabled) return false;
            bounds = panel.bounds;
            return (bounds.min - new Vector3(-97.6166f, -13.3962f, -105.3022f)).sqrMagnitude < .000001f &&
                (bounds.max - new Vector3(97.3011f, 22.6984f, 89.1504f)).sqrMagnitude < .000001f;

            static bool Batch(Transform part, int faces)
            {
                var filter = part.GetComponent<MeshFilter>();
                var mesh = filter ? filter.sharedMesh : null;
                return mesh && mesh.subMeshCount == 1 && mesh.GetIndexCount(0) == 3 * faces;
            }
        }

        void LateUpdate()
        {
            if (!footprints || Age <= lastTrailTick || !Running) return;
            tracks.Advance(Age - lastTrailTick, wind.Speed);
            lastTrailTick = Age;
            if (!Emergency && Room.CastStage)
            {
                var actors = Room.CastStage.Actors;
                for (int i = 0; i < actors.Count; ++i)
                {
                    var actor = actors[i];
                    if (!actor || actor.Seated || !actor.isActiveAndEnabled) continue;
                    if (actor.TryFootfall(out int serial, out var at, out var toe, out bool left, out float length))
                        tracks.Plant(actor.Slot, serial, at, toe, left, length);
                }
            }
            if (tracks.Changed)
                footprintMesh.SetVertices(tracks.positions, 0, tracks.positions.Length, MeshUpdateFlags.DontRecalculateBounds);
            if (tracks.Tint(Eye ? Eye.transform.position : Vector3.zero))
                footprintMesh.SetColors(tracks.colors, 0, tracks.colors.Length, MeshUpdateFlags.DontRecalculateBounds);
            if (footprints.enabled != tracks.Visible) footprints.enabled = tracks.Visible;
        }

        void OnDestroy()
        {
            if (footprintMesh) Destroy(footprintMesh);
        }
    }
}
