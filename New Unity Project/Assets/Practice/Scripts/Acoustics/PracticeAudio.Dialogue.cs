using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeAudio
    {
        RoomTalk chat;
        DialogueShelf dialogue;
        PointSound voice;
        PulseCastActor speaker;
        Transform focus;
        int utterance, token;
        float vocalTrim, pendingTime, audibleTime, duration;
        bool playing, confirmed;

        internal void Connect(RoomTalk talk)
        {
            if (!talk || !room || room.scenarioId<0 || chat) return;
            chat=talk;
            dialogue=new DialogueShelf();
            var source=WorldSource("Conversation");
            source.minDistance=2.45f;
            source.maxDistance=15f;
            voice=bus.Point(source,SoundGroup.Speech);
            chat.Line+=ReplyBegan;
        }

        void ReplyBegan(PulseCastActor actor,Transform at,Reply reply,bool addressed)
        {
            ReleaseVoice(true);
            if (!chat || !actor || actor.Member==null || !actor.Member.Adult || !actor.VoiceAllowed ||
                !reply.Voiced || !actor.IsTalking || !at || !bus.Ready || room.Suspended ||
                chat.MicrophoneActive || !chat.ShowingCaption) return;
            utterance=chat.Utterance;
            token=actor.SpeechToken;
            speaker=actor;
            focus=at;
            pendingTime=audibleTime=0f;
            vocalTrim=addressed ? .86f : room.EmergencyActive ? .71f : .52f;
            var record=dialogue.Find(actor.Member.name,reply.key);
            if (record!=null) StartLine(record);
            else if (!dialogue.Waiting) ReleaseVoice(false);
        }

        void StartLine(DialogueShelf.Recording take)
        {
            if (!ValidSpeaker() || !take.clip ||
                !speaker.StartSpeechEnvelope(token,take.levels,take.clip.length))
            {
                ReleaseVoice(false);
                return;
            }
            voice.Bind(SoundGroup.Speech);
            var source=voice.source;
            source.clip=take.clip;
            duration=take.clip.length;
            playing=true;
            PositionVoice(0f);
            source.Play();
            ConfirmVoice();
        }

        bool ValidSpeaker() => speaker && speaker.isActiveAndEnabled && focus && focus.gameObject.activeInHierarchy &&
            chat && chat.Utterance==utterance && chat.ShowingCaption && speaker.SpeechToken==token &&
            speaker.VoiceAllowed && !chat.MicrophoneActive;

        void PositionVoice(float dt)
        {
            var head=speaker.Head;
            voice.source.transform.position=head ? head.position : focus.position+Vector3.up*1.27f;
            voice.Mix(dt,vocalTrim);
        }

        void ConfirmVoice()
        {
            if (confirmed || !voice.source.isPlaying) return;
            confirmed=true;
            chat.Playback(utterance,duration);
        }

        void UpdateVoice(float dt)
        {
            if (dialogue==null || (!playing && !dialogue.Waiting)) return;
            if (!ValidSpeaker() || room.result!=null || session.loading)
            {
                ReleaseVoice(true);
                return;
            }
            if (!bus.Ready)
            {
                if (playing) voice.Mix(dt,0);
                return;
            }
            if (dialogue.Waiting)
            {
                pendingTime+=dt;
                var record=dialogue.Poll();
                // A late disk read cannot start an abandoned line or replay a
                // sentence a quarter of a second after its natural start.
                if (pendingTime>.24f || (!dialogue.Waiting && record==null)) ReleaseVoice(false);
                else if (record!=null) StartLine(record);
                return;
            }

            PositionVoice(dt);
            audibleTime+=dt;
            ConfirmVoice();
            if (!voice.source.isPlaying && audibleTime>.12f)
            {
                ReleaseVoice(!confirmed || audibleTime+.12f<duration);
                return;
            }
            if (!bus.Listener || (voice.source.transform.position-bus.Listener.position).sqrMagnitude>14.5f*14.5f ||
                audibleTime>duration+.35f) ReleaseVoice(true);
        }

        void ReleaseVoice(bool cut)
        {
            dialogue?.Cancel();
            if (playing)
            {
                if (voice.source)
                {
                    voice.source.Stop();
                    voice.source.clip=null;
                }
                if (cut)
                {
                    if (chat) chat.Playback(utterance,0f);
                    if (speaker) speaker.StopSpeech(token);
                }
            }
            speaker=null;
            focus=null;
            playing=confirmed=false;
        }

        void LeaveDialogue()
        {
            if (chat) chat.Line-=ReplyBegan;
            ReleaseVoice(true);
            dialogue?.Dispose();
            dialogue=null;
        }
    }
}
