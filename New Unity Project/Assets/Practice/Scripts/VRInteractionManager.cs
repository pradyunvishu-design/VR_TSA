using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    [RequireComponent(typeof(CharacterController))]
    public class VRInteractionManager : MonoBehaviour
    {
        public Camera head;
        public Transform leftHand,rightHand;
        public float moveSpeed=1.8f;
        public static bool Active=>XRSettings.isDeviceActive;
        bool snapReady=true,oldTriggerL,oldTriggerR,oldGripL,oldGripR,oldTeleport,oldPanel,oldMenu;
        int heldHand=-1;float gravity;
        TreatmentManager care;PracticeRoom room;
        readonly bool[] usingTool = new bool[2];
        LineRenderer leftRay,rightRay;
        Material rayMaterial;
        SpatialPanel panelUI;
        readonly SpatialButton[] hovered = new SpatialButton[2];
        readonly ControllerHands gloves = new ControllerHands();
        bool watching,menuFrame,headTracked;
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
            oldGripL = oldGripR = oldTriggerL = oldTriggerR = oldTeleport = oldPanel = oldMenu = false;
        }
        void Start()
        {
            room=FindAnyObjectByType<PracticeRoom>();care=room.GetComponent<TreatmentManager>();
            panelUI=room.GetComponent<SpatialPanel>();
            rayMaterial = new Material(Resources.Load<Shader>("PracticePanelSurface")) {color = new Color(.2f,.85f,.8f)};
            leftRay=Ray(leftHand);rightRay=Ray(rightHand);
            gloves.Hide(0, leftHand);
            gloves.Hide(1, rightHand);
            body=GetComponent<CharacterController>();
        }
        void OnDestroy() { if (rayMaterial) Destroy(rayMaterial); }
        LineRenderer Ray(Transform hand)
        {
            var line=hand.gameObject.AddComponent<LineRenderer>();line.positionCount=2;line.startWidth=.007f;line.endWidth=.003f;
            line.sharedMaterial=rayMaterial;line.startColor=line.endColor=new Color(.2f,.85f,.8f);return line;
        }
        void Update()
        {
            var session=PracticeSession.Get();
            if (!Active || !room || session.loading || session.testMode)
            {
                if (watching)
                {
                    if (room && !session.loading && !session.testMode) room.HoldForFocus();
                    ClearControllers();
                }
                return;
            }
            if (!watching && care && care.held) care.Interrupt();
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
            var left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            right.TryGetFeatureValue(CommonUsages.secondaryButton,out bool panel);
            menuFrame=room.Talk && room.Talk.ControlsOpen && !PanelOnly;
            if (panel && !oldPanel && (heldHand != 1 || PanelOnly))
            {
                if (menuFrame) room.Talk.Reposition();
                else panelUI?.Recall();
            }
            oldPanel = panel;
            left.TryGetFeatureValue(CommonUsages.menuButton,out bool menu);
            if(menu && !oldMenu){room.TogglePause();panelUI?.RefreshPanel(true);panelUI?.Recenter();}oldMenu=menu;
            left.TryGetFeatureValue(CommonUsages.primaryButton,out bool teleport);
            if (PanelOnly)
            {
                Hand(left,leftHand,leftRay,0,ref oldTriggerL,ref oldGripL,true);
                Hand(right,rightHand,rightRay,1,ref oldTriggerR,ref oldGripR,true);
                oldTeleport=teleport;
                return;
            }
            var cc=body;
            cc.height=Mathf.Clamp(head.transform.localPosition.y+.10f,1,2.2f);
            cc.center=new Vector3(head.transform.localPosition.x,cc.height/2,head.transform.localPosition.z);
            left.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 move);right.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 turn);
            var options=PracticeSession.Get().options;
            if (options.Enabled(Choice.Travel) || menuFrame) move=default;
            if (menuFrame) turn=default;
            Vector3 forward=Vector3.ProjectOnPlane(head.transform.forward,Vector3.up).normalized;
            gravity=cc.isGrounded?-1:Mathf.Max(-20,gravity+Physics.gravity.y*Time.deltaTime);
            cc.Move((Vector3.ClampMagnitude(forward*move.y+Vector3.Cross(Vector3.up,forward)*move.x,1)*moveSpeed*options.Speed+Vector3.up*gravity)*Time.deltaTime);
            if(Mathf.Abs(turn.x)<.3f)snapReady=true;
            if(snapReady && Mathf.Abs(turn.x)>.7f){transform.RotateAround(head.transform.position,Vector3.up,Mathf.Sign(turn.x)*options.Angle);snapReady=false;}
            usingTool[0] = usingTool[1] = false;
            Hand(left,leftHand,leftRay,0,ref oldTriggerL,ref oldGripL,false);
            Hand(right,rightHand,rightRay,1,ref oldTriggerR,ref oldGripR,PanelOnly);
            // Only sample a two-hand gesture after both controller poses have reached this frame.
            if (care && care.held && heldHand >= 0 && usingTool[heldHand] && !PanelOnly)
            {
                bool first = heldHand == 0;
                Transform other = gloves.HasTracking(1 - heldHand) ? (first ? rightHand : leftHand) : null;
                var activeDevice = first ? left : right;
                activeDevice.TryGetFeatureValue(CommonUsages.secondaryButton,out bool operate);
                bool support = care.Assisted ? operate && !menuFrame :
                    other && !focus.Captured(1-heldHand) && (first ? oldTriggerR : oldTriggerL);
                care.Tracked(heldHand, first ? leftHand : rightHand, other, first ? oldTriggerL : oldTriggerR,
                    support, Time.deltaTime);
            }
            if(!PracticeSession.Get().loading && !PanelOnly && !menuFrame && teleport && !oldTeleport && gloves.HasTracking(0) && Physics.Raycast(leftHand.position,leftHand.forward,out var hit,8,~0,QueryTriggerInteraction.Ignore) && hit.normal.y>.9f && hit.point.y<.5f)
            {
                var p=hit.point+Vector3.up*.1f;
                if(!Physics.CheckCapsule(p+Vector3.up*.35f,p+Vector3.up*1.6f,.23f,~0,QueryTriggerInteraction.Ignore))
                {cc.enabled=false;transform.position+=p-new Vector3(head.transform.position.x,transform.position.y,head.transform.position.z);cc.enabled=true;}
            }
            oldTeleport=teleport;
        }
        bool PanelOnly => room.Paused || room.result!=null || PracticeSession.Get().dashboard;

        void Hand(InputDevice device,Transform hand,LineRenderer line,int index,ref bool oldTrigger,ref bool oldGrip,bool panelOnly)
        {
            device.TryGetFeatureValue(CommonUsages.triggerButton,out bool trigger);
            device.TryGetFeatureValue(CommonUsages.gripButton,out bool grip);
            if (!gloves.Track(index, device, hand, grip, trigger, origin.Offset))
            {
                CancelHand(index);
                oldTrigger = oldGrip = false;
                return;
            }
            if (HandleModal(hand,line,index,trigger,trigger&&!oldTrigger,grip,grip&&!oldGrip,panelOnly))
            {
                gloves.Pose(index,device,heldHand==index && care?care.held:null,grip,trigger,true,null);
                oldTrigger=trigger;
                oldGrip=grip;
                return;
            }
            bool found=Physics.Raycast(hand.position,hand.forward,out var hit,PracticePortal.SelectionRange,~0,QueryTriggerInteraction.Collide);
            line.SetPosition(0,hand.position);
            line.SetPosition(1,found?hit.point:hand.position+hand.forward*6);
            bool support = !panelOnly && care && heldHand >= 0 && heldHand != index && care.UsingSupport();
            bool lid = !panelOnly && !support && care && heldHand != index && care.TryLid(index, hand, grip, grip && !oldGrip);
            if (!lid && !support)
                ApplyHand(index, hand, found?hit.collider:null, hit.distance, trigger, trigger&&!oldTrigger, grip, grip&&!oldGrip, panelOnly);
            else
            {
                if (hovered[index]) hovered[index].SetHover(index, false);
                hovered[index] = null;
                line.SetPosition(1, hand.position);
            }
            if (care && !care.held)
                care.Scan(new Ray(hand.position,hand.forward),index,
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
            bool modal=personal || !panelOnly && (menuFrame || (room.Talk && room.Talk.ControlsOpen));
            focus.Update(index,modal,trigger,down,grip,grab);
            if (!modal && !focus.Busy(index)) return false;
            if (care) care.CancelSurvey(index);
            Vector3 point=hand.position;
            var face=personal ? panelUI.PointControl(index,new Ray(hand.position,hand.forward),out point) :
                modal && room.Talk?room.Talk.AimMenu(index,hand,out point):null;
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
            if (face && down) face.Invoke();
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
            if (care && !care.held && care.HandPocket(index,hand,grip,gripDown))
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
