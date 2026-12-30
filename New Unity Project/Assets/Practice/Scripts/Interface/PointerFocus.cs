using System;
using System.Numerics;

namespace First180.Practice
{
    // Local plane coordinates in canvas pixels. The front faces -Z.
    internal static class PanelPoint
    {
        internal static bool Hit(Vector3 origin,Vector3 direction,float width,float height,out Vector2 point)
        {
            point=default;
            if (!(origin.Z<0f && direction.Z>1e-6f)) return false;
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
            if (!trigger) masked&=~bit;
            else if (menu && down) masked|=bit;
            if (!grip) gripping&=~bit;
            else if (menu && grab) gripping|=bit;
        }
        internal void Cancel(int index)
        {
            masked&=~(1<<index);
            gripping&=~(1<<index);
        }
    }
}
