using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace First180.Practice.Editor
{
    // Called in a real room, before the existing complete treatment run.
    static class FocusedCareVerification
    {
        internal static IEnumerator Exercise(PracticeRoom room, TreatmentManager care, Action<bool,string> check)
        {
            var focus = room.GetComponent<FocusedCare>();
            var eye = Camera.main.transform;
            var position = eye.position;
            var facing = eye.rotation;
            int step = room.encounter.Step, errors = room.encounter.Mistakes;
            check(focus && focus.Ready && !care.held, "Focused care is available at the chosen patient");
            focus.Enter();
            yield return null;
            check(focus.Active && !focus.CanTake(-1) && !focus.CanTake(FocusedCare.SlotCount),
                "Focus rejects invalid slots");
            if (room.Assessment)
            {
                check(!Enumerable.Range(0, FocusedCare.SlotCount).Any(focus.CanTake),
                    "Certification starts with no remote shelf or closed kit access");
                check(!focus.Browsing && focus.DisplaySlot(0) == -1 && !focus.Browse(1),
                    "No equipment overlay or selection while waiting for supplies");
                // Pick up an actual glove pack from the shelf and physically carry it back.
                var gloves = Object.FindObjectsByType<TreatmentTool>().First(t => t.actionId == "safety" && t.Accessible);
                eye.position = gloves.transform.position + Vector3.back * .5f;
                care.Grab(gloves, eye);
                eye.SetPositionAndRotation(position, facing);
                yield return null;
                check(care.held == gloves && !focus.CanTake(0), "Carrying cannot duplicate a pair of gloves");
                care.Release();
                yield return null;
                check(!gloves.Accessible && focus.CanTake(0) && !focus.CanTake(1),
                    "Only the collected item transfers from the shelf to the tray");
                check(focus.Browsing && focus.DisplaySlot(0) == 0 && focus.DisplaySlot(-1) == -1 &&
                    focus.DisplaySlot(1) == -1, "First delivery opens a single preview without duplicate neighbours");
                check(focus.Take(0, eye) && care.held == gloves, "Tray returns the same physical item");
            }
            else
            {
                check(focus.CanTake(0) && focus.CanTake(3),
                    "Training offers immediate access to shared gloves and observation card");
                int first = focus.DisplaySlot(0), next = focus.DisplaySlot(1);
                check(focus.Browsing && first == 0 && next > 0 && focus.Browse(1) &&
                    focus.DisplaySlot(0) == next && !care.held, "Browsing changes preview without picking anything up");
                int count = Enumerable.Range(0, FocusedCare.SlotCount).Count(focus.CanTake);
                for (int i = 1; i < count; i++) focus.Browse(1);
                check(focus.DisplaySlot(0) == first && focus.Browse(-1) && focus.Browse(1) &&
                    focus.DisplaySlot(0) == first, "Browse wraps in either direction over actual inventory");
                check(focus.Take(0, eye) && care.held && care.held.actionId == "safety",
                    "Desktop tray takes the room's actual glove pack");
            }

            check(!focus.Browsing && !focus.Browse(1), "A held tool folds the carousel and blocks switching");
            check(!focus.Take(0, eye) && !focus.Take(3, eye), "Two presses cannot duplicate or swap a held tool");
            care.Release();
            yield return null;
            check(!focus.Browsing && focus.Browse(1) && focus.DisplaySlot(0) == 0,
                "Releasing keeps the panel folded until the next deliberate scroll");
            PracticeSpatialQa.CheckCarousel(room,care,check);
            yield return null;
            var rig = Object.FindAnyObjectByType<VRInteractionManager>();
            check(rig && focus.Take(0, rig.rightHand) && care.held && !care.held.Desktop,
                "Simulated right controller can pick up the same tray tool");
            care.Release();
            yield return null;
            if (room.scenarioId == 0 && !room.Assessment)
            {
                var people = Object.FindObjectsByType<CrowdBystander>();
                float until = Time.realtimeSinceStartup + 2f;
                CrowdBystander hidden = null;
                while (!hidden && Time.realtimeSinceStartup < until)
                {
                    yield return null;
                    hidden = people.FirstOrDefault(p => p && p.Cast && p.Cast.CloseView &&
                        p.Cast.CloseView.forceRenderingOff && !p.GetComponent<CapsuleCollider>().enabled);
                }
                check(hidden && hidden.gameObject.activeInHierarchy, "A faded spectator loses hit area but keeps routine");
                focus.StepBack();
                focus.enabled = false;
                check(hidden && hidden.GetComponent<CapsuleCollider>().enabled && !hidden.Cast.CloseView.forceRenderingOff,
                    "Leaving restores spectator visibility and inspection");
            }
            else
            {
                focus.StepBack();
                focus.enabled = false;
            }
            focus.enabled = true;
            check(!focus.Active && !focus.Browse(1) && focus.Ready && !focus.Take(0, eye) && !care.held,
                "Back to room removes tray input without changing patient");
            check(room.encounter.Step == step && room.encounter.Mistakes == errors &&
                eye.position == position && eye.rotation == facing, "Focus retains care progress and viewer pose");
        }
    }
}
