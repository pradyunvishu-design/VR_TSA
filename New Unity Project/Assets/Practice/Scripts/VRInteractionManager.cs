using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    [DefaultExecutionOrder(-65)]
    [RequireComponent(typeof(CharacterController))]
    public class VRInteractionManager : MonoBehaviour
    {
        public Camera head;
        public Transform leftHand,rightHand;
        public float moveSpeed=1.8f;
        public static bool Active=>XRSettings.isDeviceActive;
        bool oldTriggerL,oldTriggerR,oldGripL,oldGripR;
        readonly ControllerLayout layout=new ControllerLayout();
        readonly WristDisplay watch=new WristDisplay();
        readonly ControllerAim[] rays={new ControllerAim(),new ControllerAim()};
        readonly Transform[] pointers=new Transform[2];
        PracticeSession inputs;
        LandingCursor landing;
        int heldHand=-1;float gravity;
        TreatmentManager care;PracticeRoom room;
        readonly bool[] usingTool = new bool[2];
        LineRenderer leftRay,rightRay;
        Material rayMaterial,panelRayMaterial;
        SpatialPanel panelUI;
        readonly SpatialButton[] hovered = new SpatialButton[2];
        readonly ControllerHands gloves = new ControllerHands();
        bool watching,menuFrame,headTracked,selectedControl;
        readonly HeadTracking origin=new HeadTracking();
        CharacterController body;
        float waitingForHead;
        PointerFocus focus;
        void CancelHand(int index)
        {
            focus.Cancel(index);
            if (room && room.Talk) room.Talk.HideCursor(index);
            if (panelUI) panelUI.HideCursor(index);
            if (care)
            {
                care.CancelSurvey(index);
                care.InterruptGrip(index);
            }
            if (hovered[index]) hovered[index].SetHover(index, false);
            hovered[index] = null;
            if (heldHand != index) return;
            if (care) care.Interrupt();
            heldHand = -1;
        }
        void OnDisable() => ClearControllers();
        void OnApplicationPause(bool paused) { if (paused) SuspendInput(); }
        void OnApplicationFocus(bool active) { if (!active) SuspendInput(); }
        void SuspendInput()
        {
            if (!watching) return;
            if (room) room.HoldForFocus();
            ResetTracking();
        }

        void ClearControllers()
        {
            if (!watching) return;
            watching = false;
            ResetTracking();
            origin.Restore(head ? head.transform : null,body);
        }

        void ResetTracking()
        {
            headTracked=false;
            gravity=waitingForHead=0;
            CancelHand(0);
            CancelHand(1);
            gloves.Hide(0, leftHand);
            gloves.Hide(1, rightHand);
            oldGripL = oldGripR = oldTriggerL = oldTriggerR = false;
            layout.Reset();
            watch.Release();
            rays[0].Reset();
            rays[1].Reset();
            pointers[0]=pointers[1]=null;
            landing?.Cancel();
            if (inputs!=null)
            {
                inputs.readyHands=inputs.talkHands=inputs.wristHand=0;
                inputs.soloController=inputs.landingPreview=false;
            }
        }
        void Start()
        {
            room=FindAnyObjectByType<PracticeRoom>();care=room.GetComponent<TreatmentManager>();
            panelUI=room.GetComponent<SpatialPanel>();
            rayMaterial = new Material(Resources.Load<Shader>("PracticePanelSurface")) {color = new Color(.28f,.87f,.87f)};
            // Personal panels render above the world. Only a ray used on that
            // layer should render above the panel instead of vanishing behind it.
            var ink=Resources.Load<Shader>("CommunicationSurface");
            if (ink && ink.isSupported)
                panelRayMaterial=new Material(ink){color=rayMaterial.color,renderQueue=ink.renderQueue+1};
            leftRay=Ray(leftHand);rightRay=Ray(rightHand);
            gloves.Hide(0, leftHand);
            gloves.Hide(1, rightHand);
            body=GetComponent<CharacterController>();
            landing=new LandingCursor(room,head,body);
        }
        void OnDestroy()
        {
            landing?.Dispose();
            if (rayMaterial) Destroy(rayMaterial);
            if (panelRayMaterial) Destroy(panelRayMaterial);
        }
        void SetRayLayer(LineRenderer line,bool panel)
        {
            bool overlay=panel && panelRayMaterial;
            var material=overlay ? panelRayMaterial : rayMaterial;
            if (line.sharedMaterial==material) return;
            line.sharedMaterial=material;
            line.sortingOrder=overlay ? 241 : 0;
        }
        LineRenderer Ray(Transform hand)
        {
            var line=hand.gameObject.AddComponent<LineRenderer>();
            line.positionCount=2;
            line.startWidth=.0026f;
            line.endWidth=.0018f;
            line.sharedMaterial=rayMaterial;
            return line;
        }
        void Update()
        {
            var session=PracticeSession.Get();
            if (!Active || !room || session.loading || session.testMode || session.Presenting)
            {
                if (watching)
                {
                    if (room && !session.loading && !session.testMode) room.HoldForFocus();
                    ClearControllers();
                }
                return;
            }
            if (!watching && care && care.held) care.Interrupt();
            inputs=session;
            watching=true;
            if (!Application.isFocused || !origin.Follow(head.transform,body,session.options.EyeHeight,out bool changed))
            {
                waitingForHead+=Time.deltaTime;
                if (headTracked || waitingForHead>.35f)
                {
                    room.HoldForFocus();
                    if (headTracked) ResetTracking();
                }
                return;
            }
            if (changed)
            {
                room.HoldForFocus();
                ResetTracking();
                panelUI?.Recenter();
            }
            if (!headTracked && room.Paused) panelUI?.Recenter();
            waitingForHead=0;
            headTracked=true;
            var left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var firstHand=ReadHand(left,leftHand,0);
            var secondHand=ReadHand(right,rightHand,1);
            if (RhythmDrill.BlockInput)
            {
                SetRayLayer(leftRay,true);
                SetRayLayer(rightRay,true);
                RhythmDrill.Track(0,firstHand,pointers[0],leftHand,leftRay);
                RhythmDrill.Track(1,secondHand,pointers[1],rightHand,rightRay);
                if (firstHand.tracked) gloves.Pose(0,left,null,firstHand.grip,firstHand.trigger,true,null);
                if (secondHand.tracked) gloves.Pose(1,right,null,secondHand.grip,secondHand.trigger,true,null);
                oldTriggerL=firstHand.trigger;
                oldTriggerR=secondHand.trigger;
                oldGripL=firstHand.grip;
                oldGripR=secondHand.grip;
                layout.Reset();
                landing.Cancel();
                return;
            }
            menuFrame=room.Talk && room.Talk.OwnsInput && !PanelOnly;
            var options=session.options;
            layout.Poll(firstHand,secondHand,Time.deltaTime,menuFrame || PanelOnly,
                options.Enabled(Choice.Hands),heldHand,!focus.Busy(0) && !focus.Busy(1) && (!care || care.Portable()),
                !options.Enabled(Choice.Travel),care && care.Anchored());
            if (layout.Lost)
            {
                SuspendInput();
                return;
            }
            session.wristHand=0;
            session.readyHands=layout.Ready;
            session.talkHands=layout.Talk;
            session.soloController=layout.Solo;
            if (layout.Ready==0)
            {
                gloves.Hide(0,leftHand);
                gloves.Hide(1,rightHand);
                waitingForHands+=Time.deltaTime;
                if (waitingForHands>.45f) room.HoldForFocus();
                return;
            }
            waitingForHands=0;
            if (layout.Pause)
            {
                if (menuFrame) room.Talk.CancelInput();
                room.TogglePause();
                panelUI?.RefreshPanel(true);
                panelUI?.Recenter();
            }
            else if (layout.Recall)
            {
                if (menuFrame) room.Talk.Reposition();
                else panelUI?.Recall();
            }
            if (!PanelOnly)
            {
                body.height=Mathf.Clamp(head.transform.localPosition.y+.10f,1,2.2f);
                body.center=new Vector3(head.transform.localPosition.x,body.height/2,head.transform.localPosition.z);
                Vector3 forward=Vector3.ProjectOnPlane(head.transform.forward,Vector3.up).normalized;
                gravity=body.isGrounded?-1:Mathf.Max(-20,gravity+Physics.gravity.y*Time.deltaTime);
                var travel=forward*layout.Forward+Vector3.Cross(Vector3.up,forward)*layout.Across;
                body.Move((travel*moveSpeed*options.Speed+Vector3.up*gravity)*Time.deltaTime);
                if (layout.Turn!=0) transform.RotateAround(head.transform.position,Vector3.up,layout.Turn*options.Angle);
            }
            if (heldHand>=0 && (!care || !care.held)) heldHand=-1;
            usingTool[0]=usingTool[1]=false;
            selectedControl=false;
            bool panels=PanelOnly;
            // Nonmodal geometry must be gone before raycasts on the first
            // aim frame. Show the board again only after removing the ring.
            if (layout.TravelSide >= 0 && !panels && !menuFrame && !session.landingPreview)
            {
                session.landingPreview=true;
                panelUI?.RefreshPanel(true);
            }
            Hand(left,leftHand,leftRay,0,ref oldTriggerL,ref oldGripL,panels);
            Hand(right,rightHand,rightRay,1,ref oldTriggerR,ref oldGripR,panels || PanelOnly);
            // Only sample a two-hand gesture after both controller poses have reached this frame.
            if (care && care.held && heldHand >= 0 && usingTool[heldHand] && !PanelOnly)
            {
                bool first = heldHand == 0;
                Transform other = layout.Usable(1-heldHand) ? (first ? rightHand : leftHand) : null;
                bool support = care.Assisted ? layout.Operate(heldHand) && !menuFrame :
                    other && !focus.Captured(1-heldHand) && (first ? oldTriggerR : oldTriggerL);
                care.Tracked(heldHand, first ? leftHand : rightHand, other, first ? oldTriggerL : oldTriggerR,
                    support, Time.deltaTime, pointers[heldHand]);
            }
            if (layout.TravelSide<0 || menuFrame || PanelOnly || session.loading || care && !care.Portable() ||
                (room.Talk && room.Talk.OwnsInput)) landing.Cancel();
            else
            {
                bool useLeft=layout.TravelSide==0;
                if (landing.Show(pointers[layout.TravelSide],useLeft?leftRay:rightRay,layout.Land))
                    gravity=0;
            }
            if (session.landingPreview && (!layout.Aim || menuFrame || PanelOnly || session.loading))
            {
                session.landingPreview=false;
                if (!session.loading) panelUI?.RefreshPanel(true);
            }
            session.wristHand=watch.Sample(gloves,layout,head.transform,room,!PanelOnly && !session.loading &&
                !session.landingPreview && heldHand<0 && !menuFrame && !focus.Busy(0) && !focus.Busy(1) &&
                (!care || care.Portable()),Time.deltaTime);
        }

        float waitingForHands;
        HandInput ReadHand(InputDevice device,Transform hand,int index)
        {
            device.TryGetFeatureValue(CommonUsages.triggerButton,out bool trigger);
            device.TryGetFeatureValue(CommonUsages.gripButton,out bool grip);
            if (!gloves.Track(index,device,hand,grip,trigger,origin.Offset)) return default;
            device.TryGetFeatureValue(CommonUsages.primaryButton,out bool lower);
            device.TryGetFeatureValue(CommonUsages.secondaryButton,out bool upper);
            device.TryGetFeatureValue(CommonUsages.menuButton,out bool menu);
            device.TryGetFeatureValue(CommonUsages.primary2DAxisClick,out bool stick);
            device.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 axis);
            var prior=layout[index];
            bool busy=trigger || grip || stick || prior.trigger || prior.grip || prior.stick;
            pointers[index]=rays[index].Resolve(index,hand,origin.Offset,busy);
            if (!pointers[index]) return default;
            if (panelUI && panelUI.BrowseSupplies(index,pointers[index],axis,
                busy || menu || upper || lower || !layout.Usable(index) || PanelOnly || inputs.landingPreview))
                axis=Vector2.zero;
            return new HandInput(true,trigger,grip,lower,upper,menu,stick,axis.x,axis.y);
        }

        bool PanelOnly => room.Paused || room.result!=null || PracticeSession.Get().dashboard;

        void Hand(InputDevice device,Transform hand,LineRenderer line,int index,ref bool oldTrigger,ref bool oldGrip,bool panelOnly)
        {
            if (!layout.Usable(index))
            {
                CancelHand(index);
                oldTrigger=oldGrip=false;
                line.SetPosition(0,hand.position);
                line.SetPosition(1,hand.position);
                return;
            }
            bool trigger=layout[index].trigger, grip=layout[index].grip;
            Transform pointer=pointers[index];
            if (HandleModal(pointer,line,index,trigger,trigger&&!oldTrigger,grip,grip&&!oldGrip,panelOnly))
            {
                gloves.Pose(index,device,heldHand==index && care?care.held:null,grip,trigger,true,null);
                oldTrigger=trigger;
                oldGrip=grip;
                return;
            }
            bool found=Physics.Raycast(pointer.position,pointer.forward,out var hit,PracticePortal.SelectionRange,~0,QueryTriggerInteraction.Collide);
            line.SetPosition(0,pointer.position);
            line.SetPosition(1,found?hit.point:pointer.position+pointer.forward*6);
            bool support = !panelOnly && care && heldHand >= 0 && heldHand != index && care.UsingSupport();
            bool lid = !panelOnly && !support && care && heldHand != index && care.TryLid(index, hand, grip, grip && !oldGrip);
            if (!lid && !support)
                ApplyHand(index, hand, found?hit.collider:null, hit.distance, trigger, trigger&&!oldTrigger, grip, grip&&!oldGrip, panelOnly);
            else
            {
                if (hovered[index]) hovered[index].SetHover(index, false);
                hovered[index] = null;
                line.SetPosition(1, pointer.position);
            }
            if (care && !care.held)
                care.Scan(new Ray(pointer.position,pointer.forward),index,
                    trigger && !grip && !lid && !panelOnly && !hovered[index] &&
                    !(panelUI && found && panelUI.OwnsSurface(hit.collider)),Time.deltaTime);
            gloves.Pose(index, device, heldHand == index && care ? care.held : null, grip, trigger,
                panelOnly || hovered[index] || (found && hit.distance < 3.2f && !grip && !trigger), lid || care && care.IsPulling(index) ? "pinch" : support ? care.FreeGesture() : null);
            oldTrigger=trigger;
            oldGrip=grip;
        }

        bool HandleModal(Transform hand,LineRenderer line,int index,bool trigger,bool down,
            bool grip,bool grab,bool panelOnly)
        {
            bool personal=panelOnly && panelUI && panelUI.PersonalControl();
            bool conversation=!panelOnly && (menuFrame || (room.Talk && room.Talk.ControlsOpen));
            Vector3 point=hand.position;
            Ray ray=new Ray(hand.position,hand.forward);
            SpatialButton face=null;
            // A world gesture already in progress can cross a side card.
            // Only fresh presses on visible controls become UI actions.
            bool side=!panelOnly && !conversation && panelUI && (!trigger || down || grab || focus.Captured(index)) &&
                panelUI.SideControl(index,ray,out face,out point);
            if (!personal && !side && panelUI) panelUI.HideCursor(index);
            bool modal=personal || conversation || side;
            // The first hand may close or rebuild a panel before the other ray
            // is sampled. Consume simultaneous fresh presses on the old surface.
            focus.Update(index,modal || selectedControl,trigger,down,grip,grab);
            SetRayLayer(line,modal);
            if (!modal && !focus.Busy(index)) return false;
            if (care) care.CancelSurvey(index);
            if (personal) face=panelUI.PointControl(index,ray,out point);
            else if (conversation && room.Talk) face=room.Talk.AimMenu(index,hand,out point);
            if (hovered[index]!=face)
            {
                if (hovered[index]) hovered[index].SetHover(index,false);
                hovered[index]=face;
                if (face) face.SetHover(index,true);
            }
            line.SetPosition(0,hand.position);
            line.SetPosition(1,point);
            if (care && care.held && heldHand==index)
            {
                if (!grip) { care.Release(); heldHand=-1; }
                else if (!panelOnly && !focus.Captured(index)) usingTool[index]=true;
            }
            if (side && face && grab && !trigger && !selectedControl && care && !care.held &&
                panelUI.GripPose(face,index==0 ? leftHand : rightHand))
            {
                // Transfer this grip from the menu to the physical hand. Do not
                // use the ray origin as a wrist or deliver contact on this frame.
                focus.Cancel(index);
                selectedControl=true;
                heldHand=index;
                usingTool[index]=false;
                return true;
            }
            if (face && down && !selectedControl)
            {
                selectedControl=true;
                face.Invoke();
            }
            return true;
        }

        // Both controllers use the same ownership, panel selection and world interaction path.
        internal void ApplyHand(int index,Transform hand,Collider hit,float hitDistance,bool trigger,bool triggerDown,bool grip,bool gripDown,bool panelOnly)
        {
            if (PracticeSession.Get().loading) return;
            bool holding=care && care.held && heldHand==index;
            if (holding && !grip)
            {
                care.Release();
                heldHand=-1;
                holding=false;
            }
            var button=hit ? hit.GetComponentInParent<SpatialButton>() : null;
            if (hovered[index]!=button)
            {
                if (hovered[index]) hovered[index].SetHover(index,false);
                hovered[index]=button;
                if (button) button.SetHover(index,true);
            }
            if (button || (panelUI && panelUI.OwnsSurface(hit)))
            {
                // The ray can cross the side panel while a palm is still on the patient.
                // Continue that hold. Reserve any new UI press until its own release.
                if (holding && !panelOnly && !triggerDown) usingTool[index]=true;
                if (triggerDown)
                {
                    focus.Update(index,true,true,true,grip,gripDown && !holding);
                    if (button) { button.Invoke(); panelUI?.RefreshPanel(true); }
                }
                return;
            }
            if (panelOnly) return;
            if (holding)
            {
                usingTool[index] = true;
                return;
            }
            if (care && !care.held && gripDown)
            {
                var pointer=pointers[index]?pointers[index]:hand;
                if (care.ContinueInspection(hand) || care.FindBand(new Ray(pointer.position,pointer.forward),hand,true))
                {
                    heldHand=index;
                    return;
                }
            }
            if (care && !care.held && care.HandPocket(index,hand,grip,gripDown,pointers[index]))
            {
                if (care.held) heldHand=index;
                return;
            }
            if (!hit) return;
            if (gripDown && hitDistance<2.5f && care && !care.held)
            {
                var tool=hit.GetComponentInParent<TreatmentTool>();
                if (tool && !tool.Held)
                {
                    care.Grab(tool,hand);
                    if(care.held==tool) heldHand=index;
                    return;
                }
            }
            if (!triggerDown) return;
            var prop = hit.GetComponentInParent<ScenarioProp>();
            if (prop && prop.Use(hitDistance)) return;
            var portal=hit.GetComponentInParent<PracticePortal>();
            if (portal && portal.CanSelect(hitDistance)) portal.Use();
            else if (hit.GetComponentInParent<PracticePatient>() is PracticePatient patient) room.Inspect(patient.patientId);
            else if (hit.GetComponentInParent<CrowdBystander>() is CrowdBystander bystander) room.InspectBystander(bystander);
        }
    }
}
