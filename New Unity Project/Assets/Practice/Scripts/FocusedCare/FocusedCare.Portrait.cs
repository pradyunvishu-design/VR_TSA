using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    public sealed partial class FocusedCare
    {
        static readonly int Soft = Shader.PropertyToID("_PulseSoft");
        static readonly int Copy = Shader.PropertyToID("_PulseSource");
        static readonly int FarEdge = Shader.PropertyToID("_FarEdge");
        static readonly int Strength = Shader.PropertyToID("_Strength");
        const CameraEvent Background = CameraEvent.BeforeForwardAlpha;
        Camera portraitCamera;
        CommandBuffer portrait;
        Material glass;
        bool dim, slow, originalDepth;
        float overBudget, distance;

        void UpdatePortrait(float mix)
        {
            if (!eye || mix <= 0 || session.loading || room.result != null)
            {
                ReleasePortrait();
                return;
            }
            if (Active)
            {
                // Keep the entire subject, including reaching hands, in front
                // of the transition. A per-pixel depth test follows head turns.
                var toPatient = room.patients[Patient].transform.position - eye.transform.position;
                float depth = Mathf.Max(.8f, Vector3.Dot(toPatient, eye.transform.forward));
                distance = depth + .65f;
            }
            if (!slow && !session.testMode)
            {
                overBudget = Mathf.Max(0, overBudget + (Time.unscaledDeltaTime > .04f ? 1 : -2) * Mathf.Min(.08f,Time.unscaledDeltaTime));
                slow = overBudget > 1.5f;
            }
            bool useDim = slow || eye.stereoEnabled || VRInteractionManager.Active ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth);
            if (portraitCamera != eye || useDim != dim)
            {
                ReleasePortrait();
                dim = useDim;
                portraitCamera = eye;
                var shader = Resources.Load<Shader>("CarePortrait");
                if (!shader || !shader.isSupported) return;
                glass = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                portrait = new CommandBuffer { name = "PULSE • patient focus" };
                originalDepth = (eye.depthTextureMode & DepthTextureMode.Depth) != 0;
                bool sampleDepth=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth);
                if (sampleDepth) eye.depthTextureMode |= DepthTextureMode.Depth;
                glass.SetFloat("_UseDepth", sampleDepth ? 1 : 0);
                if (dim)
                {
                    // Stereo fallback uses the existing depth buffer. No colour
                    // copy. Sample only this eye’s depth to soften the far edge.
                    portrait.DrawProcedural(Matrix4x4.identity, glass, 2, MeshTopology.Triangles, 3);
                }
                else
                {
                    var format = eye.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
                    portrait.GetTemporaryRT(Copy,-1,-1,0,FilterMode.Bilinear,format);
                    portrait.GetTemporaryRT(Soft,-2,-2,0,FilterMode.Bilinear,format);
                    portrait.Blit(BuiltinRenderTextureType.CameraTarget,Copy);
                    portrait.Blit(Copy,Soft,glass,0);
                    portrait.Blit(Copy,BuiltinRenderTextureType.CameraTarget,glass,1);
                    portrait.ReleaseTemporaryRT(Soft);
                    portrait.ReleaseTemporaryRT(Copy);
                }
                eye.AddCommandBuffer(Background,portrait);
            }
            if (!glass) return;
            glass.SetFloat(FarEdge,distance);
            glass.SetFloat(Strength,mix);
        }

        void ReleasePortrait()
        {
            if (portrait != null)
            {
                if (portraitCamera)
                {
                    portraitCamera.RemoveCommandBuffer(Background,portrait);
                    if (!originalDepth) portraitCamera.depthTextureMode &= ~DepthTextureMode.Depth;
                }
                portrait.Release();
                portrait = null;
            }
            if (glass) Destroy(glass);
            glass = null;
            portraitCamera = null;
        }
    }
}
