using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        internal bool SupportDiner { get; set; }
        internal float DinerContact { get; set; }
    }

    public sealed partial class PulseCastActor
    {
        public float DinerBend { get; private set; }
        internal Vector3 DinerUp => (Bone("Neck").position - hips.position).normalized;
        internal Vector3 DinerFront => Vector3.Cross(Vector3.Cross(Vector3.up,Facing),DinerUp).normalized;
        internal Vector3 DinerBrace => chest.position + DinerFront * (.083f * standingHeight);

        // Pose relative to the authored breathing and distress, once per retargeted frame.
        // Keep the foot chain planted. The anatomical sites are fitted after this pass.
        void PositionDiner(float dt)
        {
            var leftLeg = Bone("Thigh_L");
            var rightLeg = Bone("Thigh_R");
            var left = new Pose(leftLeg.position,leftLeg.rotation);
            var right = new Pose(rightLeg.position,rightLeg.rotation);
            DinerBend = Mathf.MoveTowards(DinerBend, room.SupportDiner && !condition.treated ? 1f : 0f, 1.65f*dt);
            Vector3 axis = Vector3.Cross(Vector3.up,Facing).normalized;
            var up = DinerUp;
            float current = Mathf.Atan2(Vector3.Dot(up,Facing),Vector3.Dot(up,Vector3.up)) * Mathf.Rad2Deg;
            float engagement = Mathf.SmoothStep(0f,1f,DinerBend);
            float stand = !room.SupportDiner && room.encounter.Has("backblows") && !condition.treated ? 1f : 0f;
            float correction = (78f - current) * engagement - current * (1f - engagement) * stand;
            float impulse = room.DinerContact;
            room.DinerContact = Mathf.MoveTowards(impulse, 0f, dt * 4.8f);
            float reaction = Mathf.Sin(Mathf.PI * Mathf.Abs(impulse)) * Mathf.Sign(impulse);
            hips.rotation = Quaternion.AngleAxis(correction + 2.2f * reaction,axis) * hips.rotation;
            leftLeg.SetPositionAndRotation(left.position,left.rotation);
            rightLeg.SetPositionAndRotation(right.position,right.rotation);
        }
    }
}
