using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    // The same caption and portrait are presented on the monitor and in stereo.
    public partial class RookInstructor : MonoBehaviour
    {
        const int FramesPerGesture = 8;
        const int AtlasRows = 4;
        const int FramePixels = 128;
        const float FramesPerSecond = 8;

        PracticeRoom room;
        PracticeSession session;
        Canvas canvas;
        CanvasScaler scaler;
        CanvasGroup group;
        RectTransform card;
        Text caption, title;
        RawImage portrait;
        bool animatedPortrait;
        int displayedFrame = -1;
        float duration, elapsed;
        bool spatial, reposition;

        void Awake()
        {
            room = GetComponent<PracticeRoom>();
            session = PracticeSession.Get();
            var root = new GameObject("ROOK instructor display", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            // Match the centred desktop HUD at both tall and ultrawide aspects.
            // The world-space card disables this scaler.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            card = Element("Guidance", root.transform, 0, 0, 760, 134);
            var background = card.gameObject.AddComponent<Image>();
            background.color = PulseSurface.Ink;
            background.raycastTarget = false;
            portrait = Element("Heart robot", card, 8, 5, 124, 124).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget = false;
            var atlas = Resources.Load<Texture2D>("RookAnimation");
            animatedPortrait = atlas && atlas.width == FramePixels * FramesPerGesture && atlas.height == FramePixels * AtlasRows;
            portrait.texture = animatedPortrait ? atlas : Resources.Load<Texture2D>("RookInstructor");
            UpdatePortrait();
            title = Label("Instructor", 98, 19, 26);
            title.color = PulseSurface.Mint;
            title.fontStyle = FontStyle.Bold;
            title.text = "ROOK";
            caption = Label("Instruction", 9, 22, 84);
            canvas.sortingOrder = 20;
            Configure(VRInteractionManager.Active);
            canvas.enabled = false;
            Mount();
        }

        static RectTransform Element(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        Text Label(string name, float y, int size, float height)
        {
            var text = Element(name, card, 142, y, 603, height).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = PulseSurface.Paper;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = size;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
        }

        public void Present(string message, RookGesture cue=RookGesture.Explain)
        {
            if (session.certification || string.IsNullOrWhiteSpace(message)) return;
            caption.text = message.StartsWith("ROOK: ") ? message.Substring(6) : message;
            TrackCheckCue(cue);
            title.text = cue switch
            {
                RookGesture.Correct => "ROOK   ·   Try again",
                RookGesture.Celebrate => "ROOK   ·   Well done",
                RookGesture.Attend => "ROOK   ·   Observe",
                _ => "ROOK   ·   Training"
            };
            Respond(cue);
            elapsed = 0;
            duration = Mathf.Clamp(3f + caption.text.Length / 13f, 6, 30);
            reposition = true;
        }

        // Rebind the check part of a confirmation, correction or replay when
        // the control changes. Unrelated advice (e.g. guard inspection) wins.
        TreatmentManager checkOwner;
        string checkStep, checkTool, checkSuffix;
        RookGesture checkGesture;
        bool checkInVR;

        void TrackCheckCue(RookGesture gesture)
        {
            checkOwner = null;
            if (!room || room.encounter?.SelectedPatient != 0 ||
                room.encounter.NextAction is not ("safety" or "monitor")) return;
            string suffix = room.ContactInstruction;
            if (suffix.Length == 0 || !caption.text.EndsWith(suffix, System.StringComparison.Ordinal)) return;
            checkOwner = room.GetComponent<TreatmentManager>();
            if (!checkOwner) return;
            checkStep = room.encounter.NextAction;
            checkTool = checkOwner.held ? checkOwner.held.actionId : null;
            checkInVR = VRInteractionManager.Active;
            checkSuffix = suffix;
            checkGesture = gesture;
        }

        void RefreshCheckCue()
        {
            if (!checkOwner || room.Suspended) return;
            if (session.certification || !room.EmergencyActive || room.encounter?.NextAction != checkStep ||
                room.encounter.SelectedPatient != 0 || room.RevisingPriority || room.RevisingDiagnosis)
            {
                checkOwner = null;
                return;
            }
            string tool = checkOwner.held ? checkOwner.held.actionId : null;
            if (tool == checkTool && checkInVR == VRInteractionManager.Active) return;
            checkTool = tool;
            checkInVR = VRInteractionManager.Active;
            string next = room.ContactInstruction;
            if (next == checkSuffix) return;
            if (room.feedback?.EndsWith(checkSuffix, System.StringComparison.Ordinal) == true)
                room.feedback = room.feedback.Substring(0, room.feedback.Length - checkSuffix.Length) + next;
            Present(caption.text.Substring(0, caption.text.Length - checkSuffix.Length) + next, checkGesture);
        }

        void Configure(bool useSpatial)
        {
            spatial = useSpatial;
            canvas.renderMode = spatial ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            scaler.enabled = !spatial;
            var root = (RectTransform)canvas.transform;
            if (spatial)
            {
                root.pivot = Vector2.zero;
                root.sizeDelta = card.sizeDelta;
                root.localScale = Vector3.one * .00142f;
            }
            card.anchoredPosition = spatial ? Vector2.zero : new Vector2(28, 100);
            reposition = true;
        }

        internal bool Covers(Vector3 from,Vector3 point) => canvas && canvas.isActiveAndEnabled && spatial &&
            FocusSurface.Between(card,from,point);
        internal RectTransform CaptionObstacle => canvas && canvas.isActiveAndEnabled && spatial ? card : null;

        void LateUpdate()
        {
            if (spatial != VRInteractionManager.Active) Configure(!spatial);
            RefreshCheckCue();
            bool visible = !session.certification && !session.loading && !session.dashboard && !session.landingPreview
                && (!room.Talk || !room.Talk.ControlsOpen)
                && !room.Suspended && elapsed < duration;
            canvas.enabled = visible;
            // The guide remains in the room when text expires or Talk takes
            // focus. A finished case freezes care, but leaves the debrief live.
            CompanionTick(visible);
            ShowTechnique(visible);
            if (!visible) return;
            if (spatial && reposition)
            {
                var head = Camera.main;
                if (!head) { canvas.enabled = false; return; }
                Vector3 forward = Vector3.ProjectOnPlane(head.transform.forward, Vector3.up);
                if (forward.sqrMagnitude < .0001f) forward = Vector3.forward;
                Quaternion facing = Quaternion.LookRotation(forward);
                canvas.transform.SetPositionAndRotation(head.transform.position
                    + facing * new Vector3(-.704f, .401f, 1.60f), facing);
                reposition = false;
            }
            elapsed += Time.unscaledDeltaTime;
            group.alpha = session.reducedMotion ? 1f :
                Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed / .12f, (duration - elapsed) / .24f));
            if (portrait.enabled) UpdatePortrait();
        }

        void UpdatePortrait()
        {
            // Continuous lift and settle between the authored atlas frames.
            float phase = Mathf.Clamp01(elapsed / .84f);
            float lift = session.reducedMotion ? 0f : Mathf.Sin(phase * Mathf.PI) * (1f - phase);
            portrait.rectTransform.anchoredPosition = new Vector2(8f, 5f + 7f * lift);
            if (!animatedPortrait) return;

            // Gesture once when a caption appears, then hold the looping idle expression.
            int row = !session.reducedMotion && elapsed < FramesPerGesture / FramesPerSecond ? 2 : 0;
            int column = session.reducedMotion ? 0 : Mathf.FloorToInt(elapsed * FramesPerSecond) % FramesPerGesture;
            int frame = row * FramesPerGesture + column;
            if (frame == displayedFrame) return;

            displayedFrame = frame;
            const float inset = .5f / FramePixels;
            portrait.uvRect = new Rect((column + inset) / FramesPerGesture, (AtlasRows - row - 1 + inset) / AtlasRows,
                (1 - inset * 2) / FramesPerGesture, (1 - inset * 2) / AtlasRows);
        }
    }
}
