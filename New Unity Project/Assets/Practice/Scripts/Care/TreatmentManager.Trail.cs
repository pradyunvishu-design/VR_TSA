using UnityEngine;
using TrailStep = First180.Practice.TrailPractice.Stage;
using TrailSignal = First180.Practice.TrailPractice.Signal;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        internal readonly TrailPractice trail = new TrailPractice();
        public string TrailStage => trail.Step.ToString();
        float badLayer;
        bool HoldingTrail => held && held.actionId is "shelter" or "protect";
        bool TrailSupport => HoldingTrail && room && room.encounter != null &&
            room.encounter.Evaluate(held.actionId) == CareDecision.Recorded;

        void StartLayer()
        {
            if (!TrailSupport || room.Assessment) return;
            if (held.actionId == "shelter")
                Report(trail.Step!=TrailStep.Folded ? PlaceDrape() : Assisted ?
                    "Open the dry wrap first. Hold R or the upper face button, then release." :
                    "Take the folded edge with your free trigger. Spread your hands to open the wrap, then release both triggers.");
            else
                Report(trail.HasPads ? CoverHand() : Assisted ?
                    "The route still crosses freezing wind. Aim at the affected fingers and place dry gauze between them." :
                    "Support the affected hand with your free palm. Use both triggers to place gauze between the fingers.");
        }

        string PlaceDrape() => Assisted ?
            "Release. Aim at the jacket and place the dry lining with F or trigger. Leave the face clear." :
            "Place the wrap against the jacket with your free hand at the other shoulder. Squeeze both triggers gently.";
        string CoverHand() => Assisted ?
            "Keep the gauze in place. Release and place a loose dry cover on the same hand." :
            "Release both triggers. Support the hand and place a loose dry cover over the gauze with both triggers.";

        void EndLayer(bool technical)
        {
            badLayer = 0;
            trail.Stop(technical);
        }

        void UseLayer(in ToolFrame frame)
        {
            string action = held.actionId;
            if (room.encounter.Has(action)) return;
            bool drape = action == "shelter";
            var contact = frame.target;
            int selected = room.encounter.SelectedPatient;
            bool near = contact && contact.patientId == selected;
            if (room.encounter.Evaluate(action) != CareDecision.Recorded)
            {
                if (!frame.pressed || !near) { badLayer=0; latched=false; }
                else if (!latched && (badLayer+=frame.dt) >= .32f)
                {
                    latched=true;
                    Commit(action);
                }
                return;
            }
            if (!frame.assisted && !frame.secondaryVisible)
            {
                EndLayer(true);
                status = "Second controller lost. Reconnect or use one-hand controls.";
                return;
            }
            var site = SiteFor(selected,action);
            if (!site) return;
            var outward = Outward(site);
            var offset = frame.support - site.transform.position;
            bool beside = drape ?
                offset.magnitude <= .39f && Mathf.Abs(offset.y) <= .24f &&
                Vector3.ProjectOnPlane(offset,Vector3.up).magnitude >= .08f :
                offset.magnitude <= .186f && offset.y < .095f;
            bool support = frame.assisted || (beside && Vector3.Dot(offset,outward) > -.145f &&
                Visible(frame.support,site));
            bool onTarget = near && contact == site;
            if (frame.assisted && held.Desktop)
                held.PresentAt(near && frame.pressed ? contact : null,-outward,frame.dt,false);
            float span = Vector3.Distance(frame.pinch,frame.tip);
            var response = trail.Touch(drape,frame.assisted,frame.pressed,frame.secondary,near,onTarget,support,
                span,frame.dt);
            progress = trail.Fraction;
            switch (response)
            {
                case TrailSignal.Edge:
                    Pulse(.12f,.025f,true);
                    Emit("drape.fold");
                    break;
                case TrailSignal.Spread:
                    Pulse(.22f,.04f,true);
                    Emit("drape.open");
                    Note("layer_ready","Dry wrap unfolded");
                    Report(PlaceDrape());
                    break;
                case TrailSignal.Slipped:
                    Report("Try opening the wrap again. Keep hold of both edges.");
                    break;
                case TrailSignal.UnfoldFirst:
                    StartLayer();
                    break;
                case TrailSignal.WrongSite:
                    Miss(drape ? "Protect the shoulders and body from wind. Keep the face clear." :
                        "Support the affected hand gently. Cover the numb fingers without squeezing or rubbing.");
                    break;
                case TrailSignal.Insulated:
                    if (Commit(action))
                    {
                        Emit("drape.place");
                        Pulse(.26f);
                        if (held.Art) held.Art.gameObject.SetActive(false);
                    }
                    break;
                case TrailSignal.Separate:
                    Note("finger_pads","Dry gauze separates the fingers");
                    Emit("care.gauze");
                    Pulse(.12f,.032f);
                    Report(CoverHand());
                    break;
                case TrailSignal.Cover:
                    if (Commit(action))
                    {
                        Emit("care.fabric");
                        Pulse(.2f);
                        if (held.Art) held.Art.gameObject.SetActive(false);
                    }
                    break;
            }
        }
    }
}
