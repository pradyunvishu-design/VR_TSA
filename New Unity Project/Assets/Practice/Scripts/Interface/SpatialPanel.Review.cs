using UnityEngine;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        ReviewBoard review;
        Transform studio, monitor;
        bool studioPlaced, usingHeadset, desktopLens;
        Camera reportCamera;
        float savedFov;
        string savedNotice = "";
        internal bool HasReviewStudio => studio && monitor;
        internal bool DesktopReport => session && session.dashboard && !session.loading && !room.Paused &&
            stage == PanelMode.Review && overlay && overlay.isActiveAndEnabled && !VRInteractionManager.Active;

        // Called by the outer training scene before it loads any gallery furniture.
        internal bool PrepareReviewStudio()
        {
            if (HasReviewStudio) return true;
            studio = ReviewStudio.Create(transform);
            if (!studio) return false;
            monitor = studio.Find(ReviewStudio.Screen);
            if (monitor) return true;
            studio.gameObject.SetActive(false);
            Destroy(studio.gameObject);
            return false;
        }

        void PositionReview(Transform head, Vector3 horizontal)
        {
            bool xr = VRInteractionManager.Active;
            Vector3 forward = horizontal.sqrMagnitude > .001f ? horizontal.normalized : Vector3.forward;
            var facing = Quaternion.LookRotation(forward);
            if (HasReviewStudio)
            {
                if (!studioPlaced)
                {
                    // Build the room around the arrival pose once. Never counter-rotate a tracked view.
                    var player = head.GetComponentInParent<PracticePlayer>();
                    float floor = player ? player.transform.position.y : head.position.y - 1.65f;
                    studio.SetPositionAndRotation(new Vector3(head.position.x, floor, head.position.z), facing);
                    studioPlaced = true;
                }
                float center = Mathf.Clamp(head.position.y - studio.position.y - .04f, ReviewStudio.MinCenter, ReviewStudio.MaxCenter);
                monitor.localPosition = new Vector3(0, center, ReviewStudio.SurfaceZ);
                var panel = monitor.position - monitor.forward * ReviewStudio.CanvasGap;
                var offset = panel - head.position;
                // B/Y recall remains possible when turned away from the fixed display.
                if (!xr || (Vector3.Dot(forward, offset.normalized) > .91f && offset.sqrMagnitude > 1 &&
                    offset.sqrMagnitude < 4.9f))
                {
                    content.SetPositionAndRotation(panel, monitor.rotation);
                    return;
                }
            }
            content.SetPositionAndRotation(head.position + forward * (ReviewStudio.SurfaceZ - ReviewStudio.CanvasGap)
                - Vector3.up * .04f, facing);
        }

        static Color Swatch(BoardInk value) => value switch
        {
            BoardInk.Muted => Dim,
            BoardInk.Accent => Mint,
            BoardInk.Attention => Brass,
            BoardInk.Background => Ink,
            BoardInk.Plane => Deep,
            BoardInk.Button => Sea,
            BoardInk.Fine => Hairline,
            _ => Paper
        };

        void BuildReview()
        {
            review ??= new ReviewBoard(session.VisibleResults, session.certification, session.Presenting);
            string notice = session.Guest ? "Guest results end when you leave." : string.IsNullOrEmpty(session.exportStatus) ? "" :
                session.exportStatus.StartsWith("Export failed", System.StringComparison.Ordinal) ?
                "Report unavailable. Try saving again." : "Report saved on this device.";
            review.Compose(notice);
            ClearDesktopButtons();
            card = new PulseSurface(content, "Results", Vector3.zero, .001f, ReviewBoard.Width, ReviewBoard.Height);
            card.Frame(2.5f, Color.Lerp(Hairline, Mint, .48f));
            foreach (var item in review.items)
            {
                switch (item.face)
                {
                    case BoardFace.Block:
                        card.Strip(item.name, item.x, item.y, item.w, item.h, Swatch(item.ink));
                        break;
                    case BoardFace.Brand:
                        card.Picture(item.name, item.x, item.y, item.w, item.h, pulseWordmark);
                        break;
                    case BoardFace.Action:
                        if (session.Guest && item.command==BoardTap.Save) break;
                        string caption = item.command == BoardTap.Save && savedNotice.Length > 0 ? savedNotice : item.value;
                        var hit = Select(item.name, caption, item.x, item.y, item.w, item.h, () =>
                            HandleReview(item.command, item.index), out var text, item.Primary);
                        text.resizeTextMaxSize = text.fontSize = item.size;
                        desktopActions.Add(hit);
                        break;
                    default:
                        Fit(item.name, item.value, item.x, item.y, item.w, item.h, item.size, Swatch(item.ink), item.bold,
                            item.face == BoardFace.Right ? TextAnchor.MiddleRight :
                            item.face == BoardFace.Center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
                        break;
                }
            }
            overlay = FocusSurface.Mount(card, true);
            usingHeadset = VRInteractionManager.Active;
        }

        void HandleReview(BoardTap command, int target = 0)
        {
            if (session.loading || !session.dashboard || stage != PanelMode.Review || room.Paused) return;
            if (command == BoardTap.Exit) { session.BackToHub(); return; }
            if (command == BoardTap.Save)
            {
                if (session.Guest) return;
                session.Export();
                savedNotice = session.testMode ? "Test mode" : session.exportStatus.StartsWith("Export failed",
                    System.StringComparison.Ordinal) ? "Save failed" : "Saved locally";
            }
            else
            {
                if (!review.Navigate(command, target)) return;
                savedNotice = "";
            }
            Build();
        }

        void RefreshReview()
        {
            if (usingHeadset == VRInteractionManager.Active) return;
            usingHeadset = VRInteractionManager.Active;
            ClearHover();
            if (overlay) { overlay.Hide(0); overlay.Hide(1); }
            Recenter();
        }

        void RestoreLens()
        {
            if (desktopLens && reportCamera) reportCamera.fieldOfView = savedFov;
            desktopLens = false;
        }

        void FrameDesktop(Camera eye)
        {
            if (eye.stereoEnabled) { RestoreLens(); return; }
            if (!desktopLens || eye != reportCamera)
            {
                RestoreLens();
                reportCamera = eye;
                desktopLens = true;
                savedFov = eye.fieldOfView;
            }
            // Fit the full width even in a narrow Editor Game window. No headset FOV edits.
            float distance = ReviewStudio.SurfaceZ - ReviewStudio.CanvasGap;
            float halfHeight = Mathf.Max(.712f, 1.084f / Mathf.Max(.15f, eye.aspect));
            float fov = Mathf.Atan(halfHeight / distance) * (2f * Mathf.Rad2Deg);
            if (Mathf.Abs(eye.fieldOfView - fov) > .01f) eye.fieldOfView = fov;
        }
    }
}
