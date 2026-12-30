// Civilian waist pouch for practice adults. Contents, selection and use belong to the encounter.
using UnityEngine;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class PersonalPouch : MonoBehaviour
    {
        const string Label = "Personal zip pouch";
        public const float ZipFraction = .57f;
        public Transform DeviceSocket { get; private set; }
        public Transform ZipGrip { get; private set; }
        public Transform ZipStart { get; private set; }
        public Transform ZipEnd { get; private set; }
        public bool Valid => fold && DeviceSocket && ZipGrip && ZipStart && ZipEnd;

        Transform fold;
        Vector3 start, travel;

        /// <summary>Fit once after clothing selection. Only a standing adult has this waist frame.</summary>
        public static PersonalPouch Mount(PulseCastActor actor)
        {
            if (!actor || actor.Seated || actor.Member == null || !actor.Member.Adult || !actor.CloseView) return null;
            Transform hips = actor.Bone("Hips");
            Transform spine = actor.Bone("Spine");
            Transform a = actor.Bone("Thigh_L"), b = actor.Bone("Thigh_R");
            if (!hips || !spine || !a || !b) return null;
            Transform previous = hips.Find(Label);
            if (previous && previous.TryGetComponent(out PersonalPouch old)) return old;
            string key = actor.Member.name + "_" + actor.Clothing;
            if (!Read(out var model) || !Fitted(model, key)) return null;

            Vector3 right = (b.position - a.position).normalized;
            Vector3 up = Vector3.ProjectOnPlane(spine.position - hips.position, right).normalized;
            Vector3 front = Vector3.Cross(right, up).normalized;
            if (front.sqrMagnitude < .9f) return null;
            if (Vector3.Dot(front, actor.Facing) < 0f) front = -front;
            Vector3 offset = model.Point(key);
            Vector3 position = hips.position + offset.x * right + offset.y * up - offset.z * front;
            Vector3 aim = model.Point("Axis_" + key) - offset;
            Vector3 tangent = (right * aim.x - front * aim.z).normalized;
            Vector3 inward = (-right * aim.z - front * aim.x).normalized;
            if (tangent.sqrMagnitude < .9f || inward.sqrMagnitude < .9f) return null;
            Vector3 scale = hips.lossyScale;
            if (!float.IsFinite(scale.sqrMagnitude) || Mathf.Abs(scale.x) < 1e-6f ||
                Mathf.Abs(scale.y) < 1e-6f || Mathf.Abs(scale.z) < 1e-6f) return null;

            var root = PersonalModel.Child(hips, Label, Vector3.zero);
            root.SetPositionAndRotation(position, Quaternion.LookRotation(inward, up));
            float flip = Vector3.Dot(root.right, tangent) < 0f ? -1f : 1f;
            root.localScale = new Vector3(flip / scale.x, 1f / scale.y, 1f / scale.z);
            var art = root.gameObject.AddComponent<PersonalPouch>();
            art.Assemble(model, key);
            return art;
        }

        void Assemble(PersonalModel model, string key)
        {
            Vector3 hinge = model.Point("Fold");
            Vector3 origin = model.Point("Zip");
            Vector3 end = model.Point("ZipEnd");
            start = origin - hinge;
            travel = end - origin;
            fold = PersonalModel.Child(transform, "Front fold", hinge);
            ZipGrip = PersonalModel.Child(fold, "Pull grip", start);
            ZipStart = PersonalModel.Child(transform, "Track start", origin);
            ZipEnd = PersonalModel.Child(transform, "Track end", end);
            model.Attach("Body", transform, Vector3.zero);
            model.Attach("Belt_" + key, transform, Vector3.zero);
            model.Attach("Flap", fold, hinge);
            model.Attach("Slide", ZipGrip, origin);
            // A reference frame only. The caller owns the original FieldInstrument instance.
            DeviceSocket = PersonalModel.Child(transform, "Device seat", model.Point("Socket"));
            DeviceSocket.localRotation = Quaternion.AngleAxis(90f, Vector3.up) *
                Quaternion.AngleAxis(-43f, Vector3.forward);
        }

        /// <summary>Move the pull along its track, then lower the fabric front. Reversible, no timer.</summary>
        public void SetOpen(float open01)
        {
            if (!Valid) return;
            float amount = float.IsFinite(open01) ? Mathf.Clamp01(open01) : 0f;
            ZipGrip.localPosition = start + travel * Mathf.Clamp01(amount / ZipFraction);
            float angle = Mathf.SmoothStep(0f, -74f, (amount - ZipFraction) / (1f - ZipFraction));
            fold.localRotation = Quaternion.AngleAxis(angle, Vector3.right);
        }

        public static bool ValidatePack(out string problem)
        {
            problem = "Missing PULSE pouch, material, panels or mounting references.";
            if (!Read(out var model)) return false;
            foreach (var person in CastRoster.Members)
            {
                if (!person.Adult) continue;
                foreach (var outfit in new[] { Uniform.Everyday, Uniform.Cafe, Uniform.Work, Uniform.Cold })
                {
                    string key = person.name + "_" + outfit;
                    if (Fitted(model, key)) continue;
                    problem = "Missing waist fit for " + key;
                    return false;
                }
            }
            problem = string.Empty;
            return true;
        }

        static bool Read(out PersonalModel model) =>
            PersonalModel.Load("Pouch", out model) && model.Includes("Body") && model.Includes("Flap") &&
            model.Includes("Slide") && model.Marked("Fold") && model.Marked("Zip") &&
            model.Marked("ZipEnd") && model.Marked("Socket");

        static bool Fitted(PersonalModel model, string key) =>
            model.Includes("Belt_" + key) && model.Marked(key) && model.Marked("Axis_" + key);
    }
}
