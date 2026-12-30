using System;

namespace First180.Practice
{
    // Same snapshot feeds movement, the conversation control and both hands.
    // No keyboard fallback can synthesize a headset grip.
    internal readonly struct HandInput
    {
        internal readonly bool tracked,trigger,grip,lower,upper,menu,stick;
        internal readonly float x,y;
        internal HandInput(bool tracked,bool trigger=false,bool grip=false,bool lower=false,bool upper=false,
            bool menu=false,bool stick=false,float x=0,float y=0)
        {
            this.tracked=tracked && float.IsFinite(x) && float.IsFinite(y);
            this.trigger=trigger;
            this.grip=grip;
            this.lower=lower;
            this.upper=upper;
            this.menu=menu;
            this.stick=stick;
            this.x=Math.Clamp(x,-1f,1f);
            this.y=Math.Clamp(y,-1f,1f);
        }
        internal bool AtRest=>x*x+y*y<=.22f*.22f;
        internal bool Neutral=>!(trigger || grip || lower || upper || menu || stick) && AtRest;
    }

    internal sealed class ControllerLayout
    {
        const float Hold=.36f;
        readonly HandInput[] prior=new HandInput[2], current=new HandInput[2];
        internal int Ready { get; private set; }
        internal int Talk { get; private set; }
        internal bool Lost { get; private set; }
        internal bool Solo { get; private set; }
        internal bool Pause { get; private set; }
        internal bool Recall { get; private set; }
        internal bool Aim { get; private set; }
        internal bool Land { get; private set; }
        internal int TravelSide { get; private set; }
        internal int Turn { get; private set; }
        internal float Forward { get; private set; }
        internal float Across { get; private set; }
        internal HandInput this[int index]=>current[index];
        internal bool Usable(int side)=>(Ready & (1<<side))!=0;
        bool navigation,primed;
        float clicked;
        int owner=-1, suppressedUpper, cargo;
        bool cancelled;
        internal bool Operate(int index)=>Usable(index) && current[index].upper && (suppressedUpper & (1<<index))==0;

        void Outputs()
        {
            Talk=Turn=0;
            Lost=Pause=Recall=Aim=Land=false;
            Forward=Across=0;
            TravelSide=-1;
        }

        internal void Reset()
        {
            Outputs();
            Ready=suppressedUpper=0;
            Solo=navigation=primed=false;
            owner=-1;
            current[0]=current[1]=prior[0]=prior[1]=default;
        }

        void Read(int side,HandInput input)
        {
            int bit=1<<side;
            prior[side]=current[side];
            if (!input.tracked)
            {
                Lost|=Usable(side);
                Ready&=~bit;
            }
            else if (input.Neutral) Ready|=bit;
            current[side]=Usable(side)?input:default;
            if (current[side].lower) Talk|=bit;
        }

        internal void Poll(HandInput left,HandInput right,float dt,bool blocked,bool assist,int holding,
            bool canTravel,bool walking,bool anchored=false)
        {
            int before=Ready;
            Outputs();
            Read(0,left);
            Read(1,right);
            if (Lost || Ready==0)
            {
                navigation=primed=false;
                owner=-1;
                Talk=0;
                return;
            }
            left=current[0];
            right=current[1];
            if (holding<0) Solo=Ready!=3;
            if (before!=Ready)
            {
                navigation=primed=false;
                owner=-1;
            }
            for (int i=0;i<2;++i)
            {
                HandInput old=prior[i], now=current[i];
                if (!now.upper) suppressedUpper&=~(1<<i);
                else if (blocked || holding!=i) suppressedUpper|=1<<i;
                if (now.menu && !old.menu) Pause=true;
                if (now.upper && !old.upper && (blocked || holding!=i && !now.grip)) Recall=true;
                if (now.stick && !old.stick && owner<0)
                {
                    owner=i;
                    clicked=0;
                    cargo=holding;
                    cancelled=false;
                }
            }
            if (Pause || Recall) { owner=-1; navigation=false; return; }

            // A quick thumbstick click pauses on either hand. A distinct hold
            // shows a destination. Only release of an already shown target lands.
            if (owner>=0)
            {
                navigation=false;
                bool sameGrip=cargo==holding && left.grip==(holding==0) && right.grip==(holding==1);
                cancelled|=!canTravel || blocked || !sameGrip || left.trigger || right.trigger ||
                    Talk!=0 || left.upper || right.upper;
                bool clear=!cancelled;
                if (current[owner].stick)
                {
                    clicked+=float.IsFinite(dt) ? Math.Clamp(dt,0,.1f) : 0;
                    if (clicked>=Hold)
                    {
                        if (!clear) { owner=-1; return; }
                        Aim=true;
                        TravelSide=owner;
                    }
                }
                else
                {
                    Pause=clicked<Hold;
                    Land=!Pause && clear;
                    TravelSide=Land?owner:-1;
                    owner=-1;
                }
                return;
            }

            // Walking with an idle object is useful. Suppress unintended snap
            // turns and movement while picking up, operating or making contact.
            bool changedGrip=left.grip!=(holding==0) || right.grip!=(holding==1);
            bool working=holding>=0 && (left.trigger || right.trigger || left.upper || right.upper);
            if (blocked || changedGrip || working || anchored) { navigation=false; return; }
            // Never walk or turn on a tilted stick left over from another input context.
            if (!navigation)
            {
                if (left.AtRest && right.AtRest) navigation=primed=true;
                return;
            }
            bool single=assist || Solo;
            var same=left.x*left.x+left.y*left.y > right.x*right.x+right.y*right.y ? left : right;
            float x=single ? same.x : right.x;
            if (Math.Abs(x)<.28f) primed=true;
            bool lateral=single && Math.Abs(x)>Math.Abs(same.y);
            if (primed && Math.Abs(x)>.72f && (!single || lateral))
            {
                Turn=Math.Sign(x);
                primed=false;
            }
            if (!walking || lateral || Turn!=0) return;
            float u=single?0:left.x, v=single?same.y:left.y;
            float length=MathF.Sqrt(u*u+v*v);
            if (length<=.20f) return;
            float scale=Math.Min(1,(length-.20f)/.80f)/length;
            Across=u*scale;
            Forward=v*scale;
        }
    }
}
