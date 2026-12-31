using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    // Isolates the selected patient during care. Training shows a timing/aim
    // overlay. Certification isolates without hints. VR never steals the headset camera.
    [DisallowMultipleComponent, DefaultExecutionOrder(720)]
    public sealed class CareStage : MonoBehaviour
    {
        PracticeRoom room;
        PracticeSession session;
        readonly List<GameObject> hidden = new List<GameObject>(24);
        readonly List<VenuePresence> dimmed = new List<VenuePresence>(2);
        readonly List<GameObject> glows = new List<GameObject>(8);
        bool isolating, cinematic;
        float cineAge, clock, lastProgress, flash;
        Transform view;
        Vector3 restLocal;
        Quaternion restRot;
        Canvas board;
        Text title, prompt, meter, lesson, cue;
        Image fill, window, needle, card;
        int streak;
        string banner = "";
        float bannerUntil;
        Light focus;
        MaterialPropertyBlock glowBlock;
        Material glowMat;
        string glowAction = "";
        internal bool Isolating => isolating;
        internal static bool OwnsDesktopView { get; private set; }

        void Awake()
        {
            room = GetComponent<PracticeRoom>();
            session = PracticeSession.Get();
        }

        void OnEnable()
        {
            if (!room) room = GetComponent<PracticeRoom>();
            if (room) room.ActionCommitted += OnCommitted;
        }

        void OnDisable()
        {
            if (room) room.ActionCommitted -= OnCommitted;
            RestoreCrowd();
            ClearGlows();
            EndCinematic();
            if (focus) focus.enabled = false;
            if (board) board.enabled = false;
        }

        void OnCommitted(string action, bool correct)
        {
            if (!session || session.certification) return;
            if (correct) streak++;
            else streak = 0;
            banner = correct ? "Step complete" : "Check the last step";
            bannerUntil = Time.unscaledTime + 1.5f;
        }

        void LateUpdate()
        {
            if (!room || !session) return;
            bool isolate = CareFocus.Isolate(room.EmergencyActive, room.CaseOpen, room.Suspended,
                room.SelectingPatient, room.SelectingCondition,
                room.encounter != null ? room.encounter.SelectedPatient : -1);
            if (isolate && !isolating) BeginIsolate();
            if (!isolate && isolating) EndIsolate();
            isolating = isolate;
            if (cinematic) StepCinematic();
            StepFocus();
            bool training = CareFocus.ShowMinigame(session.certification, isolating);
            StepGlows(training && !session.loading && !session.Presenting);
            bool show = training &&
                !session.loading && !session.Presenting && !(room.Talk && room.Talk.ControlsOpen);
            DrawBoard(show);
        }

        void BeginIsolate()
        {
            hidden.Clear();
            Hide(FindObjectsByType<AmbientCrowd>(FindObjectsInactive.Exclude));
            dimmed.Clear();
            foreach (var presence in FindObjectsByType<VenuePresence>(FindObjectsInactive.Exclude))
            {
                presence.Conceal(true);
                dimmed.Add(presence);
            }
            var chosen = Chosen();
            Transform keep = chosen ? chosen.transform : null;
            foreach (var person in FindObjectsByType<CrowdBystander>(FindObjectsInactive.Exclude))
            {
                if (!person) continue;
                if (keep && (person.transform == keep || person.transform.IsChildOf(keep) || keep.IsChildOf(person.transform)))
                    continue;
                Stash(person.gameObject);
            }
            if (room.patients != null)
            {
                int id = room.encounter != null ? room.encounter.SelectedPatient : 0;
                for (int i = 0; i < room.patients.Length; i++)
                {
                    var patient = room.patients[i];
                    if (!patient || i == id) continue;
                    Stash(patient.gameObject);
                }
            }
            EnsureFocus();
            if (!VRInteractionManager.Active) StartCinematic();
        }

        void EndIsolate()
        {
            RestoreCrowd();
            ClearGlows();
            if (focus) focus.enabled = false;
            EndCinematic();
        }

        PracticePatient Chosen()
        {
            if (room.patients == null || room.patients.Length == 0) return null;
            int id = room.encounter != null ? room.encounter.SelectedPatient : 0;
            if ((uint)id >= (uint)room.patients.Length) id = 0;
            return room.patients[id] ? room.patients[id] : room.patients[0];
        }

        void EnsureFocus()
        {
            if (!focus)
            {
                var go = new GameObject("PULSE care fill");
                go.transform.SetParent(transform, false);
                focus = go.AddComponent<Light>();
                focus.type = LightType.Point;
                focus.range = 3.4f;
                focus.intensity = 1.15f;
                focus.color = new Color(1f, .90f, .78f);
                focus.shadows = LightShadows.None;
            }
            focus.enabled = true;
        }

        void StepFocus()
        {
            if (!focus || !focus.enabled) return;
            var patient = Chosen();
            if (!patient) return;
            focus.transform.position = patient.transform.position + Vector3.up * 1.45f + Vector3.forward * .35f;
            bool reduced = session && session.reducedMotion;
            focus.intensity = reduced ? 1.05f : 1.05f + .12f * Mathf.Sin(Time.unscaledTime * 2.1f);
        }

        void StepGlows(bool on)
        {
            if (!on)
            {
                ClearGlows();
                return;
            }
            string action = room.encounter != null ? room.encounter.NextAction : "";
            if (action != glowAction)
            {
                ClearGlows();
                glowAction = action;
                if (action.Length == 0) return;
                foreach (var target in FindObjectsByType<TreatmentTarget>(FindObjectsInactive.Exclude))
                {
                    if (!target || !target.Accepts(action)) continue;
                    glows.Add(MakeGlow(target.transform));
                }
            }
            float pulse = session && session.reducedMotion ? .55f : .45f + .25f * Mathf.Sin(Time.unscaledTime * 3.4f);
            var tint = new Color(.35f, .95f, .86f, pulse);
            for (int i = 0; i < glows.Count; i++)
            {
                var glow = glows[i];
                if (!glow) continue;
                var renderer = glow.GetComponent<Renderer>();
                if (renderer)
                {
                    glowBlock ??= new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(glowBlock);
                    glowBlock.SetColor("_Color", tint);
                    renderer.SetPropertyBlock(glowBlock);
                }
                if (!(session && session.reducedMotion))
                    glow.transform.Rotate(0f, 28f * Time.unscaledDeltaTime, 0f, Space.World);
            }
        }

        GameObject MakeGlow(Transform target)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "PULSE care glow";
            ring.transform.SetParent(target, false);
            ring.transform.localPosition = Vector3.up * .04f;
            ring.transform.localScale = new Vector3(.28f, .008f, .28f);
            var collider = ring.GetComponent<Collider>();
            if (collider) { collider.enabled = false; Destroy(collider); }
            var renderer = ring.GetComponent<Renderer>();
            if (!glowMat)
            {
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
                glowMat = new Material(shader) { hideFlags = HideFlags.DontSave, color = new Color(.35f, .95f, .86f, .55f) };
            }
            renderer.sharedMaterial = glowMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ring;
        }

        void ClearGlows()
        {
            for (int i = 0; i < glows.Count; i++)
                if (glows[i]) Destroy(glows[i]);
            glows.Clear();
            glowAction = "";
        }

        void Hide(AmbientCrowd[] crowds)
        {
            if (crowds == null) return;
            foreach (var crowd in crowds)
                if (crowd) Stash(crowd.gameObject);
        }

        void Stash(GameObject go)
        {
            if (!go || !go.activeSelf) return;
            go.SetActive(false);
            hidden.Add(go);
        }

        void RestoreCrowd()
        {
            for (int i = 0; i < hidden.Count; i++)
                if (hidden[i]) hidden[i].SetActive(true);
            hidden.Clear();
            for (int i = 0; i < dimmed.Count; i++)
                if (dimmed[i]) dimmed[i].Conceal(false);
            dimmed.Clear();
        }

        void StartCinematic()
        {
            var player = FindAnyObjectByType<PracticePlayer>();
            view = player && player.view ? player.view.transform : Camera.main ? Camera.main.transform : null;
            if (!view || !Chosen()) return;
            restLocal = view.localPosition;
            restRot = view.localRotation;
            cineAge = 0f;
            cinematic = true;
            OwnsDesktopView = true;
        }

        void StepCinematic()
        {
            cineAge += Time.unscaledDeltaTime;
            var chosen = Chosen();
            if (!view || !chosen || cineAge >= 1.7f)
            {
                EndCinematic();
                return;
            }
            var patient = chosen.transform;
            Vector3 back = view.parent ? view.parent.TransformPoint(restLocal + new Vector3(.35f, .55f, -1.55f))
                : patient.position + new Vector3(.4f, 1.7f, -1.8f);
            float t = cineAge < .55f ? cineAge / .55f : cineAge < 1.15f ? 1f : 1f - (cineAge - 1.15f) / .55f;
            t = Mathf.Clamp01(t);
            t = t * t * (3f - 2f * t);
            Vector3 home = view.parent ? view.parent.TransformPoint(restLocal) : view.position;
            view.position = Vector3.Lerp(home, back, t);
            Quaternion look = Quaternion.LookRotation((patient.position + Vector3.up * 1.15f) - view.position, Vector3.up);
            Quaternion homeRot = view.parent ? view.parent.rotation * restRot : restRot;
            view.rotation = Quaternion.Slerp(homeRot, look, t);
        }

        void EndCinematic()
        {
            if (view && cinematic)
            {
                view.localPosition = restLocal;
                view.localRotation = restRot;
            }
            cinematic = false;
            OwnsDesktopView = false;
            view = null;
        }

        void DrawBoard(bool show)
        {
            if (!show)
            {
                if (board) board.enabled = false;
                return;
            }
            EnsureBoard();
            clock += Time.unscaledDeltaTime;
            string action = room.encounter != null ? room.encounter.NextAction : "";
            string kind = CareFocus.Kind(action);
            if (kind.Length == 0) kind = "survey";
            bool flashing = Time.unscaledTime < bannerUntil && banner.Length > 0;
            title.text = flashing ? banner : CareFocus.Title(kind);
            prompt.text = CareFocus.Prompt(kind, action);
            if (lesson) lesson.text = CareFocus.Lesson(kind, action);
            var care = room.GetComponent<TreatmentManager>();
            float progress = care ? Mathf.Clamp01(care.progress) : 0f;
            bool acting = care && (care.Checking || progress > 0f);
            if (progress > lastProgress + .02f) flash = 1f;
            lastProgress = progress;
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 2.4f);
            meter.text = streak > 1 ? "Clean  " + streak : Mathf.RoundToInt(progress * 100f) + "%";
            fill.fillAmount = progress;
            float marker = CareFocus.Marker(clock, kind);
            bool good = CareFocus.InWindow(marker, kind);
            if (cue) cue.text = CareFocus.Cue(progress, good, acting);
            needle.color = good ? new Color(.45f, .96f, .83f) : new Color(.95f, .78f, .42f);
            if (window) window.color = good
                ? new Color(.22f, .78f, .64f, .55f + .35f * flash + (session.reducedMotion ? 0f : .12f * Mathf.Sin(clock * 8f)))
                : new Color(.18f, .55f, .46f, .72f);
            if (card) card.color = Color.Lerp(new Color(.03f, .07f, .09f, .94f), new Color(.06f, .18f, .16f, .96f), flash);
            var needleRect = needle.rectTransform;
            needleRect.anchorMin = needleRect.anchorMax = new Vector2(marker, .5f);
            float half = CareFocus.Window(kind);
            window.rectTransform.anchorMin = new Vector2(.5f - half, .18f);
            window.rectTransform.anchorMax = new Vector2(.5f + half, .82f);
            if (VRInteractionManager.Active && Camera.main)
            {
                var head = Camera.main.transform;
                board.transform.SetPositionAndRotation(
                    head.position + head.forward * 1.15f + head.right * -.42f + head.up * -.28f,
                    head.rotation);
            }
        }

        void EnsureBoard()
        {
            if (board) { board.enabled = true; return; }
            var root = new GameObject("Care focus board", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            board = root.GetComponent<Canvas>();
            var scaler = root.GetComponent<CanvasScaler>();
            if (VRInteractionManager.Active)
            {
                board.renderMode = RenderMode.WorldSpace;
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = new Vector2(760, 248);
                rect.localScale = Vector3.one * .00115f;
            }
            else
            {
                board.renderMode = RenderMode.ScreenSpaceOverlay;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
            }
            board.sortingOrder = 18;
            var plate = Panel(root.transform, "Card", new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                VRInteractionManager.Active ? new Vector2(0, 124) : new Vector2(0, 138), new Vector2(720, 208),
                new Color(.03f, .07f, .09f, .94f));
            card = plate.GetComponent<Image>();
            title = Label(plate, "Title", new Vector2(24, -16), new Vector2(480, 36), 26, true, new Color(.45f, .96f, .83f));
            prompt = Label(plate, "Prompt", new Vector2(24, -52), new Vector2(672, 40), 20, false, Color.white);
            lesson = Label(plate, "Lesson", new Vector2(24, -92), new Vector2(672, 36), 17, false, new Color(.72f, .86f, .84f));
            cue = Label(plate, "Cue", new Vector2(24, -128), new Vector2(672, 28), 16, true, new Color(.95f, .78f, .42f));
            meter = Label(plate, "Meter", new Vector2(520, -16), new Vector2(176, 36), 22, true, Color.white);
            meter.alignment = TextAnchor.MiddleRight;
            var track = Panel(plate, "Track", new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 18), new Vector2(672, 28),
                new Color(.08f, .16f, .18f, 1f));
            window = Panel(track, "Window", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero,
                new Color(.18f, .55f, .46f, .85f)).GetComponent<Image>();
            fill = Panel(track, "Fill", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, Vector2.zero,
                new Color(.31f, .82f, .78f, .55f)).GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            needle = Panel(track, "Needle", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 34),
                new Color(.95f, .78f, .42f)).GetComponent<Image>();
        }

        static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(min.x == max.x ? min.x : .5f, min.y == max.y ? min.y : .5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            if (min != max)
            {
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            go.GetComponent<Image>().color = color;
            go.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        static Text Label(Transform parent, string name, Vector2 pos, Vector2 size, int font, bool bold, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = font;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
