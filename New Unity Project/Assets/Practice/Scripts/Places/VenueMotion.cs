using UnityEngine;

namespace First180.Practice
{
    /// <summary>Scenic movement only. No event state, interactions, audio, or random draws.</summary>
    public sealed class VenueMotion : MonoBehaviour
    {
        PracticeRoom room;
        float seconds;
        MovingPart train, hours, minutes, sweep;
        MovingPart[] bridge, east;
        MovingPart upper, forearm, probe, northRotor, southRotor;
        MovingPart gondola;

        internal void Bind(PracticeRoom owner)
        {
            room = owner;
            if (owner.scenarioId == 2)
            {
                bridge = new MovingPart[5];
                east = new MovingPart[8];
            }
            foreach (var part in GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (part.name)
                {
                    case "Ridge express": train = new MovingPart(part.transform); break;
                    case "Clock Hours": hours = new MovingPart(part.transform); break;
                    case "Clock Minutes": minutes = new MovingPart(part.transform); break;
                    case "Clock Seconds": sweep = new MovingPart(part.transform); break;
                    case "Robot upper arm": upper = new MovingPart(part.transform); break;
                    case "Robot forearm": forearm = new MovingPart(part.transform); break;
                    case "Robot probe": probe = new MovingPart(part.transform); break;
                    case "Rotor North": northRotor = new MovingPart(part.transform); break;
                    case "Rotor South": southRotor = new MovingPart(part.transform); break;
                    case "Gondola 04": gondola = new MovingPart(part.transform); break;
                    default:
                        if (bridge == null) break;
                        var name = part.name;
                        if (string.IsNullOrEmpty(name)) break;
                        int index = name[name.Length - 1] - '0';
                        if ((uint)index < bridge.Length && name.StartsWith("Loop Bridge ", System.StringComparison.Ordinal))
                            bridge[index] = new MovingPart(part.transform);
                        else if ((uint)index < east.Length && name.StartsWith("Loop East ", System.StringComparison.Ordinal))
                            east[index] = new MovingPart(part.transform);
                        break;
                }
            }
        }

        void Update()
        {
            if (!room || room.Suspended) return;
            seconds += Time.deltaTime;
            switch (room.scenarioId)
            {
                case 1: RailService(); break;
                case 2:
                    // Each batch loops inside closed conveyor hoods just beyond the end rollers.
                    Belt(bridge, Vector3.right, 4.112f, 1.97f, .88f);
                    Belt(east, Vector3.forward, 1.63f, 0f, .47f);
                    break;
                case 3: InspectionCycle(); break;
                case 4: CableCar(); break;
            }
        }

        void CableCar()
        {
            // Pause for three seconds in each loading dock. The carriage follows the
            // sag of the two cables in ridge.py and stays level through both reversals.
            float leg = Mathf.PingPong(seconds + 12f, 24f);
            float x = Mathf.SmoothStep(-19.275f, 19.275f, (leg - 1.5f) / 21f);
            gondola.Move(new Vector3(x, .00381f * x * x, 0f));
        }

        void Belt(MovingPart[] parts, Vector3 axis, float spacing, float start, float speed)
        {
            if (parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                float offset = start + i * spacing;
                float travel = Mathf.Repeat(offset + seconds * speed, spacing * parts.Length);
                parts[i].Move(axis * (travel - offset));
            }
        }

        void RailService()
        {
            var pivot = new Vector3(3.80f, 3.219f, -2.23f);
            hours.Rotate(pivot, Vector3.forward, -seconds / 120f);
            minutes.Rotate(pivot, Vector3.forward, -seconds * .1f);
            sweep.Rotate(pivot, Vector3.forward, -Mathf.Floor(seconds) * 6f);

            // The car spends its first twelve seconds in the station. It is behind solid
            // end screens before resetting at the opposite end of the track.
            float t = Mathf.Repeat(seconds, 48f);
            float offset = t < 12 ? 0 : t < 28 ? Mathf.SmoothStep(0, 64, (t - 12) / 16f)
                : Mathf.SmoothStep(-64, 0, (t - 28) / 20f);
            train.Move(Vector3.forward * offset);
        }

        // Only the sealed observation lab runs machinery. The three public drilling stations
        // are isolated. The robot checks bracket clearances with its gauge pointing down.
        void InspectionCycle()
        {
            northRotor.Rotate(new Vector3(.18f, 4.107f, -5.413f), Vector3.up, seconds * 69f);
            southRotor.Rotate(new Vector3(.18f, 4.107f, -21.878f), Vector3.up, seconds * 73f);
            var shoulder = new Vector3(11.468f, 1.18f, .651f);
            var elbow = new Vector3(11.468f, 2.063f, .251f);
            var wrist = new Vector3(11.468f, 1.816f, -.846f);
            float phase = seconds * .7f;
            float tilt = 18f * Mathf.Sin(phase);
            float lean = -9f * Mathf.Sin(phase) + 3f * Mathf.Sin(2f * phase);
            var elbowShift = Quaternion.AngleAxis(tilt, Vector3.right) * (elbow - shoulder) - (elbow - shoulder);
            var toolShift = Quaternion.AngleAxis(lean, Vector3.right) * (wrist - elbow) - (wrist - elbow);
            upper.Rotate(shoulder, Vector3.right, tilt);
            forearm.Rotate(elbow, Vector3.right, lean, elbowShift);
            probe.Move(elbowShift + toolShift);
        }

        // Imported batches share a model-space origin. Use an absolute pose each frame
        // to keep clock pivots aligned across long practice sessions.
        readonly struct MovingPart
        {
            readonly Transform part;
            readonly Vector3 position;
            readonly Quaternion rotation;
            internal MovingPart(Transform item)
            {
                part = item;
                position = item.position;
                rotation = item.rotation;
            }
            internal void Move(Vector3 delta)
            {
                if (part) part.position = position + delta;
            }
            internal void Rotate(Vector3 around, Vector3 axis, float angle, Vector3 shift = default)
            {
                if (!part) return;
                var delta = Quaternion.AngleAxis(angle, axis);
                part.SetPositionAndRotation(around + shift + delta * (position - around), delta * rotation);
            }
        }
    }
}
