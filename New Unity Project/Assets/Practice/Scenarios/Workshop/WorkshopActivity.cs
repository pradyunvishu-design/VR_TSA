using UnityEngine;

namespace First180.Practice
{
    public sealed class WorkshopActivity : ScenarioLayer
    {
        const float Raised = 76f;
        const float Travel = .56f;
        const float TripTravel = .14f;
        const int ToolInspector = 11;
        WorkshopHardware hardware;
        ScenarioProp handle;
        BoxCollider grip;
        bool seated, moving, tripped;
        internal ScenarioProp IntroControl => handle;
        internal bool IntroDone { get; private set; }
        float moveStart, tripStart;
        Transform droppedTool;

        PulseCastActor inspector;
        Transform fittingTool;
        System.Random variation;
        float nextCheck, checkEnds;

        protected override void OnSetup()
        {
            variation = new System.Random(unchecked(Visit.seed ^ 0x574B5348));
            inspector = Person(ToolInspector);
            if (inspector && inspector.Anchor)
                fittingTool = inspector.Anchor.Find("Fitting tool");
            nextCheck = .35f + (float)variation.NextDouble() * 1.2f;

            hardware = WorkshopHardware.Mount(Contents);
            if (hardware == null)
            {
                Debug.LogWarning("PULSE Workshop hardware unavailable. Continuing the shared routine.", this);
                return;
            }

            SetAngle(Raised);
            grip = hardware.Hinge.gameObject.AddComponent<BoxCollider>();
            grip.isTrigger = true;
            grip.center = new Vector3(0f, .016f, -.149f);
            grip.size = new Vector3(.184f, .052f, .046f);
            handle = Interactable(grip, "Seat bracket on pins", ToggleBracket, 1.55f);
        }

        void SetAngle(float degrees) => hardware.Hinge.localRotation = Quaternion.Euler(degrees, 0f, 0f);

        void ToggleBracket()
        {
            if (moving || tripped || Emergency) return;
            moveStart = Age;
            moving = true;
            handle.enabled = grip.enabled = false;
            if (seated) Cue("workshop.bracket_lift", hardware.Hinge.position);
        }

        protected override void OnTick(float delta)
        {
            if (tripped)
            {
                FollowTrip(delta);
                return;
            }
            if (Age >= nextCheck && inspector && fittingTool)
            {
                nextCheck = Age + 4.2f + (float)variation.NextDouble() * 3.1f;
                if (!inspector.IsTalking && !inspector.Seated && inspector.Activity == VenueActivity.Idle)
                {
                    // The shared routine aligns the spanner after the hand pose. Looking at
                    // the tool separately avoids feeding that moving target back into arm IK.
                    float duration = 1.25f + (float)variation.NextDouble() * .85f;
                    inspector.Act(VenueActivity.Working, duration);
                    inspector.LookAt(fittingTool, duration);
                    checkEnds = Age + duration;
                }
            }
            if (!moving) return;

            float t = Mathf.Clamp01((Age - moveStart) / Travel);
            SetAngle(Mathf.SmoothStep(0f, Raised, seated ? t : 1f - t));
            if (t < 1f) return;

            seated = !seated;
            if (seated) IntroDone = true;
            moving = false;
            handle.Prompt = seated ? "Lift bracket" : "Seat bracket on pins";
            handle.enabled = grip.enabled = true;
            if (seated) Cue("workshop.bracket_seat", hardware.Hinge.position);
        }

        protected override void OnIncident()
        {
            if (tripped) return;
            tripped = true;
            tripStart = Age;
            if (inspector && Age < checkEnds && inspector.Activity == VenueActivity.Working && !inspector.IsTalking)
            {
                inspector.EndActivity();
                inspector.LookAt(null, 0f);
            }

            var routine = Room.GetComponent<ScenarioRoutine>();
            if (routine && routine.HasCollectedProp) droppedTool = routine.ActiveProp;

            if (hardware == null) return;
            // The friction hinge stays where it was released. No pending seating cue or hit.
            moving = false;
            handle.enabled = grip.enabled = false;
            hardware.Pilot.SetActive(false);
            // Show an open contact immediately. Only the passive indicator travels to its stop.
            hardware.Contact.localRotation = Quaternion.Euler(0f, 0f, -26f);
            Cue("workshop.contact_trip", hardware.Contact.position);
        }

        void FollowTrip(float delta)
        {
            float elapsed = Age - tripStart;
            if (hardware != null && elapsed - delta < TripTravel)
            {
                float t = Mathf.Clamp01(elapsed / TripTravel);
                hardware.Contact.localRotation = Quaternion.Euler(0f, 0f, -42f + 16f * (1f - t) * (1f - t));
            }

            // Only sound an actual release, at the position supplied by ScenarioRoutine.
            if (!droppedTool) return;
            if (droppedTool.position.y <= .09f)
            {
                Cue("workshop.spanner_floor", droppedTool.position);
                droppedTool = null;
            }
            else if (elapsed > 1.2f) droppedTool = null;
        }
    }
}
