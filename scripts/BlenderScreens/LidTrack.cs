using System;
using System.Globalization;
using First180.Practice;

// Sample the assisted opening path. The Unity adapter owns controller poses and sound.
internal static class LidTrack
{
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var lid = new KitMechanism();
        if (!lid.Toggle(false)) throw new Exception("Lid refused to start");
        int i=0;
        do
        {
            if (lid.CanTake) throw new Exception("Early access");
            Console.WriteLine((KitMechanism.Arc * lid.Fraction).ToString("R"));
            if (++i > 60) throw new Exception("Lid did not seat");
        } while (!lid.Advance(1f/60f));
        if (!lid.CanTake) throw new Exception("No access at final frame");
        Console.WriteLine((KitMechanism.Arc * lid.Fraction).ToString("R"));
    }
}
