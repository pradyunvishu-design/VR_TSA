using First180.Practice;

static partial class PulseTests
{
    static void InputOwner()
    {
        for (int sequence=0; sequence<1<<16; ++sequence)
        {
            DesktopFocus owner=default;
            bool locked=false, useBefore=false;
            for(int i=0;i<4;++i)
            {
                int frame=(sequence>>(4*i)) & 15;
                bool modal=(frame&1)!=0, usingTool=(frame&2)!=0,
                    other=(frame&4)!=0, lost=(frame&8)!=0;
                if (lost) { owner.Interrupt(); locked=true; useBefore=false; }
                bool world=owner.AllowsWorld(modal,usingTool,other);
                Check(!modal || !world,"Menu leak");
                Check(!locked || !usingTool && !other || !world,"Held controls resumed after a menu");
                Check(!owner.Carry || (!world && usingTool && useBefore),"Unowned trigger started");
                if (!modal && !usingTool && !other) Check(world,"Failed to return neutral");
                locked=!world;
                useBefore=world?usingTool:useBefore && usingTool;
            }
        }
        DesktopFocus contact=default;
        Check(contact.AllowsWorld(false,true,false),"Contact");
        for (int i=0;i<60;i++)
            Check(!contact.AllowsWorld(i<20,true,i<25) && contact.Carry,"Already held pressure");
        Check(!contact.AllowsWorld(true,false,true) && !contact.Carry,"Release while talking");
        Check(!contact.AllowsWorld(false,true,false) && !contact.Carry,"No new press");
        Check(contact.AllowsWorld(false,false,false),"Returned");
        Check(contact.AllowsWorld(false,true,false),"New pressure");
        Check(!contact.AllowsWorld(true,true,false,true),"Already active pressure");
        Check(!contact.AllowsWorld(false,true,true,true),"Dialog button still down");
        Check(contact.AllowsWorld(false,true,false,true),"Preserve pressure and re-enable deliberate handoff");
        contact.Interrupt();
        Check(!contact.AllowsWorld(false,true,false,true),"Tracking loss prevents hold carry-over");
    }
}
