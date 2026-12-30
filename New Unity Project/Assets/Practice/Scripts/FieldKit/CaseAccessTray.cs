using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // A removable two-level insert for the cart-mounted case. It moves the slot
    // parents, never the grabbed objects, their colliders or the original hinge.
    internal sealed class CaseAccessTray
    {
        const float Front = .026f, Rear = .104f, Tilt = 13f;
        const float Seat = .083f; // FieldInstrument's authored grip-to-base offset.
        const float Start = .38f, End = .96f;
        readonly Transform root;
        readonly Transform[] slots = new Transform[6], pads = new Transform[6], stems = new Transform[6];
        readonly Vector3[] homes = new Vector3[6];
        float last;

        internal static CaseAccessTray TryFit(PracticeRoom room, Transform cart, FieldInstrument kit)
        {
            if (!room || room.scenarioId < 0 || !cart || !kit || !kit.Slot(0)) return null;
            var top = cart.Find("Instrument worktop");
            var body = cart.Find("Enamel drawer housing");
            if (!top || !body || !top.TryGetComponent<MeshFilter>(out var form) ||
                !form.sharedMesh || form.sharedMesh.bounds.size != Vector3.one ||
                !top.TryGetComponent<MeshRenderer>(out var surface) || !surface.sharedMaterial ||
                !body.TryGetComponent<MeshRenderer>(out var housing) || !housing.sharedMaterial) return null;

            // Decline an unrecognised unit. No support shapes or transform changes
            // are made until all six neutral slot poses are known.
            for (int i = 0; i < 6; ++i)
            {
                var slot = kit.Slot(i);
                var at = new Vector3((i % 3 - 1) * .202f, .114f, i < 3 ? -.094f : .094f);
                if (!slot || slot.parent != kit.Slot(0).parent || slot.localRotation != Quaternion.identity ||
                    (slot.localPosition - at).sqrMagnitude > .00000025f) return null;
            }
            return new CaseAccessTray(kit, form.sharedMesh, surface.sharedMaterial, housing.sharedMaterial);
        }

        CaseAccessTray(FieldInstrument kit, Mesh block, Material surface, Material housing)
        {
            root = new GameObject("Retracting case insert").transform;
            root.gameObject.SetActive(false);
            root.SetParent(kit.Slot(0).parent, false);
            for (int i = 0; i < slots.Length; ++i)
            {
                slots[i] = kit.Slot(i);
                homes[i] = slots[i].localPosition;
                pads[i] = Part("Enamel shelf", block, surface);
                stems[i] = Part("Lift support", block, housing);
            }
        }

        Transform Part(string name, Mesh block, Material finish)
        {
            var part = new GameObject(name);
            part.transform.SetParent(root, false);
            part.AddComponent<MeshFilter>().sharedMesh = block;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        // Both drag and assisted opening drive the same reversible curve. The
        // deployed case is already low enough to see inside. Leave it flat.
        internal void Follow(float opening, bool delivered)
        {
            float t = delivered ? 0f : Mathf.Clamp01((opening - Start) / (End - Start));
            if (last == t) return;
            last = t;
            if (t == 0f)
            {
                root.gameObject.SetActive(false);
                for (int i = 0; i < slots.Length; ++i)
                    slots[i].SetLocalPositionAndRotation(homes[i], Quaternion.identity);
                return;
            }
            float amount = t*t*(3f - 2f*t);
            Quaternion lean = Quaternion.Euler(-Tilt * amount, 0f, 0f);
            for (int i = 0; i < slots.Length; ++i)
            {
                float lift = (i < 3 ? Front : Rear) * amount;
                Quaternion tilt = i < 3 ? Quaternion.identity : lean;
                Vector3 basePoint = homes[i] - Vector3.up * Seat;
                Vector3 seat = basePoint + Vector3.up * lift;
                Vector3 normal = tilt * Vector3.up;
                // Tilt about the base instead of swinging the object around its grab pivot.
                slots[i].SetLocalPositionAndRotation(seat + normal * Seat, tilt);
                pads[i].SetLocalPositionAndRotation(seat - normal * (.003f * amount), tilt);
                pads[i].localScale = new Vector3(.169f, .006f * amount, .116f);
                float post = lift - .003f * amount;
                stems[i].localPosition = basePoint + Vector3.up * (.5f * post);
                stems[i].localScale = new Vector3(.127f, post, .018f);
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }
    }
}
