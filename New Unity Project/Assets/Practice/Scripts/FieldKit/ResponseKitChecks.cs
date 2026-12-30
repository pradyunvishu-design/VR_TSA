#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace First180.Practice
{
    // Invoked from the opt-in smoke run. Exercises actual stock, hinge, pause and tool ownership.
    internal static class ResponseKitChecks
    {
        internal static IEnumerator Run(PracticeRoom room, Action<bool, string> check)
        {
            var care = room.GetComponent<TreatmentManager>();
            var left = care.Kit(0);
            var right = care.Kit(1);
            check(left && right, "Two portable cases on original response carts");
            if (!left || !right) yield break;
            check(FieldInstrument.ValidatePack(out var missing), "Complete field equipment pack " + missing);
            check(ResponderHand.ValidatePack(out var hand), "Both glove resources " + hand);
            foreach (var kit in new[] {left, right})
            {
                var latch = kit.Handle.GetComponent<ScenarioProp>();
                check(latch && !latch.Use(2.1f) && latch.Use(1f) && !latch.Use(1f),
                    "Lid bounds and a single press for simultaneous input");
            }
            float until = Time.realtimeSinceStartup + 4;
            while ((!left.Open || !right.Open) && Time.realtimeSinceStartup < until) yield return null;
            check(left.Open && right.Open, "Both independent lids settled");
            if (!left.Open || !right.Open) yield break;
            for (int i = 0; i < 6; i++)
            {
                var a = left.Item(i);
                var b = right.Item(i);
                check(a && b && a.Accessible && b.Accessible && a.actionId == b.actionId && a.Art && b.Art,
                    "Both response kits have matching reachable stock " + i);
            }
            var tool = left.Item(1);
            var home = tool.transform.parent;
            care.Grab(tool, Camera.main.transform);
            left.Toggle();
            check(care.held == tool && left.Open && !tool.Accessible && right.Item(1).Accessible,
                "A removed dressing locks only its own lid");
            care.Release();
            check(tool.Accessible && tool.transform.parent == home && tool.transform.localPosition.sqrMagnitude < .00001f,
                "Dressing returns to its own slot");
            var start = right.Handle.position;
            check(right.Manipulate(1, start, true, true) && !right.Manipulate(0, start, true, true), "Single hand owns hinge");
            right.Interrupt(1);
            yield return null;
            until = Time.realtimeSinceStartup + 4;
            while (!right.Open && Time.realtimeSinceStartup < until) yield return null;
            check(right.Open, "Interrupted grip recovers the last stable lid position");
            left.Toggle();
            right.Toggle();
            until = Time.realtimeSinceStartup + 4;
            while ((left.Opening > 0 || right.Opening > 0) && Time.realtimeSinceStartup < until) yield return null;
            check(!left.Item(1).Accessible && !right.Item(1).Accessible && left.CanSend && right.CanSend,
                "Closed cases can be sent and cannot be selected through their lids");
        }
    }
}
#endif
