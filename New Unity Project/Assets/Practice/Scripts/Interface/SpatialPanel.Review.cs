using UnityEngine;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        int page;
        void BuildReview()
        {
            var data=session.results;
            if (page>data.Count) page=0;
            card=new PulseSurface(content,"Results",Vector3.zero,.00122f,1180,956);
            card.Strip("Top rule",0,0,1180,6,Mint);
            card.Picture("PULSE",40,32,144,40,pulseWordmark);
            Fit("Chapter",page==0?"SUMMARY":"CASE    "+page+" / "+data.Count,490,25,650,55,29,Mint,true,TextAnchor.MiddleRight);
            Fit("Page title",page==0?"Certification results":ScenarioCatalog.All[data[page-1].scenario].title,
                40,98,1100,65,47,Paper,true);
            card.Strip("Divider",40,179,1100,2,Hairline);
            body=Fit("Metrics","",40,209,1100,492,35,Paper,false,TextAnchor.UpperLeft);
            if (data.Count>0)
                Button(page==0?"Review first case":page==data.Count?"Back to summary":"Review next case",40,707,1100,89,
                    ()=>{page=(page+1)%(data.Count+1);Build();},true);
            Button("Export analytics",40,816,543,92,session.Export);
            Button("Return to hub",597,816,543,92,session.BackToHub);
            overlay=FocusSurface.Mount(card,true);
        }

        void RefreshReview()
        {
            string text;
            if(page==0) text=AnalyticsManager.Summary(session.results);
            else
            {
                var r=session.results[page-1];
                text=$"Prioritization   {r.priority}%      Diagnosis   {r.diagnosis}%\nTreatment quality   {r.quality}%      Efficiency   {r.efficiency}%" +
                    $"\nCorrect actions   {r.correctActions}      Incorrect   {r.incorrectActions}\nCritical mistakes   {r.criticalMistakes}"+
                    $"\nFirst response   {CaseMetrics.Time(r.firstActionSeconds)}      Total   {CaseMetrics.Time(r.seconds)}"+
                    "\nPatient   "+(r.patientStabilized?"Stabilized":r.patientWorsened?"Worsened":"Monitored")+"\n"+r.nextPractice;
            }
            if(!string.IsNullOrEmpty(session.exportStatus))
                text+="\n"+(session.exportStatus.StartsWith("Export failed",System.StringComparison.Ordinal)?
                    "Export failed.":"Analytics saved on this device.");
            body.text=text;
        }
    }
}
