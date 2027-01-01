using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        RecordingRun recording;
        int homeRound,homeId;
        UnityEngine.Random.State homeRandom;
        bool exiting;
        internal bool Presenting=>recording!=null;
        internal bool OutOfTake=>exiting;
        internal IReadOnlyList<CaseResult> VisibleResults =>
            Presenting ? recording.Reports : results;

        internal bool ReserveRecording(RecordingRun run)
        {
            if (run==null || run.Started || Presenting || testMode || certification || dashboard ||
                pendingId>=0 || loading || GalleryUnavailable || VRInteractionManager.Active || Time.timeScale!=1f) return false;
            homeRound=round;
            homeId=pendingId;
            homeRandom=UnityEngine.Random.state;
            recording=run;
            return true;
        }

        internal bool LoadPart(RecordingRun run)
        {
            if (!Presenting || exiting || !ReferenceEquals(recording,run) || loading ||
                VRInteractionManager.Active || run.Started && !LastLoadComplete || !run.Advance()) return false;
            var part=run.Part;
            certification=part.Assessment;
            dashboard=part.kind==RecordingKind.Results;
            pendingId=part.place;
            round=Math.Min(4,run.Reports.Count);
            StartCoroutine(LoadAsync(part.place<0 ? ScenarioCatalog.Hub : ScenarioCatalog.All[part.place].scene));
            return true;
        }

        internal VisitPlan DrawVisit(int id,IncidentBounds bounds)
        {
            if (!Presenting) return director.Next(id,certification,bounds);
            var take=recording.Plan;
            if (exiting || take==null || take.scenario!=id || take.certification!=certification)
                throw new InvalidOperationException("The rehearsal loaded an unexpected room.");
            return take;
        }

        internal void RegisterVisit(VisitPlan visit,Encounter exercise)
        {
            if (Presenting && !recording.Connect(visit,exercise))
                throw new InvalidOperationException("Cannot link this rehearsal to its case.");
        }

        // Keep normal input and writes blocked until the last scene has been
        // replaced. Cancellation during async loading is handled by the driver.
        internal bool LoadingScene=>transitioning || loadingHub && loadingHub.Adding;

        internal bool ReturnFromRecording(bool replaceUnbound=false)
        {
            // A failed return can be tried again. Do not re-enable writes in
            // a leftover rehearsal room, even if the gallery is missing.
            if (!Presenting || LoadingScene || loading && !replaceUnbound ||
                exiting && LastLoadComplete && loadingHub && loadingHub.Ready) return false;
            exiting=true;
            certification=dashboard=false;
            pendingId=-1;
            StartCoroutine(LoadAsync(ScenarioCatalog.Hub));
            return true;
        }

        internal bool RestoreRecordingSession()
        {
            if (!Presenting || !exiting || loading || !LastLoadComplete || !loadingHub || !loadingHub.Ready)
                return false;
            certification=dashboard=exiting=false;
            round=homeRound;
            pendingId=homeId;
            UnityEngine.Random.state=homeRandom;
            recording=null;
            return true;
        }
    }
}
