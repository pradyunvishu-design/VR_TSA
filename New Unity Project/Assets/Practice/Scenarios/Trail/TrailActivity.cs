using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    public sealed partial class TrailActivity : ScenarioLayer
    {
        const string Instrument = "NorthRidge/RidgeInstruments";
        const int MapReader = 11; // Stationary hiker with the folded map on the lookout approach.
        static readonly Vector3 Dial = new(-.119f, 1.154f, -.20f);
        static readonly Vector3 Button = new(.181f, 1.046f, -.222f);
        Transform cups, needle, marker, plunger, mitten;
        readonly List<Transform> ribbons = new(3);
        BoxCollider buttonShape;
        ScenarioProp reset;
        RidgeWind wind;
        VenueWeather weather;
        float releaseAt, fallTime;
        Vector3 release, landing;
        Quaternion rest;
        bool landed;

        partial void PrepareTracks();

        protected override void OnSetup()
        {
            var model = Resources.Load<GameObject>(Instrument);
            var finish = Resources.Load<Material>(Instrument + " Finish");
            Transform post = null;
            foreach (var root in Room.gameObject.scene.GetRootGameObjects())
            {
                if (root.name != "Location art") continue;
                post = root.transform.Find("South concourse/Junction post");
                var finishes = root.transform.Find("Venue finishes");
                if (finishes) weather = finishes.GetComponent<VenueWeather>();
                break;
            }

            if (!post || !model || !finish || !finish.shader || !finish.shader.isSupported)
            {
                Debug.LogWarning("PULSE: North Ridge junction or instrument pack unavailable.", this);
                return;
            }

            Contents.position = post.TransformPoint(Vector3.down * .5f);
            var rig = Instantiate(model, Contents, false).transform;
            if (!Align(rig) || !rig.Find("Enamel case") || !rig.Find("Loop Live") ||
                !rig.Find("Loop Peak") || !rig.Find("Loop Cups") || !rig.Find("Loop Plunger") ||
                !rig.Find("Dropped mitten"))
            {
                rig.gameObject.SetActive(false);
                Debug.LogWarning("PULSE: incomplete North Ridge instrument import.", this);
                return;
            }
            foreach (var surface in rig.GetComponentsInChildren<MeshRenderer>())
            {
                surface.sharedMaterial = finish;
                surface.shadowCastingMode = ShadowCastingMode.Off;
                surface.lightProbeUsage = LightProbeUsage.Off;
                surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // Places exports the batches in a common metre grid, including the moving parts.
            Transform Pivot(string name, Vector3 center)
            {
                var pivot = new GameObject(name + " pivot").transform;
                pivot.SetParent(Contents, false);
                pivot.localPosition = center;
                rig.Find(name).SetParent(pivot, true);
                return pivot;
            }
            cups = Pivot("Loop Cups", new Vector3(0, 2.052f, 0));
            needle = Pivot("Loop Live", Dial);
            marker = Pivot("Loop Peak", Dial);
            plunger = Pivot("Loop Plunger", Button);
            mitten = Pivot("Dropped mitten", Vector3.zero);
            mitten.gameObject.SetActive(false);

            if (rig.Find("Loop Ribbon")) TieRibbons(post.parent, Pivot("Loop Ribbon", Vector3.zero));
            wind = new RidgeWind(Visit.seed, Visit.weather);
            PoseInstrument();
            buttonShape = plunger.gameObject.AddComponent<BoxCollider>();
            buttonShape.isTrigger = true;
            buttonShape.size = new Vector3(.19f, .095f, .043f);
            reset = Interactable(buttonShape, "Reset peak wind", ResetPeak, 1.85f);
            PrepareTracks();
        }

        // Use the FBX survey axes to resolve unit scale and axis conversion before placing pivots.
        static bool Align(Transform rig)
        {
            var origin = rig.Find("Survey Origin");
            var north = rig.Find("Survey North");
            var sky = rig.Find("Survey Sky");
            var east = rig.Find("Survey East");
            if (!origin || !north || !sky || !east) return false;
            Vector3 forward = north.position - origin.position;
            Vector3 up = sky.position - origin.position;
            Vector3 right = east.position - origin.position;
            if (forward.magnitude < .0001f || up.magnitude < .0001f || right.magnitude < .0001f) return false;
            var correction = Quaternion.Inverse(Quaternion.LookRotation(forward, up));
            rig.rotation = correction * rig.rotation;
            rig.localScale /= right.magnitude;
            rig.position += rig.parent.position - origin.position;
            Vector3 Offset(Transform point) => point.position - origin.position;
            return (Offset(east) - Vector3.right).sqrMagnitude < .000001f &&
                   (Offset(north) - Vector3.forward).sqrMagnitude < .000001f &&
                   (Offset(sky) - Vector3.up).sqrMagnitude < .000001f;
        }

        void TieRibbons(Transform trail, Transform ribbon)
        {
            // Tie off on the downwind side. All visuals stay under Contents, off the walking surface.
            void Tie(Vector3 anchor)
            {
                var knot = ribbons.Count == 0 ? ribbon : Instantiate(ribbon, Contents);
                knot.position = anchor;
                ribbons.Add(knot);
            }

            foreach (Transform post in trail)
            {
                if (post.name == "Lookout rail post" && Mathf.Abs(post.position.x - 3.15f) < .01f)
                    Tie(post.TransformPoint(new Vector3(.5f, .46f, .5f)));
                if (post.name == "Waypost" && post.position.x < 0 && Mathf.Abs(post.position.z + 14.67f) < .01f)
                    Tie(post.TransformPoint(new Vector3(.5f, .38f, 0)));
            }
            var register = Room.transform.Find("Refuge trail register/Register post");
            if (register) Tie(register.TransformPoint(new Vector3(.5f, .3f, 0)));
            if (ribbons.Count == 0) ribbon.gameObject.SetActive(false);
        }

        internal ScenarioProp IntroControl => reset;
        internal bool IntroDone { get; private set; }

        void ResetPeak()
        {
            wind.Reset(Age);
            IntroDone = true;
            Cue("trail.peak_reset", plunger.position);
        }

        void PoseInstrument()
        {
            // Use the same visit, gust and paused clock for the gauge and drifting snow.
            if (weather) weather.SetSpeed(wind.Speed);
            cups.localRotation = Quaternion.AngleAxis(wind.CupAngle, Vector3.up);
            needle.localRotation = Quaternion.AngleAxis(120f - wind.Speed * 4f, Vector3.forward);
            marker.localRotation = Quaternion.AngleAxis(120f - wind.Marker * 4f, Vector3.forward);
            if (wind.Plunger > 0f || plunger.localPosition.z != Button.z)
                plunger.localPosition = Button + Vector3.forward * (.019f * wind.Plunger);
            for (int i = 0; i < ribbons.Count; ++i)
            {
                var knot = ribbons[i];
                // The refuge is in the lee. Follow the eastward drift in AlpineArt.Snow.
                float exposure = knot.position.z > -5f ? .48f : 1f;
                float lift = Mathf.Clamp01(wind.Speed * exposure / 52f);
                float wave = Age * 8f + i * 2.3f;
                float roll = Mathf.Lerp(-64f, -6f, lift) + 4f * Mathf.Sin(wave);
                knot.localRotation = Quaternion.Euler(10f * Mathf.Sin(1.6f * wave), -18f, roll);
            }
        }

        protected override void OnTick(float delta)
        {
            if (wind == null) return;
            bool gust = wind.Sample(Age);
            PoseInstrument();
            if (Emergency)
            {
                if (!landed && Age >= releaseAt) DropMitten(Age - releaseAt);
                return;
            }
            // The sign boards themselves are decorative geometry. Ignore presses through the back.
            var offset = Eye ? Eye.transform.position - plunger.position : Vector3.zero;
            bool inFront = offset.z < 0f && offset.sqrMagnitude < 3.2f * 3.2f;
            if (buttonShape.enabled != inFront)
            {
                buttonShape.enabled = inFront;
                reset.enabled = inFront;
            }
            if (!gust) return;
            var reader = Person(MapReader);
            if (reader && reader.Activity == VenueActivity.Idle) reader.LookAt(cups, 1.3f);
            if (Eye && (Eye.transform.position - cups.position).sqrMagnitude < 81f)
                Cue("trail.cup_rattle", cups.position);
        }

        protected override void OnIncident()
        {
            if (!reset || releaseAt > 0f) return;
            reset.enabled = false;
            buttonShape.enabled = false;
            // Allow the folded map to fall first and the shared left-hand pose to come up.
            releaseAt = Age + .68f;
            landing = Lead.position + new Vector3(.4f, .022f, -.39f);
            rest = Quaternion.Euler(0, 38f + wind.Speed, 0);
        }

        protected override void OnCare(string action, bool accepted)
        {
            // A rapid handoff can move the person before the first drop frame. Leave the
            // loose mitten at the original mark instead of drawing a flight from the refuge.
            if (!accepted || action != "shelter" || !mitten || releaseAt <= 0 || mitten.gameObject.activeSelf) return;
            mitten.SetPositionAndRotation(landing, rest);
            mitten.gameObject.SetActive(true);
            landed = true;
        }

        void DropMitten(float seconds)
        {
            if (!mitten.gameObject.activeSelf)
            {
                var hiker = Person(0);
                release = hiker && hiker.LeftHand
                    ? hiker.LeftHand.position + Vector3.down * .119f
                    : Lead.position + new Vector3(.22f, 1.08f, -.29f);
                fallTime = Mathf.Sqrt(2f * Mathf.Max(.1f, release.y - landing.y) / 9.81f);
                mitten.gameObject.SetActive(true);
            }
            float t = Mathf.Clamp01(seconds / fallTime);
            var point = Vector3.Lerp(release, landing, t);
            point.y = Mathf.Lerp(release.y, landing.y, t * t);
            float tip = 1f - Mathf.SmoothStep(0, 1, t);
            mitten.SetPositionAndRotation(point, rest * Quaternion.Euler(76f * tip, -62f * tip, 15f * tip));
            if (t < 1f) return;
            landed = true;
            Cue("trail.mitten_snow", landing);
        }
    }
}
