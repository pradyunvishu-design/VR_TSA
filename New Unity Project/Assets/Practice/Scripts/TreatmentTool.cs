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
        internal bool StationGrip { get; set; }
        internal bool PersonalDevice { get; set; }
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
                if (shapes[i]) shapes[i].enabled = !Held && accessible && enabledAtRest[i];
        }

        public void Grab(Transform hand)
        {
            if (!hand || !Accessible) return;
            Prepare();
            // Save relative to the moving tray, not the place where the scene was first loaded.
            RememberHome();
            Desktop = hand.GetComponent<Camera>();
            Glove = Desktop ? null : hand.GetComponentInChildren<ResponderHand>(true);
            if (Glove && !Glove.Valid) Glove = null;
            Held = true;
            RefreshShapes();
            Transform seat = Glove && Art ? Glove.ToolAnchor : hand;
            transform.SetParent(seat, false);
            transform.SetLocalPositionAndRotation(Desktop ? new Vector3(.245f, -.165f, .46f) :
                seat == hand ? Vector3.forward * .13f : Vector3.zero, Quaternion.identity);
            if (Art)
            {
                Art.SetHeld(true);
                // Empty-hand actions animate the visible responder glove itself.
                Art.gameObject.SetActive(!(Gesture && Glove));
            }
        }

        public void Release()
        {
            if (!Held) return;
            Held = false;
            Desktop = false;
            Glove = null;
            transform.SetParent(homeParent, false);
            transform.SetLocalPositionAndRotation(homePosition, homeRotation);
            if (Art)
            {
                Art.gameObject.SetActive(true);
                Art.SetHeld(PersonalDevice);
            }
            RefreshShapes();
        }
    }
}
