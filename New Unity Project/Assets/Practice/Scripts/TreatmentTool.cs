using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentTool : MonoBehaviour
    {
        public string actionId;
        [Tooltip("Interaction duration for this game's input. The procedure can supply its own clock.")]
        public float holdSeconds = 2;
        public bool Held { get; private set; }
        public bool Desktop { get; private set; }
        // Keep the resting mesh between the centre reticle, ROOK and the task panel.
        // Both pickup and release use the same local pose. XR keeps its physical anchor.
        Camera heldEye;
        internal Vector3 DesktopRest
        {
            get
            {
                if (actionId == "shelter") return new Vector3(.116f, -.221f, .600f);
                // The tighter rehearsal lens would crop the glove at the bottom.
                float fov = heldEye ? heldEye.fieldOfView : 70f;
                float zoom = fov > 0f ? System.Math.Clamp((70f - fov) / 14f, 0f, 1f) : 0f;
                return new Vector3(.105f, -.170f + .050f * zoom, .500f);
            }
        }
        internal bool StationGrip { get; set; }
        internal bool WearableGesture { get; set; }
        internal bool PersonalDevice { get; set; }
        internal bool Fitted => fitted;
        Transform fitted;

        // The spare that came off a cart or out of a case now belongs to
        // this body. The fitted 3D device is rendered by the patient's rig.
        internal void RemainAt(Transform landmark)
        {
            if (Held && landmark && actionId=="tourniquet") fitted=landmark;
        }
        public bool Gesture => actionId is "backblows" or "thrusts" or "rub" or "loosen";
        public FieldInstrument Art { get; private set; }
        public ResponderHand Glove { get; private set; }
        public Transform Contact => Gesture && Glove ? Glove.Palm :
            Art && Art.ContactPoint ? Art.ContactPoint : transform;

        Vector3 homePosition;
        Quaternion homeRotation;
        Transform homeParent;
        Collider[] shapes;
        bool[] enabledAtRest;
        bool attempted;
        bool accessible = true;
        public bool Accessible => accessible && !Held && gameObject.activeInHierarchy;

        void Awake()
        {
            RememberHome();
            shapes = GetComponentsInChildren<Collider>(true);
            enabledAtRest = new bool[shapes.Length];
            for (int i = 0; i < shapes.Length; ++i) enabledAtRest[i] = shapes[i].enabled;
        }

        void Start() => Prepare();

        public void Prepare()
        {
            if (StationGrip || attempted || string.IsNullOrEmpty(actionId)) return;
            attempted = true;
            if (actionId == "epinephrine") holdSeconds = 3f;
            if (actionId == "monitor") name = "Observation card";
            Art = FieldInstrument.Mount(this);
        }

        void RememberHome()
        {
            homeParent = transform.parent;
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
        }

        public void SetAccessible(bool value)
        {
            accessible = value;
            RefreshShapes();
        }

        void RefreshShapes()
        {
            for (int i = 0; i < shapes.Length; ++i)
                if (shapes[i]) shapes[i].enabled = !Fitted && !Held && accessible && enabledAtRest[i];
        }

        public void Grab(Transform hand)
        {
            if (!hand || !Accessible) return;
            Prepare();
            // Save relative to the moving tray, not the place where the scene was first loaded.
            RememberHome();
            heldEye = hand.GetComponent<Camera>();
            Desktop = heldEye;
            Glove = Desktop ? null : hand.GetComponentInChildren<ResponderHand>(true);
            if (Glove && !Glove.Valid) Glove = null;
            Held = true;
            RefreshShapes();
            Transform seat = Glove && Art ? Glove.ToolAnchor : hand;
            transform.SetParent(seat, false);
            transform.SetLocalPositionAndRotation(Desktop ? DesktopRest :
                seat == hand ? Vector3.forward * .13f : Vector3.zero, Quaternion.identity);
            if (Art)
            {
                Art.SetHeld(true);
                // Empty-hand actions animate the visible responder glove itself.
                Art.gameObject.SetActive(!Fitted && !(Gesture && Glove));
            }
        }

        public void Release()
        {
            if (!Held) return;
            Held = false;
            Desktop = false;
            heldEye = null;
            Glove = null;
            if (fitted)
            {
                transform.SetParent(fitted,false);
                transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            }
            else
            {
                transform.SetParent(homeParent, false);
                transform.SetLocalPositionAndRotation(homePosition, homeRotation);
            }
            if (Art)
            {
                Art.gameObject.SetActive(!Fitted);
                Art.SetHeld(PersonalDevice);
            }
            RefreshShapes();
        }
    }
}
