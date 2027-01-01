// Visual grip tracking is tested separately. Scene tests inject tracked trigger and pose samples.
using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    internal static class RhythmDrill
    {
        public static bool BlockInput => false;
        internal static void Track(int index,HandInput sample,Transform aim,Transform hand,LineRenderer line) { }
    }

    internal static class EquipmentDouble
    {
        internal static void Point(this TreatmentManager care, Ray ray, Collider hit, bool pressed, float dt) { }
        internal static bool Portable(this TreatmentManager care) => true;
        internal static bool Anchored(this TreatmentManager care) => false;
        internal static bool CarryingContact(this TreatmentManager care) => false;
        internal static void EnterOverlay(this TreatmentManager care) { }
        internal static void OverlayTick(this TreatmentManager care, bool carry, float dt) { }
        internal static void Scan(this TreatmentManager care, Ray ray, int index, bool pressed, float dt) { }
        internal static void Tracked(this TreatmentManager care, int index, Transform held, Transform other,
            bool trigger, bool assist, float dt, Transform pointer=null) { }
        internal static SpatialButton sideFace=null;
        internal static bool SideControl(this SpatialPanel panel,int index,Ray ray,out SpatialButton button,out Vector3 point)
        { button=sideFace;point=default;return button; }
        internal static SpatialButton gripFace=null;
        internal static System.Action<Transform> takeGrip=null;
        internal static bool GripPose(this SpatialPanel panel,SpatialButton button,Transform hand)
        {
            if (!gripFace || gripFace!=button) return false;
            takeGrip?.Invoke(hand);
            return true;
        }
        internal static bool PersonalControl(this SpatialPanel panel) => false;
        internal static void HideCursor(this SpatialPanel panel,int index) { }
        internal static SpatialButton PointControl(this SpatialPanel panel,int index,Ray ray,out Vector3 point)
        { point=default;return null; }
        internal static void Recall(this SpatialPanel panel) => panel.Recenter();
        internal static bool IsPulling(this TreatmentManager care, int side) => false;
        internal static bool AvailableTool(this TreatmentManager care,TreatmentTool tool) => tool;
        internal static bool ContinueInspection(this TreatmentManager care,Transform hand) => false;
        internal static bool FindBand(this TreatmentManager care,Ray ray,Transform hand,bool choose) => false;
        internal static bool HandPocket(this TreatmentManager care, int index, Transform hand, bool grip, bool down,Transform pointer=null) => false;
        internal static bool PointPocket(this TreatmentManager care, Ray ray, bool active, Transform user, out string text)
        { text=""; return false; }
        internal static bool UsingSupport(this TreatmentManager care) => false;
        internal static string FreeGesture(this TreatmentManager care) => null;
        internal static void Interrupt(this TreatmentManager care) => care.Release();
        internal static void SuspendTouch(this TreatmentManager care) { }
        internal static bool TryLid(this TreatmentManager care, int side, Transform hand, bool grip, bool down) => false;
        internal static void CancelSurvey(this TreatmentManager care, int index) { }
        internal static void InterruptGrip(this TreatmentManager care, int index) { }
    }

    public partial class PracticeRoom
    {
        public bool CaseOpen=>EmergencyActive;
        internal bool DesktopRecordOpen=>false;
        public RoomTalk Talk;
        public void HoldForFocus(){Paused=true;}
        // The room fixtures have no instructor in the interaction lane.
        internal bool AskRookInView(Transform eye, out string hint) { hint=""; return false; }
        internal void AskRook() => throw new System.InvalidOperationException("Unexpected instructor input");
    }
    public class RoomTalk : Component
    {
        public bool ControlsOpen;
        internal bool OwnsInput => ControlsOpen;
        public SpatialButton face;
        public void Reposition() {}
        public void CancelInput() { ControlsOpen=false; }
        public void HideCursor(int index) {}
        public SpatialButton AimMenu(int index,Transform hand,out Vector3 end)
        { end=hand.position+hand.forward; return face; }
    }

    // Hardware origin/calibration is exercised with its own camera and input-provider fixtures.
    internal sealed class WristDisplay
    {
        internal void Release() {}
        internal int Sample(ControllerHands gloves,ControllerLayout layout,Transform head,PracticeRoom room,bool available,float dt)=>0;
    }
    internal sealed class ControllerAim
    {
        public void Reset() { }
        public Transform Resolve(int index,Transform grip,Vector3 offset,bool busy)=>grip;
    }

    internal sealed class HeadTracking
    {
        public Vector3 Offset=>default;
        public void Restore(Transform head,CharacterController cc) { }
        public bool Follow(Transform head,CharacterController cc,float height,out bool changed)
        { changed=false; return true; }
    }

    internal sealed class LandingCursor
    {
        internal LandingCursor(PracticeRoom room,Camera head,CharacterController body) { }
        internal static int previews, releases, occluded;
        internal bool Show(Transform hand,LineRenderer pointer,bool release)
        {
            if (!PracticeSession.Get().landingPreview) occluded++;
            if (release) releases++;
            else previews++;
            return release;
        }
        internal void Dispose() { }
        internal void Cancel() { }
    }

    internal sealed class ControllerHands
    {
        public static int lostIndex = -1;
        public bool HasTracking(int index) => index != lostIndex;
        public bool Track(int index, InputDevice device, Transform hand, bool grip, bool trigger,Vector3 offset=default)
        {
            bool tracked = HasTracking(index);
            hand.gameObject.SetActive(tracked);
            return tracked;
        }
        public void Hide(int index, Transform grip) { if (grip) grip.gameObject.SetActive(false); }
        public void Pose(int index, InputDevice device, TreatmentTool held, bool grip, bool trigger,
                         bool pointing, string gesture = null) { }
    }
}
