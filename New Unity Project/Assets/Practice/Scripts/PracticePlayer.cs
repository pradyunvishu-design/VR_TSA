using UnityEngine;

namespace First180.Practice
{
    [RequireComponent(typeof(CharacterController))]
    public class PracticePlayer : MonoBehaviour
    {
        public Camera view;
        public float speed=4.2f;
        public Vector3 spawn;
        float vertical, pitch;
        bool ownsCursor;
        DesktopFocus inputOwner;
        PracticeRoom room;
        TreatmentManager tools;
        CharacterController body;
        public bool MouseLookActive => ownsCursor && Cursor.lockState==CursorLockMode.Locked;
        public string targetLabel="";
        void Start() { spawn=transform.position; }
        public void ReleaseView() => SetMouseLook(false);
        public void Teleport(Vector3 position, float yaw)
        {
            if (!body) body=GetComponent<CharacterController>();
            bool wasEnabled=body && body.enabled;
            if (body) body.enabled=false;
            transform.SetPositionAndRotation(position,Quaternion.Euler(0f,yaw,0f));
            spawn=position;
            pitch=0f;
            if (view) view.transform.localRotation=Quaternion.identity;
            if (body) body.enabled=wasEnabled;
            Physics.SyncTransforms();
        }
        void SetMouseLook(bool active)
        {
            if (!active && !ownsCursor) return;
            ownsCursor=active;
            Cursor.lockState=active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!active;
        }
        void LeaveWorld()
        {
            inputOwner.Interrupt();
            targetLabel="";
            SetMouseLook(false);
        }
        void OnDisable() => LeaveWorld();
        void OnApplicationFocus(bool focused) { if (!focused) LeaveWorld(); }
        void OnApplicationPause(bool paused) { if (paused) LeaveWorld(); }

        static bool OtherControlsHeld() =>
            PracticeInput.MouseHeld(0) || PracticeInput.MouseHeld(1) || PracticeInput.MouseHeld(2) ||
            PracticeInput.MouseDown(0) || PracticeInput.Down(KeyCode.E) || PracticeInput.Down(KeyCode.Q) ||
            PracticeInput.Down(KeyCode.Tab) || PracticeInput.Held(KeyCode.Tab) ||
            PracticeInput.Held(KeyCode.E) || PracticeInput.Held(KeyCode.R) || PracticeInput.Held(KeyCode.Q) ||
            PracticeInput.Held(KeyCode.I) || PracticeInput.Held(KeyCode.K) ||
            PracticeInput.Held(KeyCode.W) || PracticeInput.Held(KeyCode.A) ||
            PracticeInput.Held(KeyCode.S) || PracticeInput.Held(KeyCode.D) ||
            PracticeInput.Held(KeyCode.UpArrow) || PracticeInput.Held(KeyCode.DownArrow) ||
            PracticeInput.Held(KeyCode.LeftArrow) || PracticeInput.Held(KeyCode.RightArrow);
        // A quick tap can start and end between two Update calls. Keep the
        // press frame for movement only. Care gestures still require a real hold.
        static bool MoveKey(KeyCode key) => PracticeInput.Held(key) || PracticeInput.Down(key);

        void Update()
        {
            var session=PracticeSession.Get();
            if (RhythmDrill.BlockInput || VRInteractionManager.Active || session.testMode || session.Presenting || !Application.isFocused) { LeaveWorld(); return; }
            if (!room)
            {
                room=FindAnyObjectByType<PracticeRoom>();
                if (room) tools=room.GetComponent<TreatmentManager>();
            }
            if (!room || room.Paused || room.DesktopRecordOpen || room.result!=null || session.dashboard || session.loading ||
                (PracticeInput.Down(KeyCode.Escape) && !(room.Talk && room.Talk.OwnsInput)))
            {
                LeaveWorld();
                return;
            }
            bool menu=room.Talk && (room.Talk.OwnsInput || PracticeInput.Down(KeyCode.C) || PracticeInput.Down(KeyCode.T));
            bool first=!inputOwner.Blocking;
            if (!inputOwner.AllowsWorld(menu,PracticeInput.Held(KeyCode.F),(!first || menu) && OtherControlsHeld(),
                !first && tools && tools.CarryingContact()))
            {
                targetLabel="";
                SetMouseLook(false);
                if (tools)
                {
                    if (first) tools.EnterOverlay();
                    tools.OverlayTick(inputOwner.Carry,Time.deltaTime);
                }
                return;
            }
            if (ownsCursor && !MouseLookActive) SetMouseLook(false);
            bool toggle=PracticeInput.Down(KeyCode.Tab);
            if (toggle) SetMouseLook(!MouseLookActive);
            bool strafeDrag=PracticeInput.MouseHeld(2) && (MouseLookActive || !room.PointerOverUI(PracticeInput.Pointer));
            var look = PracticeInput.Look;
            float mouseX = look.x;
            float turn=(MoveKey(KeyCode.RightArrow)?1:0)-(MoveKey(KeyCode.LeftArrow)?1:0);
            transform.Rotate(0,turn*90f*Time.deltaTime,0);
            bool mouseAim=!toggle && !strafeDrag && (MouseLookActive || PracticeInput.MouseHeld(1));
            float tilt=(MoveKey(KeyCode.K)?1:0)-(MoveKey(KeyCode.I)?1:0);
            if (mouseAim || tilt!=0)
            {
                float sensitivity=2.1f*session.options.LookScale;
                if (mouseAim) transform.Rotate(0,mouseX*sensitivity,0);
                pitch=Mathf.Clamp(pitch+tilt*62f*Time.deltaTime-(mouseAim?look.y*sensitivity:0),-65,82);
                view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
            Vector3 move=new Vector3((MoveKey(KeyCode.D)?1:0)-(MoveKey(KeyCode.A)?1:0),0,
                (MoveKey(KeyCode.W)||MoveKey(KeyCode.UpArrow)?1:0)-(MoveKey(KeyCode.S)||MoveKey(KeyCode.DownArrow)?1:0));
            if (!body) body=GetComponent<CharacterController>();
            var controller=body;
            vertical=controller.isGrounded?-2f:Mathf.Max(-30,vertical-20*Time.deltaTime);
            // Hold Shift to cover the larger gallery and south wing briskly. It
            // is a pace modifier only: the controller still resolves the same
            // collisions and walk-in exhibit triggers.
            bool brisk=PracticeInput.Held(KeyCode.LeftShift)||PracticeInput.Held(KeyCode.RightShift);
            Vector3 displacement=(transform.TransformDirection(Vector3.ClampMagnitude(move,1))*speed*session.options.Speed*(brisk?1.6f:1f)+Vector3.up*vertical)*Time.deltaTime;
            if (strafeDrag && !toggle) displacement+=transform.right*(mouseX*.08f);
            controller.Move(displacement);
            if(transform.position.y < -8) { controller.enabled=false;transform.position=spawn;controller.enabled=true; }
            targetLabel="";
            bool click=PracticeInput.MouseDown(0) && (MouseLookActive || !room.PointerOverUI(PracticeInput.Pointer));
            Ray ray=click && !MouseLookActive?view.ScreenPointToRay(PracticeInput.Pointer):new Ray(view.transform.position,view.transform.forward);
            bool clickedScenery=click && !MouseLookActive;
            var personal = tools;
            if (personal && PracticeInput.Down(KeyCode.E) && personal.ContinueInspection(view.transform)) return;
            if (personal && personal.FindBand(ray,view.transform,click || PracticeInput.Down(KeyCode.E)))
            {
                targetLabel="E / click  Grip attached band";
                return;
            }
            if (personal && personal.PointPocket(ray,click || PracticeInput.Down(KeyCode.E),
                view.transform,out var pocketLabel))
            {
                targetLabel = pocketLabel;
                return;
            }
            if(Physics.Raycast(ray,out RaycastHit hit,50f,~0,QueryTriggerInteraction.Collide))
            {
                var care=tools;
                if(care)
                {
                    if(PracticeInput.Down(KeyCode.Q))care.Release();
                    var tool=hit.collider.GetComponentInParent<TreatmentTool>();
                    if(tool && hit.distance<3 && !care.held && care.AvailableTool(tool))
                    {
                        targetLabel = "E  Pick up " + tool.name;
                        if(PracticeInput.Down(KeyCode.E)) care.Grab(tool,view.transform);
                    }
                    care.Point(ray, hit.collider, PracticeInput.Held(KeyCode.F), Time.deltaTime);
                }
                var prop = hit.collider.GetComponentInParent<ScenarioProp>();
                if (prop && prop.Available(hit.distance) && (!care || !care.held))
                {
                    targetLabel = "E / click  " + prop.Prompt;
                    if (click || PracticeInput.Down(KeyCode.E)) prop.Use(hit.distance);
                    return;
                }
                var button=hit.collider.GetComponentInParent<SpatialButton>();
                if(button && (click || PracticeInput.Down(KeyCode.E)))button.Invoke();
                var portal=hit.collider.GetComponentInParent<PracticePortal>();
                if (portal && portal.CanSelect(hit.distance))
                {
                    targetLabel="E / click: "+portal.label;
                    if(click || PracticeInput.Down(KeyCode.E)) portal.Use();
                }
                var patient=hit.collider.GetComponentInParent<PracticePatient>();
                var bystander=hit.collider.GetComponentInParent<CrowdBystander>();
                if (bystander)
                {
                    clickedScenery=false;
                    targetLabel=hit.distance <= 3.2f ? "E / click  Check person" : "Walk closer to check this person";
                    if(click || PracticeInput.Down(KeyCode.E)) room.InspectBystander(bystander);
                }
                if (button || portal || patient || hit.collider.GetComponentInParent<TreatmentTool>() || hit.collider.GetComponentInParent<TreatmentTarget>())
                    clickedScenery=false;
                if(patient!=null)
                {
                    if (room.CaseOpen && care && care.held && hit.distance < 2.8f)
                        targetLabel = "Hold F  Use " + care.held.name;
                    else targetLabel=hit.distance <= 3.2f ? "E / click  Check person" : "Walk closer to check this person";
                    if(click || PracticeInput.Down(KeyCode.E)) room.Inspect(patient.patientId);
                }
            }
            else
            {
                var care = tools;
                if (care)
                {
                    if (PracticeInput.Down(KeyCode.Q)) care.Release();
                    care.Point(ray, null, PracticeInput.Held(KeyCode.F), Time.deltaTime);
                }
            }
            if (clickedScenery) SetMouseLook(true);
            if (targetLabel.Length==0 && room && room.AskRookInView(view.transform,out var rookHint))
            {
                targetLabel=rookHint;
                if (click || PracticeInput.Down(KeyCode.E)) room.AskRook();
            }
        }
    }
}
