using UnityEngine;
using UnityEngine.XR;

namespace VrTsa.QuickTest
{
    /// <summary>
    /// Minimal OpenXR locomotion and pose tracking for the smoke-test room.
    /// Left stick moves, right stick snap-turns. No XR Interaction Toolkit required.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class QuickVRRig : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float snapTurnDegrees = 30f;

        private CharacterController characterController;
        private InputDevice leftController;
        private InputDevice rightController;
        private bool snapTurnReady = true;
        private float verticalVelocity;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            characterController.radius = 0.25f;
            characterController.height = 1.7f;
            characterController.center = new Vector3(0f, 0.85f, 0f);

            var vrCamera = head != null ? head.GetComponent<Camera>() : null;
            if (vrCamera != null)
            {
                XRDevice.DisableAutoXRCameraTracking(vrCamera, true);
            }
        }

        private void Update()
        {
            RefreshDevices();
            UpdateTrackedPose(XRNode.Head, head);
            UpdateTrackedPose(XRNode.LeftHand, leftHand);
            UpdateTrackedPose(XRNode.RightHand, rightHand);
            UpdateCapsule();
            UpdateMovement();
            UpdateSnapTurn();
        }

        private void RefreshDevices()
        {
            if (!leftController.isValid)
            {
                leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            }

            if (!rightController.isValid)
            {
                rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            }
        }

        private static void UpdateTrackedPose(XRNode node, Transform target)
        {
            if (target == null)
            {
                return;
            }

            target.localPosition = InputTracking.GetLocalPosition(node);
            target.localRotation = InputTracking.GetLocalRotation(node);
        }

        private void UpdateCapsule()
        {
            if (head == null)
            {
                return;
            }

            float height = Mathf.Clamp(head.localPosition.y, 1f, 2f);
            characterController.height = height;
            characterController.center = new Vector3(head.localPosition.x, height * 0.5f, head.localPosition.z);
        }

        private void UpdateMovement()
        {
            Vector2 axis = Vector2.zero;
            leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out axis);

            Vector3 forward = head != null ? Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized : transform.forward;
            Vector3 right = head != null ? Vector3.ProjectOnPlane(head.right, Vector3.up).normalized : transform.right;
            Vector3 horizontal = (forward * axis.y + right * axis.x) * moveSpeed;

            if (characterController.isGrounded)
            {
                verticalVelocity = -0.5f;
            }
            else
            {
                verticalVelocity += Physics.gravity.y * Time.deltaTime;
            }

            Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
            characterController.Move(velocity * Time.deltaTime);
        }

        private void UpdateSnapTurn()
        {
            Vector2 axis = Vector2.zero;
            rightController.TryGetFeatureValue(CommonUsages.primary2DAxis, out axis);

            if (Mathf.Abs(axis.x) < 0.35f)
            {
                snapTurnReady = true;
                return;
            }

            if (!snapTurnReady)
            {
                return;
            }

            float direction = Mathf.Sign(axis.x);
            Vector3 pivot = head != null ? head.position : transform.position;
            transform.RotateAround(pivot, Vector3.up, direction * snapTurnDegrees);
            snapTurnReady = false;
        }
    }
}
