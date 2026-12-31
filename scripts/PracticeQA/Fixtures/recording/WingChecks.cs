using System;
using UnityEngine;

namespace First180.Practice
{
    // Offline checks for session-owned Field Guide state. Uses the real
    // PracticeSession and FieldWingProgress with the recording fixture's doubles.
    static class WingChecks
    {
        static int checks;
        static void Need(bool ok, string message)
        {
            ++checks;
            if (!ok) throw new Exception(message);
        }
        internal static void Run()
        {
            var session = new PracticeSession { testMode = true };
            session.Activate();
            MonoBehaviour.active = null;
            MonoBehaviour.display = null;
            int writes = PlayerPrefs.Writes;
            Need(session.wing != null && !session.WingComplete && session.latestWingNote == -1,
                "Session owns an empty field guide");
            Need(session.CollectWingNote(0) && session.wing.Has(0) && session.latestWingNote == 0 &&
                session.wingNoticeUntil > Time.realtimeSinceStartup && !session.WingComplete,
                "Collecting a field note updates the session guide and toast");
            Need(!session.CollectWingNote(0) && session.wing.Logged == 1,
                "Collected field note is idempotent");
            for (int id = 1; id < FieldWingProgress.Count; id++)
                Need(session.CollectWingNote(id), "Collecting field note " + id);
            Need(session.WingComplete && session.best[0] == 0 && session.best[4] == 0 && !session.CanCertify &&
                session.results.Count == 0, "Field guide completion never grants assessment credit");
            Need(PlayerPrefs.Writes == writes, "Verification sessions never write field guide preferences");
            Console.WriteLine($"PASS {checks} session field guide collection and assessment isolation checks");
        }
    }
}
