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
        public bool MouseLookActive => ownsCursor && Cursor.lockState==CursorLockMode.Locked;
        public string targetLabel="";
        void Start() { spawn=transform.position; }
        public void ReleaseView() => SetMouseLook(false);
        void SetMouseLook(bool active)
        {
            if (!active && !ownsCursor) return;
            ownsCursor=active;
            Cursor.lockState=active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!active;
        }
        void OnDisable() { SetMouseLook(false); }
        void OnApplicationFocus(bool focused) { if (!focused) SetMouseLook(false); }
        void Update()
        {
            if(VRInteractionManager.Active || PracticeSession.Get().testMode) { SetMouseLook(false); return; }
            var room=FindAnyObjectByType<PracticeRoom>();
            if(room==null || room.Paused || room.result!=null || PracticeSession.Get().dashboard || PracticeSession.Get().loading)
            {
                targetLabel="";
                SetMouseLook(false);
                return;
            }
            if (!Application.isFocused) return;
            if (ownsCursor && !MouseLookActive) SetMouseLook(false);
            bool toggle=PracticeInput.Down(KeyCode.Tab);
            if (toggle) SetMouseLook(!MouseLookActive);
            bool strafeDrag=PracticeInput.MouseHeld(2) && (MouseLookActive || !room.PointerOverUI(PracticeInput.Pointer));
            var look = PracticeInput.Look;
            float mouseX = look.x;
            float turn=(PracticeInput.Held(KeyCode.RightArrow)?1:0)-(PracticeInput.Held(KeyCode.LeftArrow)?1:0);
            transform.Rotate(0,turn*90f*Time.deltaTime,0);
            if(!toggle && !strafeDrag && (MouseLookActive || PracticeInput.MouseHeld(1)))
            {
                transform.Rotate(0,mouseX*2.1f,0);
                pitch=Mathf.Clamp(pitch-look.y*2.1f,-65,70);
                view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
            Vector3 move=new Vector3((PracticeInput.Held(KeyCode.D)?1:0)-(PracticeInput.Held(KeyCode.A)?1:0),0,
                (PracticeInput.Held(KeyCode.W)||PracticeInput.Held(KeyCode.UpArrow)?1:0)-(PracticeInput.Held(KeyCode.S)||PracticeInput.Held(KeyCode.DownArrow)?1:0));
            var controller=GetComponent<CharacterController>();
            vertical=controller.isGrounded?-2f:Mathf.Max(-30,vertical-20*Time.deltaTime);
            Vector3 displacement=(transform.TransformDirection(Vector3.ClampMagnitude(move,1))*speed+Vector3.up*vertical)*Time.deltaTime;
            if (strafeDrag && !toggle) displacement+=transform.right*(mouseX*.08f);
            controller.Move(displacement);
            if(transform.position.y < -8) { controller.enabled=false;transform.position=spawn;controller.enabled=true; }
            targetLabel="";
            bool click=PracticeInput.MouseDown(0) && (MouseLookActive || !room.PointerOverUI(PracticeInput.Pointer));
            Ray ray=click && !MouseLookActive?view.ScreenPointToRay(PracticeInput.Pointer):new Ray(view.transform.position,view.transform.forward);
            bool clickedScenery=click && !MouseLookActive;
            var personal = room.GetComponent<TreatmentManager>();
            if (personal && personal.PointPocket(ray,click || PracticeInput.Down(KeyCode.E),
                view.transform,out var pocketLabel))
            {
                targetLabel = pocketLabel;
                return;
            }
            if(Physics.Raycast(ray,out RaycastHit hit,50f,~0,QueryTriggerInteraction.Collide))
            {
                var care=room.GetComponent<TreatmentManager>();
                if(care)
                {
                    if(PracticeInput.Down(KeyCode.Q))care.Release();
                    var tool=hit.collider.GetComponentInParent<TreatmentTool>();
                    if(tool && hit.distance<3 && !care.held)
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
                    if (care && care.held && hit.distance < 2.8f)
                        targetLabel = "Hold F  Use " + care.held.name;
                    else targetLabel=hit.distance <= 3.2f ? "E / click  Check person" : "Walk closer to check this person";
                    if(click || PracticeInput.Down(KeyCode.E)) room.Inspect(patient.patientId);
                }
            }
            else
            {
                var care = room.GetComponent<TreatmentManager>();
                if (care)
                {
                    if (PracticeInput.Down(KeyCode.Q)) care.Release();
                    care.Point(ray, null, PracticeInput.Held(KeyCode.F), Time.deltaTime);
                }
            }
            if (clickedScenery) SetMouseLook(true);
        }
    }
}
