using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        TreatmentTarget[] sites;
        ResponderHand helperGlove;
        Transform supporting;
        int controller = -1;
        bool nextAux;

        public void Secondary() => nextAux = true;

        void BindTargets()
        {
            if (sites == null) sites = FindObjectsByType<TreatmentTarget>();
            if (!room) room = GetComponent<PracticeRoom>();
        }

        public TreatmentTarget SiteFor(int patient, string action)
        {
            BindTargets();
            foreach (var t in sites)
                if (t && t.patientId == patient && t.Accepts(action)) return t;
            return null;
        }

        internal Vector3 Outward(TreatmentTarget site)
        {
            if (!site || !room || site.patientId < 0 || site.patientId >= room.patients.Length) return Vector3.back;
            var person = room.patients[site.patientId].transform;
            var actor = room.CastStage ? room.CastStage.ActorFor(person) : null;
            Vector3 forward = actor ? actor.Facing : -person.forward;
            if (site.Accepts("backblows")) return -forward;
            if (actor && site.Accepts("pressure") && actor.PadNormal.sqrMagnitude > .5f) return actor.PadNormal;
            if (site.Accepts("epinephrine"))
            {
                var a = actor ? actor.Bone("Thigh_R") : null;
                var b = actor ? actor.Bone("Thigh_L") : null;
                Vector3 side = a && b ? a.position - b.position : site.transform.position - person.position;
                side = Vector3.ProjectOnPlane(side, Vector3.up);
                if (side.sqrMagnitude > .0001f) return side.normalized;
            }
            return forward;
        }

        static bool Visible(Vector3 from, TreatmentTarget t)
        {
            Vector3 delta = t.transform.position - from;
            float length = delta.magnitude;
            if (length <= .03f) return true;
            if (!Physics.Raycast(from, delta, out var hit, length - .018f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return true;
            var patient = hit.collider.GetComponentInParent<PracticePatient>();
            return patient && patient.patientId == t.patientId;
        }

        TreatmentTarget pointed, preview;
        int previousUse;

        // Name the part under the pointer, including incorrect placements. These
        // are the same words for every tool, scenario and mode. This is useful
        // when a hand reaches around the patient and hides its own contact.
        internal string AimedArea
        {
            get
            {
                if (!held || !preview || !Assisted || !room || room.Suspended ||
                    !room.EmergencyActive || room.encounter?.SelectedPatient!=preview.patientId ||
                    held.actionId is "call" or "safety" or "monitor" or "preserve") return "";
                if (preview.Accepts("thrusts")) return "Abdomen";
                if (preview.Accepts("backblows")) return "Upper back";
                if (preview.Accepts("safety")) return "Face";
                if (preview.Accepts("tourniquet")) return "Upper arm";
                if (preview.Accepts("pressure")) return "Arm";
                if (preview.Accepts("shelter")) return "Chest";
                if (preview.Accepts("protect")) return "Hand";
                if (preview.Accepts("epinephrine")) return "Outer thigh";
                return "";
            }
        }
        void ForgetPoint()
        {
            previousUse=0;
            pointed=preview=null;
        }

        // Rank by the cursor's physical miss. A closer collider can overlap a
        // perfectly centered abdomen. Only a real tie favors the nearer site.
        internal TreatmentTarget Aim(Ray ray,TreatmentTarget exact,float maximum,int buttons=0)
        {
            var continuing=(buttons & previousUse)!=0 ? pointed : null;
            ForgetPoint();
            if (!room || room.encounter==null || room.encounter.SelectedPatient<0 ||
                !float.IsFinite(maximum) || maximum<=0) return null;
            int patient=room.encounter.SelectedPatient;
            if (exact && exact.patientId!=patient) return null;
            var direction=ray.direction.normalized;
            if (!(direction.sqrMagnitude>.99f)) return null;
            TreatmentTarget best=null;
            float error=float.PositiveInfinity, near=float.PositiveInfinity, lastError=float.PositiveInfinity;
            foreach (var site in sites)
            {
                if (!site || !site.isActiveAndEnabled || site.patientId!=patient || site.Accepts("preserve")) continue;
                Vector3 delta=site.transform.position-ray.origin;
                float depth=Vector3.Dot(delta,direction);
                if (!(depth>=.04f && depth<=maximum && delta.sqrMagnitude<=maximum*maximum)) continue;
                float miss=(delta-direction*depth).sqrMagnitude;
                float radius=.084f+.028f*depth;
                if (!(miss<=radius*radius) && exact!=site) continue;
                bool closer=miss<error || miss==error && depth<near;
                if ((!closer && continuing!=site) || !Visible(ray.origin,site)) continue;
                if (continuing==site) lastError=miss;
                if (!closer) continue;
                best=site;
                error=miss;
                near=depth;
            }
            // Dampen hand jitter only during the same uninterrupted press.
            // Occlusion, a controller change or a clean release clears the choice.
            if (continuing && best && continuing!=best && Mathf.Sqrt(lastError)<=Mathf.Sqrt(error)+.0125f)
                best=continuing;
            previousUse=buttons;
            preview=best;
            pointed=buttons!=0 ? best : null;
            return best;
        }

        internal TreatmentTarget Near(Vector3 point, float range)
        {
            if (!room || room.encounter == null || room.encounter.SelectedPatient < 0) return null;
            float best = range * range;
            TreatmentTarget nearest = null;
            foreach (var site in sites)
            {
                if (!site || !site.isActiveAndEnabled || site.patientId != room.encounter.SelectedPatient || site.Accepts("preserve")) continue;
                float d = (point - site.transform.position).sqrMagnitude;
                if (d >= best || !Visible(point, site)) continue;
                best = d;
                nearest = site;
            }
            return nearest;
        }

        Ray lastUseRay;
        bool overlayContact;
        bool ContinuingContact => held && held.Desktop &&
            (held.actionId=="pressure" && pressure.Phase is PressurePractice.State.Contact or PressurePractice.State.Pressing ||
             held.actionId=="epinephrine" && injector.State is InjectorPractice.Phase.Activated or InjectorPractice.Phase.Lift);

        internal bool CarryingContact() => overlayContact && ContinuingContact;
        internal void EnterOverlay()
        {
            overlayContact=ContinuingContact;
            if (!overlayContact) SuspendTouch();
            else previousSecondary=nextAux=false;
        }

        internal void OverlayTick(bool continuousUse,float dt)
        {
            if (!overlayContact || !ContinuingContact) { overlayContact=false; return; }
            // The dialog cannot move a tool, start treatment, or operate a second
            // control. Re-evaluate visibility and release against the original ray.
            var target=Aim(lastUseRay,null,2.6f,continuousUse?1:0);
            Operate(new ToolFrame(target,continuousUse,false,dt,true,pointer:lastUseRay));
        }

        public void Point(Ray ray, Collider hit, bool pressed, float dt) =>
            PointControls(ray,hit,pressed,dt,nextAux || (held && PracticeInput.Held(KeyCode.R)));

        // Live input and the desktop recording take share visibility, reach,
        // release edges, technique checks and the presentation of each tool.
        internal void PointControls(Ray ray, Collider hit, bool pressed, float dt, bool second)
        {
            overlayContact=false;
            if (pressed) lastUseRay=ray;
            if (!held) { Scan(ray,-1,pressed,dt); return; }
            BindTargets();
            if (controller!=-1) ForgetPoint();
            controller = -1;
            nextAux = false;
            if (room && room.encounter==null && held.Desktop)
            {
                held.PresentAt(null,Vector3.forward,dt,pressed);
                return;
            }
            var target = Aim(ray, hit ? hit.GetComponentInParent<TreatmentTarget>() : null, 2.6f,
                (pressed?1:0) | (second?2:0));
            Operate(new ToolFrame(target, pressed, second, dt, true, pointer:ray));
        }

        public void Tracked(int index, Transform hand, Transform other, bool trigger, bool assistButton, float dt, Transform pointer=null)
        {
            if (!held || !hand) return;
            BindTargets();
            if (controller!=index) ForgetPoint();
            controller = index;
            if (other != supporting)
            {
                supporting = other;
                helperGlove = other ? other.GetComponentInChildren<ResponderHand>(true) : null;
            }
            bool assist = Assisted;
            Vector3 tip = held.Contact.position;
            Vector3 axis = held.Gesture ? held.Contact.forward : held.transform.forward;
            if (!pointer || !assist) pointer=hand;
            var pointing = new Ray(pointer.position,pointer.forward);
            var contact = assist ? Aim(pointing, null, 2.6f,
                (trigger?1:0) | (assistButton || nextAux?2:0)) :
                Near(tip, held.Gesture ? .142f : .113f);
            Vector3 pinch = helperGlove ? helperGlove.Pinch.position : other ? other.position + other.forward * .08f : default;
            Vector3 support = helperGlove ? helperGlove.Palm.position : pinch;
            // An interrupted aim, even for one frame, must never uncap an injector,
            // operate a buckle or change the patient's support.
            bool operate = nextAux || assistButton;
            Operate(new ToolFrame(contact, trigger, operate, dt, assist, index,
                tip, axis, hand.rotation, other, pinch, support, pointing));
            nextAux = false;
        }

        internal bool Anchored() => IsPulling(0) || IsPulling(1) || held && (progress>0 || SupportEngaged ||
            HeldRecovery || BandGrip || held.actionId=="pressure" &&
            pressure.Phase is PressurePractice.State.Contact or PressurePractice.State.Pressing);

        internal bool Portable()
        {
            if (Checking || Anchored()) return false;
            if (!held) return true;
            if (held.actionId=="epinephrine")
                return injector.State==InjectorPractice.Phase.Covered || injector.State==InjectorPractice.Phase.Spent;
            return true;
        }

        public bool Assisted => !VRInteractionManager.Active || PracticeSession.Get().oneHand;
        public bool UsingSupport() => held && !Assisted &&
            (held.actionId == "epinephrine" && injector.Covered || IsAirway(held.actionId) ||
                held.actionId == "pressure" && !PressureTransferred || BandSupport || TrailSupport);
        public string FreeGesture() => UsingSupport() ? held.actionId == "epinephrine" || BandSupport ||
            HoldingTrail && trail.Step == TrailPractice.Stage.Folded ? "pinch" : "press" : null;

        public void SuspendTouch()
        {
            overlayContact=false;
            ForgetPoint();
            StopScan(true);
            StopPouch();
            progress = 0;
            current = null;
            previousSecondary = nextAux = false;
            if (held && IsAirway(held.actionId)) EndAirway(true);
            if (held && held.actionId == "pressure") EndPressure(true);
            if (held && held.actionId == "tourniquet") band.Stop(true);
            if (HoldingTrail) EndLayer(true);
            if (HeldRecovery) ReturnParcel(true);
            if (held && held.actionId == "epinephrine")
            {
                guardView = 0;
                if (injector.State != InjectorPractice.Phase.Lift) PutDownInjector(true);
            }
        }

        void Pulse(float strength, float seconds = .05f, bool opposite = false)
        {
            if (controller < 0 || !VRInteractionManager.Active || !PracticeSession.Get().vibration) return;
            int side = opposite ? 1 - controller : controller;
            var d = InputDevices.GetDeviceAtXRNode(side == 0 ? XRNode.LeftHand : XRNode.RightHand);
            if (d.isValid && d.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse && caps.numChannels > 0)
                d.SendHapticImpulse(0u, Mathf.Clamp(strength, 0, .65f), Mathf.Clamp(seconds, .015f, .16f));
        }
    }
}
