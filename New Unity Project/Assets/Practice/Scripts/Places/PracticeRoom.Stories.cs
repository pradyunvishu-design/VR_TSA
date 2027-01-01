using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        // A replay is a change to the arrival and the public routine only. No case,
        // equipment or onset state depends on noticing (or missing) the signal.
        sealed class StoryBeat
        {
            internal readonly string west, east, waiting, live, objective, cue;
            internal readonly Color accent;
            internal StoryBeat(string west, string east, string waiting, string live, string objective,
                string cue, Color32 accent)
            {
                this.west = west; this.east = east;
                this.waiting = waiting; this.live = live;
                this.objective = objective; this.cue = cue; this.accent = accent;
            }
        }

        static readonly StoryBeat[] ReplayBeats =
        {
            new("ESPRESSO", "FILTER", "Brewing", "Ready", "Look at 'Ready' by the arch", "cafe_ticket_press",
                new Color32(255,198,128,255)),
            new("CITRUS", "APPLE", "Preparing", "Pick up", "Look at 'Pick up' by the arch", "dining.plate",
                new Color32(201,232,124,255)),
            new("WEST BAY", "EAST BAY", "Waiting", "Loading", "Look at 'Loading' by the arch", "parcel.reader",
                new Color32(254,196,67,255)),
            new("BENCH A", "BENCH B", "On shift", "Handover", "Look at 'Handover' by the arch", "workshop.bracket_seat",
                new Color32(139,223,246,255)),
            new("WEST WIND", "EAST WIND", "Steady", "Gusts", "Look at 'Gusts' by the arch", "snow_sift",
                new Color32(255,178,98,255))
        };

        Text signalStatus, signalNumber;
        Image signalBand, signalProgress;
        const float LookTime = .35f;
        ParticleSystem storyFlurry;
        bool storyFinished, signalOn;
        float arrivalAge, signalDwell;
        int routeBeats;
        internal bool StoryObserved { get; private set; }
        internal Vector3 StoryTarget { get; private set; }
        internal string StoryObjective => !signalStatus ? "" : StoryObserved ? "Signal spotted" :
            ReplayBeats[scenarioId].objective;

        internal void StartStory()
        {
            if ((uint)scenarioId >= ReplayBeats.Length || !court || signalStatus ||
                !session.StoryActive(scenarioId)) return;
            // Reuse a visit bit without consuming another draw from any encounter RNG.
            int liveSide = (Visit.castSeed >> 6) & 1;
            int ticket = 11 + Visit.castSeed % 86;
            for (int side = 0; side < 2; side++)
                PlaceIndicator(side, side == liveSide, ticket + side);
            if (routine) routine.StageReplayLanes(liveSide);
            if (scenarioId == 4 && !session.reducedMotion) PrepareFlurry();
        }

        void PlaceIndicator(int side, bool live, int ticket)
        {
            StoryBeat story = ReplayBeats[scenarioId];
            float sign = side == 0 ? -1 : 1;
            // Above the existing shop placards or seated on the trail's timber rail.
            Vector3 at = scenarioId == 4 ? new Vector3(sign * 2.34f, 1.55f, -.39f) :
                new Vector3(sign * 4.14f, 2.38f, -.42f);
            string station = side == 0 ? story.west : story.east;
            var panel = new PulseSurface(court, "Arrival | " + station, at, .004f, 510, 200);
            panel.Strip("Enamel", 0, 0, 510, 200, PulseSurface.Rail);
            var band = panel.Strip("Signal", 0, 0, 510, 13, PulseSurface.Hairline);
            panel.Print("Station", station, 23, 21, 290, 55, 35, PulseSurface.Dim, true);
            panel.Strip("Divider", 181, 88, 3, 83, PulseSurface.Hairline);
            string value = scenarioId switch
            {
                2 => side == 0 ? "07" : "12",
                3 => side == 0 ? "01" : "02",
                4 => "14",
                _ => ticket.ToString()
            };
            string unit = scenarioId switch { 0 => "ORDER", 1 => "TRAY", 2 => "LANE", 3 => "CREW", _ => "km/h" };
            panel.Print("Number key", unit, 325, 21, 160, 55, 32, PulseSurface.Dim, false, TextAnchor.MiddleRight);
            var number = panel.Print("Number", value, 3, 71, 175, 117, 91, PulseSurface.Paper, true, TextAnchor.MiddleCenter);
            var status = panel.Print("Status", story.waiting, 205, 73, 293, 111, 55, PulseSurface.Dim, true);
            if (!live) return;
            signalBand = band;
            signalNumber = number;
            signalStatus = status;
            if (session.ChallengeActive(scenarioId))
                signalProgress = panel.Strip("Observation", 0, 188, 0, 12, PulseSurface.Mint);
            StoryTarget = panel.root.position;
        }

        void PrepareFlurry()
        {
            var weather = court.parent.Find("North Ridge winter refuge/Snow over the lookout");
            if (!weather || !weather.TryGetComponent<ParticleSystem>(out var source)) return;
            storyFlurry = Instantiate(source, court, false);
            storyFlurry.name = "Spindrift across the deck";
            storyFlurry.transform.localPosition = new Vector3(-1.2f, 3.9f, -3.65f);
            storyFlurry.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = storyFlurry.main;
            main.maxParticles = 110;
            main.prewarm = false;
            var shape = storyFlurry.shape;
            shape.scale = new Vector3(11f, .3f, 6.5f);
            var wind = storyFlurry.velocityOverLifetime;
            wind.x = new ParticleSystem.MinMaxCurve(.73f, 1.36f);
            var emission = storyFlurry.emission;
            emission.rateOverTime = 47f;
        }

        internal void TickStory()
        {
            if (!signalStatus || storyFinished) return;
            if (EmergencyActive || !session.StoryActive(scenarioId))
            {
                storyFinished = true;
                if (routine) routine.EndReplayLanes();
                if (storyFlurry) storyFlurry.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }
            Camera eye = Camera.main;
            if (!eye || IntroBusy)
            {
                if (signalDwell > 0 && !StoryObserved) ShowObservation(0);
                return;
            }
            arrivalAge += Time.deltaTime;
            if (!signalOn && arrivalAge >= .72f)
            {
                StoryBeat story = ReplayBeats[scenarioId];
                signalOn = true;
                signalBand.color = signalNumber.color = signalStatus.color = story.accent;
                signalStatus.text = story.live;
                if (scenarioId == 4) signalNumber.text = "43";
                EmitLocalCue(story.cue, StoryTarget);
            }
            // Manual stepping follows the room's pause state and leaves the three
            // continuous weather systems and the interactive wind gauge untouched.
            if (signalOn && storyFlurry)
            {
                if (session.reducedMotion || arrivalAge >= 10f) Destroy(storyFlurry.gameObject);
                else
                {
                    if (arrivalAge >= 6f && storyFlurry.emission.enabled)
                    {
                        var emission = storyFlurry.emission;
                        emission.enabled = false;
                    }
                    storyFlurry.Simulate(Time.deltaTime, false, false, false);
                }
            }
            if (signalOn && signalProgress && !StoryObserved)
                ShowObservation(FacingSignal(eye) ? signalDwell + Mathf.Min(.1f, Time.deltaTime) : 0);
            // Each encounter is local to the lane the visitor is passing, never on a timer
            // that might play over an emergency if the visitor stops to explore.
            float z = eye.transform.position.z;
            if (!routine || routeBeats >= 2 || z < (routeBeats == 0 ? -25f : -15f)) return;
            routine.PassReplayGroup(routeBeats++);
        }

        void ShowObservation(float seconds)
        {
            if (signalDwell == seconds) return;
            signalDwell = seconds;
            StoryObserved = seconds >= LookTime;
            if (session.reducedMotion && !StoryObserved) return;
            signalProgress.rectTransform.sizeDelta = new Vector2(510 * Mathf.Clamp01(seconds / LookTime), 12);
        }

        bool FacingSignal(Camera eye)
        {
            Vector3 origin = eye.transform.position, delta = StoryTarget - origin;
            Vector3 forward = eye.transform.forward;
            if (delta.z <= .1f || delta.sqrMagnitude >= 81f || forward.z < .04f) return false;
            // Looking at either the number or the status should work at arm's length.
            Vector3 point = origin + forward * (delta.z / forward.z);
            Vector3 offset = point - StoryTarget;
            return Mathf.Abs(offset.x) <= 1.02f && Mathf.Abs(offset.y) <= .4f &&
                !BlockedAtArrival(eye, point) &&
                !Physics.Linecast(origin, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
