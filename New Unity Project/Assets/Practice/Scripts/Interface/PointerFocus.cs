using System;
using System.Numerics;

namespace First180.Practice
{
    // Local plane coordinates in canvas pixels. The front faces -Z.
    internal static class PanelPoint
    {
        // A near person can project onto a side card from the other hand.
        // Prefer that foreground target when the headset points at it and
        // the card contact is substantially farther from the view centre.
        internal static bool PreferReach(Vector3 forward,Vector3 near,Vector3 card)
        {
            if (!(near.LengthSquared()>.0004f && near.LengthSquared()<1.35f*1.35f &&
                card.LengthSquared()>near.LengthSquared()+.01f)) return false;
            float alignment=Vector3.Dot(forward,Vector3.Normalize(near));
            return alignment>.954f && alignment>Vector3.Dot(forward,Vector3.Normalize(card))+.018f;
        }

        internal static bool Hit(Vector3 origin,Vector3 direction,float width,float height,out Vector2 point)
        {
            point=default;
            if (!(origin.Z<0f && direction.Z>1e-6f && float.IsFinite(direction.Z) && width>0 && height>0)) return false;
            float scale=-origin.Z/direction.Z;
            float x=origin.X+direction.X*scale;
            float y=origin.Y+direction.Y*scale;
            if (!(Math.Abs(x)<=width*.5f && Math.Abs(y)<=height*.5f)) return false;
            point=new Vector2(x,y);
            return true;
        }
    }

    // Any trigger or grip pressed on a modal control stays reserved until released.
    // A pre-existing held gesture is still sampled, even while pointing at a caption.
    internal struct PointerFocus
    {
        int masked,gripping;
        internal bool Captured(int index) => (masked & (1<<index))!=0;
        internal bool Busy(int index) => ((masked|gripping) & (1<<index))!=0;
        internal void Update(int index,bool menu,bool trigger,bool down,bool grip,bool grab)
        {
            int bit=1<<index;
            // If the menu disappears during a click, a second input that
            // overlaps the click must not become a world gesture on release.
            bool reserve=menu || Busy(index);
            if (!trigger) masked&=~bit;
            else if (reserve && down) masked|=bit;
            if (!grip) gripping&=~bit;
            else if (reserve && grab) gripping|=bit;
        }
        internal void Cancel(int index)
        {
            masked&=~(1<<index);
            gripping&=~(1<<index);
        }
    }
}
