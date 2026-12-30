using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        float acknowledgementAt=-10f, acknowledgementLength, replyEnds;
        ReplyGesture replyGesture;
        bool PatientAnswer => localSeconds<replyEnds && (!condition || condition.CanSpeak);

        internal void Respond(Reply line,Transform subject)
        {
            PrepareSpeech(line);
            if (Member.Infant || !line.Valid || line.gesture==ReplyGesture.Still) return;
            if (subject) LookAt(subject,Mathf.Min(3f,line.Seconds));
            if (line.Voiced)
            {
                // An obstructed patient cannot join a normal room conversation.
                if (patient && condition && !condition.CanSpeak) return;
                SyncReply(line.Seconds);
            }
            else
            {
                speakUntil=replyEnds=localSeconds;
                if (line.gesture is ReplyGesture.Nod or ReplyGesture.Shake)
                {
                    acknowledgementAt=localSeconds;
                    acknowledgementLength=line.gesture==ReplyGesture.Nod?.87f:1.07f;
                    replyGesture=line.gesture;
                }
            }
        }
        internal void SyncReply(float seconds)
        {
            float duration=Mathf.Clamp(seconds-.24f,.45f,12f);
            SpeakFor(duration);
            replyEnds=localSeconds+duration;
        }

        void Acknowledge()
        {
            float t=localSeconds-acknowledgementAt;
            if (t<0 || t>=acknowledgementLength || !head ||
                (condition && condition.Stage==PatientStage.Escalated)) return;
            t/=acknowledgementLength;
            float arc=Mathf.Sin(Mathf.PI*t);
            float strength=condition && condition.Stage==PatientStage.Critical?.5f:1f;
            float angle=replyGesture==ReplyGesture.Nod ? 9.5f*arc*arc : 10.5f*arc*Mathf.Sin(2f*Mathf.PI*t);
            Vector3 axis=replyGesture==ReplyGesture.Nod?Vector3.Cross(Vector3.up,Facing):Vector3.up;
            head.rotation=Quaternion.AngleAxis(angle*strength,axis)*head.rotation;
        }
    }
}
