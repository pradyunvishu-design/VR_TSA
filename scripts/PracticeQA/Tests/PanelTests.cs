using System;
using System.Numerics;
using First180.Practice;

static partial class PulseTests
{
    static void PersonalPanels()
    {
        // Left hand crosses the user's midline toward a chest at 60 cm.
        // Extrapolating the same ray reaches a button on the side panel.
        var chest=new Vector3(0,-.282f,.6f);
        var hand=new Vector3(-.18f,-.3f,.25f);
        var card=hand+4.8f*(chest-hand);
        Check(PanelPoint.PreferReach(Vector3.Normalize(chest),chest,card),"Foreground chest");
        Check(!PanelPoint.PreferReach(Vector3.Normalize(card),chest,card),"Intentional button");
        Check(!PanelPoint.PreferReach(Vector3.Normalize(chest),chest*3,card),"Blocked by distant object");
        Check(!PanelPoint.PreferReach(Vector3.UnitZ,Vector3.Zero,card),"Missing hit");
        int rays=0;
        foreach(int side in new[]{-1,1})
        foreach(float y in new[]{1.20f,1.60f,1.65f})
        foreach(float turn in new[]{-23f,-32f,-42f,23f,32f,42f})
        foreach(float depth in new[]{.15f,.30f,.55f})
        foreach(float drop in new[]{-.16f,-.38f})
        {
            const float scale=.00131f, w=624,h=714;
            var yaw=Quaternion.CreateFromAxisAngle(Vector3.UnitY,turn*MathF.PI/180);
            var eye=new Vector3(0,y,0);
            var origin=eye+new Vector3(.20f*side,drop,depth);
            var centre=eye+Vector3.Transform(new Vector3(0,-.04f,1.49f),yaw);
            var inverse=Quaternion.Inverse(yaw);
            var local=Vector3.Transform(origin-centre,inverse)/scale;

            void Sample(float x,float top,float width,float height)
            {
                foreach(float tx in new[]{.1f,.5f,.9f})
                foreach(float ty in new[]{.1f,.5f,.9f})
                {
                    Vector2 expected=new Vector2(x+tx*width-w/2,h/2-top-ty*height);
                    var target=centre+Vector3.Transform(new Vector3(expected*scale,0),yaw);
                    var direction=Vector3.Transform(Vector3.Normalize(target-origin),inverse)/scale;
                    Check(PanelPoint.Hit(local,direction,w,h,out var at) &&
                        Vector2.Distance(expected,at)<.002f,"Personal controls missed the actual target");
                    rays++;
                }
            }
            for(int i=0;i<12;i++) Sample(20+196*(i%3),172+108*(i/3),189,100);
            for(int i=0;i<7;i++) Sample(18,102+72*i,588,66);
            Sample(478,13,128,64);
            Sample(18,622,286,70);
            Sample(310,622,296,70);
        }
        foreach(var dir in new[]{-Vector3.UnitZ,Vector3.UnitY,new Vector3(float.NaN),
            new Vector3(0,0,float.PositiveInfinity),Vector3.UnitX*2000+Vector3.UnitZ,Vector3.UnitY*2000+Vector3.UnitZ})
            Check(!PanelPoint.Hit(-Vector3.UnitZ,dir,624,714,out _),"Off-surface input routed");
        for(int i=0;i<2;i++)
        {
            var f=new PointerFocus();
            f.Update(i,true,true,false,true,false);
            Check(!f.Busy(i),"Existing grip or pressure was interrupted");
            f.Update(i,true,true,true,false,false);
            Check(f.Captured(i) && !f.Captured(1-i),"Inputs mixed between hands");
            f.Update(i,false,true,false,false,false);
            Check(f.Captured(i),"Menu press leaked through to the scene");
            f.Update(i,false,false,false,false,false);
            Check(!f.Busy(i),"Trigger stuck");
            f.Update(i,true,false,false,true,true);
            Check(f.Busy(i) && !f.Captured(i),"Menu grip leaked");
            f.Update(i,false,true,true,true,false);
            f.Update(i,false,true,false,false,false);
            Check(f.Captured(i) && !f.Busy(1-i),"Overlapping trigger leaked when the menu grip ended");
            f.Update(i,false,false,false,true,true);
            Check(f.Busy(i) && !f.Captured(i),"Fresh grip leaked during release of a captured trigger");
            f.Update(i,false,false,false,false,false);
            Check(!f.Busy(i),"Release both controls restores world input");
            f.Update(i,false,true,true,true,true);
            Check(!f.Busy(i),"Clean world gesture swallowed");
            f.Update(i,true,true,true,false,false);
            f.Cancel(i);
            Check(!f.Busy(i),"Lost controller did not reset");
        }
        Console.WriteLine("PASS "+rays+" personal panel rays with seated and standing origins, both hands and six placements");
    }
}
