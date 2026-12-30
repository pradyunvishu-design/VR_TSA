using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice.Editor
{
    // With the symbol absent there is no registered import callback, even for the four FBXs.
    // The adapter and its validation paths still compile in every Editor build.
#if PULSE_VENUE_CELLS
    public sealed class VenueCellPostprocessor : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 900;

        void OnPostprocessModel(GameObject model)
        {
            var plan = VenueCellCatalog.Lookup(assetPath);
            if (plan == null) return;
            try
            {
                VenueCellImport.Apply(model, assetImporter as ModelImporter, plan);
            }
            catch (AggregateException failure)
            {
                context.LogImportError(failure.ToString());
                throw;
            }
            catch (Exception error)
            {
                context.LogImportWarning("PULSE kept the original geometry for " + assetPath + ". " + error.Message);
            }
        }
    }
#endif

    internal static class VenueCellImport
    {
        internal static void CheckSource(VenueCellPlan plan, ModelImporter importer)
        {
            if (!importer || importer.assetPath != plan.Path || importer.isReadable ||
                importer.addCollider || importer.importAnimation || importer.keepQuads || !importer.weldVertices ||
                !importer.preserveHierarchy || importer.generateSecondaryUV || importer.swapUVChannels ||
                importer.materialImportMode != ModelImporterMaterialImportMode.None ||
                importer.meshCompression != ModelImporterMeshCompression.Off ||
                importer.importNormals != ModelImporterNormals.Import ||
                importer.importTangents != ModelImporterTangents.None)
                throw new InvalidDataException("The model importer no longer matches the venue survey.");

            using var file = File.OpenRead(Path.Combine(Application.dataPath, "..", plan.Path));
            if (!plan.Matches(file)) throw new InvalidDataException("FBX changed. Recheck the cell layout.");
        }

        internal static MeshFilter[] FindSlots(GameObject model, VenueCellPlan plan, bool installed)
        {
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != plan.Renderers || model.GetComponentsInChildren<Renderer>(true).Length != filters.Length ||
                model.GetComponentsInChildren<Collider>(true).Length != 0 ||
                model.GetComponentsInChildren<LODGroup>(true).Length != 0)
                throw new InvalidDataException("Changed venue hierarchy.");

            var byName = new Dictionary<string, MeshFilter>(StringComparer.Ordinal);
            var meshes = new HashSet<Mesh>();
            foreach (var f in filters)
            {
                if (!f.sharedMesh || !meshes.Add(f.sharedMesh) || byName.ContainsKey(f.name))
                    throw new InvalidDataException("Missing, duplicate or shared venue mesh.");
                byName.Add(f.name, f);
            }

            var slots = Array.ConvertAll(plan.Slots, s => byName[s.Name]);
            var reference = slots[0].transform.localToWorldMatrix;
            var material = slots[0].GetComponent<MeshRenderer>().sharedMaterial;
            for (int i = 0; i < slots.Length; ++i)
            {
                var filter = slots[i];
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                int faces = installed ? plan.Slots[i].After : plan.Slots[i].Before;
                if (!renderer || !renderer.enabled || !filter.gameObject.activeSelf ||
                    filter.GetComponents<Component>().Length != 3 ||
                    filter.name.StartsWith("Glass ", StringComparison.Ordinal) ||
                    filter.gameObject.layer != slots[0].gameObject.layer || renderer.HasPropertyBlock() ||
                    renderer.sharedMaterials.Length > 1 || renderer.sharedMaterial != material ||
                    renderer.additionalVertexStreams || !reference.Equals(filter.transform.localToWorldMatrix) ||
                    mesh.subMeshCount != 1 || mesh.GetTopology(0) != MeshTopology.Triangles ||
                    mesh.GetIndexCount(0) != faces * 3 || mesh.GetBaseVertex(0) != 0 ||
                    mesh.blendShapeCount != 0 || mesh.indexFormat != IndexFormat.UInt16)
                    throw new InvalidDataException("Unexpected mesh or stale import at " + filter.name);
                CheckBounds(filter, mesh.vertices);
            }
            return slots;
        }

        // Compare against actual vertex extrema, including after a write. A stale or custom
        // renderer override would otherwise be capable of hiding valid geometry at the edge.
        static void CheckBounds(MeshFilter filter, Vector3[] vertices)
        {
            var lo = vertices[0];
            var hi = lo;
            foreach (var p in vertices)
            {
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
            }
            float tolerance = 1e-12f * Mathf.Max(1f, Mathf.Max(lo.sqrMagnitude, hi.sqrMagnitude));
            bool Matches(Bounds bounds) => (bounds.min - lo).sqrMagnitude <= tolerance &&
                (bounds.max - hi).sqrMagnitude <= tolerance;
            if (!Matches(filter.sharedMesh.bounds) || !Matches(filter.GetComponent<MeshRenderer>().localBounds))
                throw new InvalidDataException("Check local render bounds for " + filter.name);
        }

        // Project onto the venue's signed survey axes to mirror VenueDesign.Align. Raw FBX units,
        // handedness and up-axis conventions are irrelevant to the metre thresholds in the catalog.
        static (Vector3 origin, Vector3 east, Vector3 north) Survey(GameObject model, Transform frame)
        {
            var nodes = model.GetComponentsInChildren<Transform>(true);
            Vector3 Point(string name) => frame.InverseTransformPoint(nodes.Single(t => t.name == name).position);
            var origin = Point("Survey Origin");
            var x = Point("Survey East") - origin;
            var y = Point("Survey Sky") - origin;
            var z = Point("Survey North") - origin;
            if (!(x.sqrMagnitude > 1e-9f && y.sqrMagnitude > 1e-9f && z.sqrMagnitude > 1e-9f &&
                  Mathf.Abs(Vector3.Dot(x.normalized, y.normalized)) < .0001f &&
                  Mathf.Abs(Vector3.Dot(x.normalized, z.normalized)) < .0001f &&
                  Mathf.Abs(Vector3.Dot(y.normalized, z.normalized)) < .0001f))
                throw new InvalidDataException("Invalid survey basis.");
            return (origin, x / x.sqrMagnitude, z / z.sqrMagnitude);
        }

        internal static void Apply(GameObject model, ModelImporter importer, VenueCellPlan plan, bool preview = false)
        {
            CheckSource(plan, importer);
            var slots = FindSlots(model, plan, false);
            var (origin, east, north) = Survey(model, slots[0].transform);
            var source = Array.ConvertAll(slots, filter => new Channels(filter.sharedMesh));
            var cells = plan.Arrange(Array.ConvertAll(source, s => s.Position.Length),
                Array.ConvertAll(source, s => s.Indices), (i, v) =>
                {
                    var local = source[i].Position[v] - origin;
                    return (Vector3.Dot(local, east), Vector3.Dot(local, north));
                });
            var prepared = Array.ConvertAll(cells, cell => new Channels(cell, source));
            if (preview) return;
            plan.Install(i => prepared[i].Set(slots[i]), i => source[i].Set(slots[i]));
        }

        // Input and output arrays coexist only in the import worker. No extra mesh objects or
        // CPU-readable copies are introduced in the player.
        sealed class Channels
        {
            internal readonly Vector3[] Position;
            internal readonly int[] Indices;
            readonly Vector3[] normal;
            readonly Color32[] tint;
            readonly Vector2[] finish, bounce;
            readonly Bounds? original;

            internal Channels(Mesh mesh)
            {
                bool Has(VertexAttribute channel, int width, VertexAttributeFormat format = VertexAttributeFormat.Float32)
                    => mesh.HasVertexAttribute(channel) && mesh.GetVertexAttributeDimension(channel) == width &&
                       mesh.GetVertexAttributeFormat(channel) == format;

                if (mesh.vertexAttributeCount != 5 || !Has(VertexAttribute.Position, 3) ||
                    !Has(VertexAttribute.Normal, 3) || !Has(VertexAttribute.TexCoord0, 2) ||
                    !Has(VertexAttribute.TexCoord1, 2) || !Has(VertexAttribute.Color, 4, VertexAttributeFormat.UNorm8))
                    throw new InvalidDataException("Unsurveyed vertex channels on " + mesh.name);

                Position = mesh.vertices;
                Indices = mesh.GetIndices(0);
                normal = mesh.normals;
                tint = mesh.colors32;
                finish = mesh.uv;
                bounce = mesh.uv2;
                original = mesh.bounds;
                int count = mesh.vertexCount;
                if (Position.Length != count || normal.Length != count || tint.Length != count ||
                    finish.Length != count || bounce.Length != count)
                    throw new InvalidDataException("Incomplete import data on " + mesh.name);
            }

            internal Channels(VenueCell cell, Channels[] sources)
            {
                Position = cell.Copy(Array.ConvertAll(sources, s => s.Position));
                Indices = cell.Indices;
                normal = cell.Copy(Array.ConvertAll(sources, s => s.normal));
                tint = cell.Copy(Array.ConvertAll(sources, s => s.tint));
                finish = cell.Copy(Array.ConvertAll(sources, s => s.finish));
                bounce = cell.Copy(Array.ConvertAll(sources, s => s.bounce));
            }

            internal void Set(MeshFilter filter)
            {
                var mesh = filter.sharedMesh;
                mesh.Clear(true);
                mesh.vertices = Position;
                mesh.normals = normal;
                mesh.colors32 = tint;
                mesh.uv = finish;
                mesh.uv2 = bounce;
                mesh.SetTriangles(Indices, 0, true);
                if (original.HasValue) mesh.bounds = original.Value;
                filter.GetComponent<MeshRenderer>().ResetLocalBounds();
                CheckBounds(filter, Position);
                if (!mesh.GetIndices(0).SequenceEqual(Indices) || !mesh.vertices.SequenceEqual(Position) ||
                    !mesh.normals.SequenceEqual(normal) || !mesh.colors32.SequenceEqual(tint) ||
                    !mesh.uv.SequenceEqual(finish) || !mesh.uv2.SequenceEqual(bounce))
                    throw new InvalidDataException("Engine did not preserve the vertex payload on " + filter.name);
            }
        }
    }
}
