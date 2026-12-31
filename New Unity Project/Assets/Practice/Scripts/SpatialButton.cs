using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    public class SpatialButton : MonoBehaviour
    {
        public System.Action action;
        public bool Available { get; private set; } = true;
        void Awake()
        {
            restScale = transform.localScale;
            scaled = true;
        }
        int hoveringHands;
        MaterialPropertyBlock properties;
        Renderer face;
        UnityEngine.UI.Graphic graphic;
        Color rest;
        Vector3 restScale;
        bool scaled;

        internal void BindFace(UnityEngine.UI.Graphic surface, Color normal)
        {
            graphic=surface;
            rest=normal;
            restScale=transform.localScale;
            scaled=true;
            Paint();
        }
        static readonly int Tint = Shader.PropertyToID("_Color");

        public void SetAvailable(bool available)
        {
            if (Available == available) return;
            Available = available;
            Paint();
        }

        public void SetHover(int hand, bool inside)
        {
            int mask = 1 << hand;
            int next = inside ? hoveringHands | mask : hoveringHands & ~mask;
            if (next == hoveringHands) return;
            hoveringHands = next;
            Paint();
            if (!scaled)
            {
                restScale = transform.localScale;
                scaled = true;
            }
            float lift = Available && hoveringHands != 0 ? 1.035f : 1f;
            transform.localScale = restScale * lift;
        }

        void Paint()
        {
            if (graphic)
            {
                graphic.color=!Available ? PulseSurface.Sea : hoveringHands==0 ? rest :
                    rest == PulseSurface.Mint ? Color.Lerp(rest, PulseSurface.Paper, .65f) :
                    Color.Lerp(rest, PulseSurface.Mint, .34f);
                return;
            }
            if (!face) face = GetComponent<Renderer>();
            if (!face || !face.sharedMaterial) return;
            properties ??= new MaterialPropertyBlock();
            face.GetPropertyBlock(properties);
            Color color = !Available ? new Color(.10f,.12f,.14f)
                : hoveringHands != 0 ? new Color(.09f,.43f,.40f) : face.sharedMaterial.color;
            properties.SetColor(Tint,color);
            face.SetPropertyBlock(properties);
        }

        public void Invoke()
        {
            if (!Available || !isActiveAndEnabled || action==null) return;
            var session=PracticeSession.Instance;
            if (session && session.Presenting) return;
            if (session && session.uiSounds) session.uiSounds.SelectSound();
            if (session && session.vibration && VRInteractionManager.Active)
            {
                for (int hand = 0; hand < 2; hand++)
                    if ((hoveringHands & (1 << hand)) != 0)
                    {
                        var device = InputDevices.GetDeviceAtXRNode(hand == 0 ? XRNode.LeftHand : XRNode.RightHand);
                        if (device.isValid && device.TryGetHapticCapabilities(out var caps) &&
                            caps.supportsImpulse && caps.numChannels > 0)
                            device.SendHapticImpulse(0u, .22f, .04f);
                    }
            }
            action.Invoke();
        }
    }
}
