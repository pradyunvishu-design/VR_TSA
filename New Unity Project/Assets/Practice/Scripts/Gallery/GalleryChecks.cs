#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace First180.Practice
{
    internal static class GalleryChecks
    {
        internal static IEnumerator Run(PracticeRoom hub,Action<bool,string> check)
        {
            var host=hub.Stations;
            var session=PracticeSession.Get();
            check(host && host.ProgressReady && host.CounterReady,"Gallery installs both interactive exhibits");
            if (!host || !host.ProgressReady || !host.CounterReady) yield break;
            var saved=(int[])session.best.Clone();
            host.Refresh();
            check(host.Mastered==0 && !host.Certification.Available && !session.CanCertify,
                "Gallery record and certification agree at zero mastery");
            for(int i=0;i<6;i++)
            {
                var button=i==5?host.Certification:host.Module(i);
                var face=button?button.GetComponent<BoxCollider>():null;
                if (!face) { check(false,"Missing gallery target "+i); continue; }
                var ray=face.transform.forward;
                var origin=face.bounds.center-ray*.45f;
                check(Physics.Raycast(origin,ray,out var hit,.6f,~0,QueryTriggerInteraction.Collide)
                    && hit.collider==face && button.Available==(i!=5),"Progress record first hit "+i);
            }
            if (session.testMode)
            {
                session.best=new[]{100,100,100,100,100};
                host.Refresh();
                check(session.CanCertify && host.Certification.Available && host.Mastered==5,
                    "Certification on the physical panel at full mastery");
                session.best=(int[])saved.Clone();
                host.Refresh();
            }
            var care=hub.GetComponent<TreatmentManager>();
            var kit=host.DemoKit;
            var latch=kit.Handle.GetComponent<ScenarioProp>();
            check(latch && latch.Use(1),"Demo case opens from handle");
            float until=Time.realtimeSinceStartup+4;
            while (!kit.Open && Time.realtimeSinceStartup<until) yield return null;
            check(kit.Open,"Demo case open");
            if (!kit.Open) yield break;
            for(int i=0;i<6;i++)
            {
                var item=kit.Item(i);
                check(item && item.Accessible && item.Art,"Demo item available "+i);
                if (!item) continue;
                var home=item.transform.parent;
                care.Grab(item,Camera.main.transform);
                host.Refresh();
                check(care.held==item && !item.Accessible && kit.Open,"Demo item in hand "+i);
                care.Release();
                check(!care.held && item.Accessible && item.transform.parent==home,"Gallery return "+i);
            }
            kit.Toggle();
            until=Time.realtimeSinceStartup+4;
            while (kit.Opening>0 && Time.realtimeSinceStartup<until) yield return null;
            check(kit.Opening<=0 && session.best.SequenceEqual(saved) && !session.CanCertify,
                "Equipment exploration leaves mastery unchanged");
        }
    }
}
#endif
