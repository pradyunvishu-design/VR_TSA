using System;

namespace First180.Practice
{
    // Completely local rehearsal keypad. No number or location ever leaves this object.
    internal sealed class PracticeDial
    {
        public enum Mode { Closed, Keypad, ShareLocation }
        public Mode Page { get; private set; }
        public bool Open => Page!=Mode.Closed;
        public bool Wrong { get; private set; }
        public string Display {get;private set;}="";
        public void Close()
        {
            Page=Mode.Closed;
            Display="";
            Wrong=false;
        }
        public bool Start(bool incident,bool connected)
        {
            Close();
            if (!incident || connected) return false;
            Page=Mode.Keypad;
            return true;
        }
        public bool Key(int number)
        {
            if (Page!=Mode.Keypad || (uint)number>9) return false;
            if (Wrong) { Display=""; Wrong=false; }
            if (Display.Length>=3) return false;
            Display+=(char)('0'+number);
            return true;
        }
        public void Undo()
        {
            if (Page!=Mode.Keypad) return;
            Wrong=false;
            if (Display.Length>0) Display=Display.Substring(0,Display.Length-1);
        }
        public bool Dial()
        {
            if (Page!=Mode.Keypad) return false;
            Wrong=Display!="911";
            if (!Wrong) Page=Mode.ShareLocation;
            return !Wrong;
        }
        public bool Confirm(bool incident,bool connected)
        {
            if (Page!=Mode.ShareLocation || !incident || connected) return false;
            Close();
            return true;
        }
    }
}
