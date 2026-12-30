using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        // Desk and headset share the exact same board, buttons and hit planes.
        readonly List<SpatialButton> desktopActions = new List<SpatialButton>(11);
        int tab = -1;
        Vector3 lastPoint;
        bool keyboard, neutral;
        SpatialButton desktopHover;

        void ClearHover()
        {
            if (desktopHover) desktopHover.SetHover(0, false);
            desktopHover = null;
            keyboard = neutral = false;
            tab = -1;
        }

        void ClearDesktopButtons()
        {
            ClearHover();
            desktopActions.Clear();
        }

        void OnDisable()
        {
            ClearHover();
            RestoreLens();
        }

        void UpdateReviewInput()
        {
            if (!DesktopReport)
            {
                if (desktopHover) ClearHover();
                RestoreLens();
                return;
            }
            var eye = Camera.main;
            if (!eye) return;
            FrameDesktop(eye);
            if (session.testMode || session.Presenting || !Application.isFocused)
            {
                ClearHover();
                return;
            }
            var pointer = PracticeInput.Pointer;
            var click = PracticeInput.MouseDown(0);
            if ((lastPoint-pointer).sqrMagnitude > 1 || click) keyboard = false;
            lastPoint = pointer;
            if (!neutral)
            {
                neutral = !PracticeInput.MouseHeld(0) && !PracticeInput.Held(KeyCode.Return) &&
                    !PracticeInput.Held(KeyCode.Space);
                return;
            }

            for (int i = 0; i < review.CaseCount; i++)
                if (PracticeInput.Down(KeyCode.Alpha1 + i))
                {
                    HandleReview(BoardTap.Case, i + 1);
                    return;
                }
            if (PracticeInput.Down(KeyCode.Backspace))
            {
                HandleReview(BoardTap.Case, review.InLog ? review.CurrentCase : 0);
                return;
            }

            int direction = PracticeInput.Down(KeyCode.UpArrow) || PracticeInput.Down(KeyCode.LeftArrow) ? -1 :
                PracticeInput.Down(KeyCode.Tab) ? (PracticeInput.Held(KeyCode.LeftShift) ||
                    PracticeInput.Held(KeyCode.RightShift) ? -1 : 1) :
                PracticeInput.Down(KeyCode.DownArrow) || PracticeInput.Down(KeyCode.RightArrow) ? 1 : 0;
            if (direction != 0 && desktopActions.Count > 0)
            {
                if (!keyboard) tab = -1;
                tab = tab < 0 ? (direction < 0 ? desktopActions.Count - 1 : 0) :
                    (tab + desktopActions.Count + direction) % desktopActions.Count;
                keyboard = true;
            }
            var face = keyboard ? desktopActions[tab] :
                overlay.Point(0, eye.ScreenPointToRay(pointer), out _);
            overlay.Hide(0);
            overlay.Hide(1);
            if (desktopHover != face)
            {
                if (desktopHover) desktopHover.SetHover(0, false);
                desktopHover = face;
                if (face) face.SetHover(0, true);
            }
            if (face && (click || keyboard && (PracticeInput.Down(KeyCode.Return) ||
                PracticeInput.Down(KeyCode.Space)))) face.Invoke();
        }
    }
}
