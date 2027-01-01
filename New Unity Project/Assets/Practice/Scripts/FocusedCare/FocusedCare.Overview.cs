using UnityEngine;

namespace First180.Practice
{
    public sealed partial class FocusedCare
    {
        const float OverviewTime = .68f;
        static readonly KeyCode[] SkipKeys =
        {
            KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.I, KeyCode.K,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.E, KeyCode.F, KeyCode.R, KeyCode.Q, KeyCode.V, KeyCode.H, KeyCode.Tab,
            KeyCode.T, KeyCode.C, KeyCode.Escape, KeyCode.Return, KeyCode.Space
        };

        float overview;
        int enteredFrame;
        Vector3 offset;
        Camera preview;
        bool shifted;

        void BeginOverview()
        {
            if (!eye || room.Assessment || session.testMode || session.reducedMotion ||
                VRInteractionManager.Active || eye.stereoEnabled || care.held || care.Checking ||
                (room.Talk && room.Talk.OwnsInput)) return;
            Transform pose = eye.transform;
            Vector3 back = Vector3.ProjectOnPlane(-pose.forward, Vector3.up).normalized;
            Vector3 toward = room.patients[Patient].transform.position - pose.position;
            toward.y = 0;
            if (Vector3.Dot(toward.normalized, -back) < .8f) return;
            offset = back * .56f + Vector3.up * .19f;
            float radius = Mathf.Max(.19f, eye.nearClipPlane * 1.6f);
            // The player capsule normally encloses the camera. Ignore only that body.
            foreach (var obstacle in Physics.OverlapCapsule(pose.position, pose.position + offset, radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!(obstacle is CharacterController && pose.IsChildOf(obstacle.transform))) return;
            preview = eye;
            enteredFrame = Time.frameCount;
            overview = OverviewTime;
            Camera.onPreCull += BeforeRender;
            Camera.onPostRender += AfterRender;
        }

        void UpdateOverview()
        {
            if (!preview || Time.frameCount == enteredFrame) return;
            // A selection click can still be held from the previous frame. A new
            // press or movement immediately takes precedence over this view.
            overview -= Time.unscaledDeltaTime;
            if (overview <= 0 || preview != eye || session.reducedMotion || VRInteractionManager.Active ||
                preview.stereoEnabled || care.held || care.Checking || (room.Talk && room.Talk.OwnsInput) ||
                PracticeInput.MouseDown(0) || PracticeInput.MouseHeld(1) || PracticeInput.MouseHeld(2) ||
                PracticeInput.Look.sqrMagnitude > .0001f)
            {
                StopOverview();
                return;
            }
            foreach (var key in SkipKeys) if (PracticeInput.Held(key)) { StopOverview(); return; }
        }

        // Render a wider establishing view, without moving the avatar, listener,
        // controller origins or the camera used for gameplay ray tests.
        void BeforeRender(Camera current)
        {
            if (!current || current != preview || !Active || VRInteractionManager.Active || current.stereoEnabled) return;
            float t = overview / OverviewTime;
            float arc = Mathf.Sin(t * Mathf.PI);
            var pose = current.transform;
            var down = Quaternion.AngleAxis(arc * arc * 5f, pose.right);
            var world = Matrix4x4.TRS(pose.position + offset * (arc * arc), down * pose.rotation, Vector3.one);
            current.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1, 1, -1)) * world.inverse;
            shifted = true;
        }

        void AfterRender(Camera current)
        {
            if (!shifted || !current || current != preview) return;
            current.ResetWorldToCameraMatrix();
            shifted = false;
        }

        void StopOverview()
        {
            if (overview == 0 && ReferenceEquals(preview, null)) return;
            Camera.onPreCull -= BeforeRender;
            Camera.onPostRender -= AfterRender;
            AfterRender(preview);
            shifted = false;
            preview = null;
            overview = 0;
        }
    }
}
