using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // Draw existing field kit meshes into small cached tiles. No scene cameras,
    // clone objects, colliders, gameplay scripts or per-frame readbacks.
    internal sealed class InstrumentPreview
    {
        sealed class Tile
        {
            public MeshFilter[] parts;
            public FieldInstrument art;
            public RenderTexture texture;
            public int phase = -1;
        }
        readonly Tile[] tiles = new Tile[FocusedCare.SlotCount];
        readonly CommandBuffer draw = new CommandBuffer { name = "PULSE • instrument study" };
        readonly Material finish;

        internal InstrumentPreview()
        {
            var shader = Resources.Load<Shader>("InstrumentStudy");
            if (shader && shader.isSupported)
                finish = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        internal Texture Image(int slot) => tiles[slot]?.texture;

        internal void Render(int slot, TreatmentTool tool, float reveal)
        {
            if (!finish || !tool || !tool.Art) return;
            var tile = tiles[slot] ??= new Tile();
            int phase = Mathf.RoundToInt(reveal * 14);
            if (tile.art != tool.Art)
            {
                tile.art = tool.Art;
                tile.parts = tool.Art.GetComponentsInChildren<MeshFilter>(true);
                tile.phase = -1;
            }
            if (tile.parts.Length == 0) return;
            if (!tile.texture)
                tile.texture = new RenderTexture(224,224,16,RenderTextureFormat.ARGB32)
                {
                    name = "PULSE • " + tool.actionId,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
            if (tile.phase == phase && tile.texture.IsCreated()) return;
            tile.phase = phase;
            var spin = Quaternion.Euler(-53, -43 + phase * 2, 11);
            var pose = Matrix4x4.Rotate(spin) * tool.Art.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            bool started = false;
            foreach (var part in tile.parts)
            {
                var matrix = pose * part.transform.localToWorldMatrix;
                var box = part.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i&1)*2-1, (i&2)-1, (i&4)*.5f-1);
                    var point = matrix.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, sign));
                    if (!started) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    started = true;
                }
            }
            float span = Mathf.Max(.001f, Mathf.Max(bounds.extents.x, bounds.extents.y));
            var fit = Matrix4x4.Scale(Vector3.one * (.94f / span)) *
                Matrix4x4.Translate(-bounds.center) * pose;
            draw.Clear();
            draw.SetRenderTarget(tile.texture);
            draw.ClearRenderTarget(true, true, Color.clear);
            draw.DrawProcedural(Matrix4x4.identity, finish, 1, MeshTopology.Triangles, 3);
            foreach (var part in tile.parts)
            {
                var material = part.GetComponent<MeshRenderer>().sharedMaterial;
                if (material) finish.mainTexture = material.mainTexture;
                draw.DrawMesh(part.sharedMesh, fit * part.transform.localToWorldMatrix, finish, 0, 0);
            }
            Graphics.ExecuteCommandBuffer(draw);
        }

        internal void Dispose()
        {
            draw.Release();
            foreach (var tile in tiles)
                if (tile != null && tile.texture) Object.Destroy(tile.texture);
            if (finish) Object.Destroy(finish);
        }
    }
}
