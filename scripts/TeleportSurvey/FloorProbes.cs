using System;
using System.Globalization;
using System.Numerics;
using First180.Practice;

// Stream one labelled support sample at a time through the production policy.
// No engine API, physics stub, or duplicate floor whitelist.
internal static class FloorProbes
{
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            var values = line.Split('\t');
            var point = new Vector3(float.Parse(values[2]), float.Parse(values[3]), float.Parse(values[4]));
            int id = int.Parse(values[0]);
            var support = LandingPolicy.Allows(id, values[1], point);
            bool clear = values[5] != "centre" || LandingPolicy.ExhibitsClear(id, point, .25f);
            Console.Write(!support ? '0' : !clear ? 'x' : '1');
        }
    }
}
