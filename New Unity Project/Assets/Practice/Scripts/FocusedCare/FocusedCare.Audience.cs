using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class FocusedCare
    {
        Spectator[] audience;
        MaterialPropertyBlock tint;
        static int Fade;

        void EnsureAudience()
        {
            if (audience != null) return;
            var staged = new List<Spectator>();
            foreach (var guest in FindObjectsByType<CrowdBystander>())
            {
                if (guest.gameObject.scene != room.gameObject.scene || guest.GetComponent<PracticePatient>()) continue;
                staged.Add(new Spectator(guest));
            }
            audience = staged.ToArray();
        }

        void UpdateAudience(float amount)
        {
            if (audience == null) return;
            foreach (var person in audience) person.Update(amount, eye, tint);
        }

        void RestoreAudience()
        {
            if (audience == null) return;
            foreach (var person in audience) person.Update(0, null, tint);
            audience = null;
        }

        // Neither the source actor nor the routine is disabled. Walking, calls and deliveries
        // keep running, and an assigned helper can return even during a focused attempt.
        sealed class Spectator
        {
            readonly CrowdBystander guest;
            readonly Renderer[] parts;
            readonly Collider[] shapes;
            readonly bool[] muted, cleared;
            readonly Renderer near, far;
            bool hidden;
            float previous;

            internal Spectator(CrowdBystander actor)
            {
                guest = actor;
                parts = guest.GetComponentsInChildren<Renderer>(true);
                shapes = guest.GetComponentsInChildren<Collider>(true);
                muted = new bool[parts.Length];
                cleared = new bool[shapes.Length];
                if (!guest.Cast) return;
                near = guest.Cast.CloseView;
                far = guest.Cast.FarView;
            }

            internal void Update(float t, Camera viewer, MaterialPropertyBlock block)
            {
                if (!guest) return;
                if (guest.Response != null && guest.Response.Duty != WitnessDuty.None ||
                    guest.Cast && guest.Cast.IsTalking) t = 0;
                if (hidden && t < 1f && viewer)
                {
                    Vector3 gap = viewer.transform.position - guest.transform.position;
                    gap.y = 0;
                    // Avoid bringing a face or a pickup blocker back inside the player.
                    if (gap.sqrMagnitude < .48f * .48f) return;
                }
                if (previous == t) return;
                previous = t;
                ApplyFade(near, block, t);
                ApplyFade(far, block, t);
                bool conceal = t >= 1f;
                if (conceal == hidden) return;
                hidden = conceal;
                for (int i = 0; i < parts.Length; i++)
                {
                    var part = parts[i];
                    if (!part) continue;
                    if (conceal) muted[i] = !part.forceRenderingOff;
                    if (muted[i]) part.forceRenderingOff = conceal;
                }
                for (int i = 0; i < shapes.Length; i++)
                {
                    var shape = shapes[i];
                    if (!shape) continue;
                    if (conceal) cleared[i] = shape.enabled;
                    if (cleared[i]) shape.enabled = !conceal;
                }
            }

            static void ApplyFade(Renderer part, MaterialPropertyBlock block, float value)
            {
                if (!part) return;
                part.GetPropertyBlock(block);
                block.SetFloat(Fade, value);
                part.SetPropertyBlock(block);
            }
        }
    }

    public sealed partial class ScenarioRoutine
    {
        internal void ClearWorkingArea(Vector3 patient)
        {
            if (witnesses == null || !viewer || navigation == null) return;
            var centre = Vector3.Lerp(patient, viewer.position, .5f);
            foreach (var w in witnesses)
            {
                if (w == null || w.stage != ContactState.Normal || w.response == null ||
                    w.response.Duty != WitnessDuty.None || w.yielding || w.returning ||
                    w.yieldCooldown > sceneTime || Flat(w.walker.Position - centre).sqrMagnitude > 2.1f * 2.1f)
                    continue;
                YieldRoom(w, centre, 1.08f);
            }
        }
    }
}
