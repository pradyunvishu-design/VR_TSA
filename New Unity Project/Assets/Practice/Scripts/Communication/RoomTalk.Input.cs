using UnityEngine;

namespace First180.Practice
{
    public sealed partial class RoomTalk
    {
        PulseSpeechInput speech;
        Listener addressed, locked;
        bool pressed, started, voiceFromXR, atIncident, selectionAtIncident;
        bool waitForNeutral=true, wristPress;
        int talkSource;
        float downTime,noticeUntil;
        string notice="";
        public bool ControlsOpen { get; private set; }
        int closedFrame=-1;
        bool scripted;
        internal void UseScriptedControls()
        {
            scripted=true;
            waitForNeutral=false;
        }
        internal bool OwnsInput => ControlsOpen || closedFrame==Time.frameCount;
        internal bool BusyAtArrival => OwnsInput || pressed || started || speech && speech.IsBusy;
        internal bool RequestPage { get; private set; }
        public string Recipient => addressed?.name??"Nearby people";
        public bool MicrophoneActive => speech && speech.IsListening;
        internal string Status => speech && speech.IsBusy ? speech.Status :
            Time.unscaledTime<noticeUntil?notice:"";
        internal VoiceCommand[] Choices=>RequestPage?Exchange.Requests:Exchange.Questions;
        internal bool CaptionsVisible=>ShowingCaption && (session.captions || !session.CanHearDialogue || !voiced);
        internal string DialLabel=>dial.Wrong?"Number not recognized":dial.Display.Length>0?dial.Display:"Enter number";

        void InstallInput()
        {
            speech=gameObject.AddComponent<PulseSpeechInput>();
            speech.SetPhrases(CommandGrammar.Phrases());
            speech.StatusChanged+=VoiceStatus;
            speech.FinalTranscript+=Transcript;
        }

        internal void Notify(string value)
        {
            notice=value??"";
            noticeUntil=Time.unscaledTime+3.2f;
        }
        void VoiceStatus(string status)
        {
            if (CanCommunicate && !speech.IsBusy && !string.IsNullOrEmpty(status)) Notify(status);
        }
        void Transcript(string text)
        {
            // The speech service can finish a moment after release. Never redirect a late
            // result to the next person, another command channel or a new incident.
            if (!CanCommunicate || atIncident!=room.EmergencyActive || ControlsOpen) return;
            var intent=CommandGrammar.Parse(text);
            if (intent==VoiceCommand.None) { Notify("Request not recognized. Use the conversation controls."); return; }
            if (intent==VoiceCommand.VoiceCancel) { Notify("Request cancelled."); return; }
            var now=Look();
            if (now!=null && now!=locked && (locked!=null || !Exchange.IsRequest(intent)))
            {
                Notify("The person changed. Try again.");
                return;
            }
            Dispatch(intent,locked);
        }

        internal Listener Look()
        {
            if (!eye) return null;
            return Resolve(new Ray(eye.position,eye.forward));
        }
        internal void ToggleControls()
        {
            if (!CanCommunicate) return;
            if (ControlsOpen) { CloseControls(); return; }
            if (speech && speech.IsBusy) speech.Cancel();
            OpenControls(Look());
        }
        internal void OpenControls(Listener subject)
        {
            if (!CanCommunicate) return;
            if (speech && speech.IsBusy) speech.Cancel();
            notice="";
            dial.Close();
            if (desktop && !VRInteractionManager.Active) desktop.ReleaseView();
            addressed=subject;
            selectionAtIncident=room.EmergencyActive;
            // Start from conversational context alone. A different tab for a
            // witness would identify the potential patients before any signs.
            RequestPage=addressed==null;
            ControlsOpen=true;
            PositionMenu();
        }
        internal void SwitchPage()
        {
            if (!ControlsOpen) return;
            dial.Close();
            RequestPage=!RequestPage;
            UpdateChoices();
        }
        internal bool Pick(int index)
        {
            if (!ControlsOpen || dial.Open || !CanCommunicate || (uint)index>=(uint)Choices.Length) return false;
            var which=Choices[index];
            var recipient=addressed;
            CloseControls();
            if (selectionAtIncident!=room.EmergencyActive) return false;
            return Dispatch(which,recipient);
        }
        internal void OpenPhone()
        {
            if (!CanCommunicate) return;
            if (ControlsOpen && dial.Open) { CloseControls(); return; }
            if (!ControlsOpen) OpenControls(null);
            if (!dial.Start(room.EmergencyActive,room.encounter.Has("call") || personal.Pending))
            {
                CloseControls();
                Notify(!room.EmergencyActive ? "Training phone · No incident reported." :
                    personal.Pending?"Training line connecting.":"Training line connected.");
                return;
            }
            UpdateChoices();
        }
        partial void PhoneSound(bool digit);

        internal void Keypad(int key)
        {
            if (!ControlsOpen || !CanCommunicate || !dial.Open) return;
            if (key==10)
            {
                if (dial.Display.Length>0) PhoneSound(false);
                dial.Undo();
            }
            else if (key==11)
            {
                if (dial.Page==PracticeDial.Mode.Keypad) dial.Dial();
                else if (dial.Confirm(room.EmergencyActive,room.encounter.Has("call")))
                {
                    if (personal.Start(room.encounter.Has("call"),room.Visit.seed+3))
                    {
                        room.AcknowledgeSituation();
                        room.encounter.Note("personal_call",room.elapsed,"Training line · "+room.Definition.location,
                            ActionKind.Communication);
                        Notify("Connecting the training line…");
                    }
                    CloseControls();
                    return;
                }
            }
            else if (dial.Key(key)) PhoneSound(true);
            UpdateChoices();
        }
        internal void CloseControls()
        {
            dial.Close();
            addressed=null;
            if (ControlsOpen)
            {
                closedFrame=Time.frameCount;
                if (CanCommunicate) PhoneSound(false);
            }
            ControlsOpen=false;
            if (menu!=null) menu.root.gameObject.SetActive(false);
        }

        partial void TickSmallTalk(float dt);

        void Update()
        {
            if (!initialized) return;
            if (!eye && Camera.main) eye=Camera.main.transform;
            if (!CanCommunicate || !Application.isFocused && !session.testMode)
            {
                CancelInput();
                return;
            }
            if (ControlsOpen && selectionAtIncident!=room.EmergencyActive) CloseControls();
            CallTick(Time.deltaTime);
            if (!CanCommunicate) { CancelInput(); return; }
            if (!scripted && !session.testMode) PollControls();
            TickSmallTalk(Time.deltaTime);
            RefreshTranscript();
        }

        void PollControls()
        {
            bool xr=VRInteractionManager.Active;
            bool push=PracticeInput.Held(KeyCode.V);
            bool available=!xr;
            if (xr)
            {
                // The rig sampled these controls after verifying both grip poses.
                // Anchor speech to one hand until release. The opposite button
                // cannot silently extend a recording or open a second menu.
                available=session.readyHands!=0;
                if (talkSource!=0 && (session.readyHands & talkSource)==0)
                {
                    if (pressed || voiceFromXR && speech.IsBusy) CancelInput();
                    talkSource=0;
                }
                if (!available && pressed) CancelInput();
                int down=session.talkHands & session.readyHands;
                if (!pressed && !waitForNeutral) talkSource=down & -down;
                push|=pressed && talkSource!=0 ? (down&talkSource)!=0 : down!=0;
            }
            if (PracticeInput.Down(KeyCode.C))
            {
                if (pressed) CancelInput();
                ToggleControls();
                return;
            }
            if (PracticeInput.Down(KeyCode.T))
            {
                if (pressed) CancelInput();
                OpenPhone();
                return;
            }
            if (ControlsOpen && !xr && dial.Open)
            {
                for(int i=0;i<=9;i++)
                    if (PracticeInput.Down(KeyCode.Alpha0+i)) { Keypad(i); return; }
                if (PracticeInput.Down(KeyCode.Backspace)) Keypad(10);
                if (PracticeInput.Down(KeyCode.Return)) Keypad(11);
            }
            else if (ControlsOpen && !xr)
            {
                if (PracticeInput.Down(KeyCode.G)) SwitchPage();
                for(int i=0;i<Choices.Length;i++)
                    if (PracticeInput.Down(KeyCode.Alpha1+i)) { Pick(i); return; }
            }
            if (!available) return;
            if (waitForNeutral)
            {
                if (!push) waitForNeutral=false;
                return;
            }
            if (push && !pressed)
            {
                if (speech.IsBusy) speech.Cancel();
                pressed=true;
                voiceFromXR=xr;
                wristPress=xr && talkSource!=0 && session.wristHand==talkSource && !ControlsOpen;
                locked=Look();
                atIncident=room.EmergencyActive;
                downTime=Time.unscaledTime;
                started=false;
            }
            if (!pressed) return;
            if (atIncident!=room.EmergencyActive || voiceFromXR!=xr)
            {
                CancelInput();
                return;
            }
            if (wristPress)
            {
                // A raised wrist reserves only its own lower button. Never
                // turn a long phone press into push-to-talk or dial for the user.
                if (session.wristHand!=talkSource || ControlsOpen)
                {
                    CancelInput();
                    return;
                }
                if (!push)
                {
                    pressed=wristPress=false;
                    waitForNeutral=session.talkHands!=0;
                    if (Time.unscaledTime-downTime<.55f) OpenPhone();
                    else Notify("Tap the wrist button to open the practice phone.");
                }
                return;
            }
            if (push && !started && (!xr || Time.unscaledTime-downTime>=.30f))
            {
                CloseControls();
                started=true;
                if (session.voiceInput)
                {
                    notice="";
                    if (!speech.Begin())
                    {
                        string reason=speech.Status;
                        OpenControls(locked);
                        Notify(string.IsNullOrEmpty(reason) ? "Use the conversation controls." : reason);
                    }
                }
                else
                {
                    OpenControls(locked);
                    Notify("Voice input is off. Use the controls or enable it in Settings.");
                }
            }
            if (!push)
            {
                pressed=false;
                if (xr && session.talkHands!=0) waitForNeutral=true;
                if (started && speech.IsBusy) speech.End();
                else if (!started && xr)
                {
                    if (ControlsOpen) CloseControls(); else OpenControls(locked);
                }
                started=false;
            }
        }

        internal void CancelInput()
        {
            waitForNeutral=true;
            pressed=started=wristPress=false;
            talkSource=0;
            locked=null;
            if (speech && speech.IsBusy) speech.Cancel();
            if (ControlsOpen) CloseControls();
            notice="";
            if (subtitles!=null) subtitles.root.gameObject.SetActive(false);
        }
        void OnDisable() => CancelInput();
        void OnApplicationFocus(bool active) { if (!active) CancelInput(); }
        void OnApplicationPause(bool paused) { if (paused) CancelInput(); }
    }
}
