using UnityEngine;

namespace First180.Practice
{
    /// <summary>North Ridge only. Reuse the scene's soft snow sprite and the animated cast head targets.</summary>
    [DefaultExecutionOrder(560)]
    [DisallowMultipleComponent]
    public sealed class VenueWeather : MonoBehaviour
    {
        struct Breath
        {
            public float next;
            public int puff;
        }

        PracticeRoom room;
        Camera viewer;
        ParticleSystem east, west, extension, mist;
        Breath[] cycles = System.Array.Empty<Breath>();
        float seconds, nextGust, breeze;
        float measuredSpeed = -1f;
        bool suspended;

        // The optional wind gauge calls this with its sampled speed in km/h.
        public void SetSpeed(float speed) => measuredSpeed = Mathf.Clamp(speed, 0f, 60f);

        internal void Bind(PracticeRoom owner, Transform refuge)
        {
            room = owner;
            viewer = Camera.main;
            foreach (Transform child in refuge)
            {
                if (child.name != "Drifting snow outside shelter") continue;
                var system = child.GetComponent<ParticleSystem>();
                if (!system) continue;
                if (child.localPosition.x > 0f) east = system;
                else west = system;
            }
            if (!east || !west)
            {
                enabled = false;
                return;
            }
            extension = Copy(east, refuge, "Snow over the lookout", new Vector3(0, 4.02f, -16.39f));
            var main = extension.main;
            main.maxParticles = 284;
            var shape = extension.shape;
            shape.scale = new Vector3(19.62f, .3f, 19.82f);
            UpdateWind();
            extension.Play(false);

            // One shared, world-space emitter. Exhalations keep drifting after each person moves.
            mist = Copy(east, refuge, "Breath on the trail", new Vector3(0, 1.5f, -8f));
            main = mist.main;
            main.prewarm = false;
            main.maxParticles = 72;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = mist.emission;
            emission.enabled = false;
            shape = mist.shape;
            shape.enabled = false;
            var velocity = mist.velocityOverLifetime;
            velocity.enabled = false;
            var spread = mist.sizeOverLifetime;
            spread.enabled = true;
            spread.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .41f, 1f, 1.9f));
            var fade = mist.colorOverLifetime;
            fade.enabled = true;
            var curve = new Gradient();
            curve.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.88f, .23f),
                        new GradientAlphaKey(.5f, .57f), new GradientAlphaKey(0f, 1f) });
            fade.color = curve;
            mist.Play(false);
        }

        static ParticleSystem Copy(ParticleSystem original, Transform parent, string label, Vector3 at)
        {
            var system = Instantiate(original, parent, false);
            system.name = label;
            system.transform.localPosition = at;
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        void UpdateWind()
        {
            // Let the junction gauge drive all three fields. Use ambient wind without that layer.
            breeze = measuredSpeed >= 0f ? Mathf.InverseLerp(7f, 54f, measuredSpeed)
                : .50f + .28f * Mathf.Sin(.521f * seconds) + .21f * Mathf.Sin(1.17f * seconds + 2f);
            Shift(east, 16f);
            Shift(west, 8f);
            Shift(extension, 41f);
            nextGust = seconds + .33f;
        }

        void Shift(ParticleSystem system, float rate)
        {
            if (!system) return;
            var wind = system.velocityOverLifetime;
            wind.x = new ParticleSystem.MinMaxCurve(.078f + .13f * breeze, .24f + .28f * breeze);
            var emission = system.emission;
            emission.rateOverTime = rate * (.81f + .43f * breeze);
        }

        void LateUpdate()
        {
            if (!room) return;
            if (room.Suspended != suspended)
            {
                suspended = room.Suspended;
                SetPaused(east);
                SetPaused(west);
                SetPaused(extension);
                SetPaused(mist);
            }
            if (suspended) return;
            seconds += Time.deltaTime;
            if (seconds >= nextGust) UpdateWind();
            if (!room.CastStage || !mist) return;
            if (!viewer) viewer = Camera.main;
            if (!viewer) return;
            var actors = room.CastStage.Actors;
            if (actors.Count > cycles.Length) System.Array.Resize(ref cycles, actors.Count);
            var eye = viewer.transform.position;
            for (int i = 0; i < actors.Count; ++i)
            {
                var actor = actors[i];
                if (!actor || !actor.Head || !actor.Anchor || !actor.isActiveAndEnabled || actor.Member.Infant) continue;
                ref var cycle = ref cycles[i];
                float phase = Mathf.Repeat(.618034f * (i + 1), 1f);
                if (cycle.next == 0f) cycle.next = seconds + .24f + phase * 2.56f;
                if (seconds < cycle.next) continue;
                int puff = cycle.puff;
                cycle.puff = (puff + 1) % 4;
                cycle.next = seconds + (puff < 3 ? .09f : actor.InDistress ? 1.84f : 2.45f + phase * 1.11f);
                var head = actor.Head.position;
                float distanceSq = (head - eye).sqrMagnitude;
                if (distanceSq > 144f || distanceSq < .16f) continue;
                if (head.x > -7.52f && head.x < -2.48f && head.z > 1.48f && head.z < 6.74f) continue;
                if (actor.Anchor.TryGetComponent<PatientManager>(out var state) &&
                    (state.breathing <= .1f || state.stability <= 0f)) continue;

                Vector3 facing = actor.Facing;
                float size = Mathf.Clamp(actor.Member.height / 1.65f, .68f, 1.07f);
                float opacity = Mathf.Clamp01((144f - distanceSq) / 80f) * .22f;
                mist.Emit(new ParticleSystem.EmitParams
                {
                    position = head + size * (facing * .18f - Vector3.up * .027f),
                    velocity = facing * (.339f - puff * .033f) + Vector3.up * (.098f + phase * .031f)
                        + Vector3.right * (.063f + .19f * breeze),
                    startSize = size * (.14f + .014f * puff),
                    startLifetime = .74f + .058f * puff,
                    startColor = new Color(.87f, .94f, 1f, opacity)
                }, 1);
            }
        }

        void SetPaused(ParticleSystem system)
        {
            if (!system) return;
            if (suspended) system.Pause(false);
            else system.Play(false);
        }
    }
}
