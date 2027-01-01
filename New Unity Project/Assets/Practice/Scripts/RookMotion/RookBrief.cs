using System;

namespace First180.Practice
{
    // Field instructor, not a chatbot. ROOK briefs the place, then waits off
    // the working side until asked. Never names a diagnosis or the next treatment.
    internal static class RookBrief
    {
        internal const int Topics = 3;

        internal static string Opening(int scenario) => scenario switch
        {
            0 => "Follow the arrows into the café. Watch customers as they pick up their drinks.",
            1 => "Follow the arrows into Relay Hall. Look along the lunch line and between the tables.",
            2 => "Stay in the marked walking lane. Watch the crew as they sort parcels.",
            3 => "Take the aisle between the benches. Watch how the team uses the machines.",
            4 => "Follow the markers toward the refuge. Watch how each hiker moves.",
            _ => ""
        };

        internal static string Topic(int scenario, int beat, bool emergency, string location)
        {
            if ((uint)scenario >= 5) return "";
            int topic = ((beat % Topics) + Topics) % Topics;
            if (emergency)
            {
                return topic switch
                {
                    0 => "Something in the room changed. Watch breathing, movement and skin. Check who needs help first.",
                    1 => "Approach the person and ask what happened before you touch them.",
                    _ => "If you need the last step repeated, ask again. I will not name the condition for you."
                };
            }
            return topic switch
            {
                0 => string.IsNullOrEmpty(location) ? Opening(scenario) : location,
                1 => "Look for a change in breathing, movement or appearance. Don't wait for someone to announce it.",
                _ => "Find a response cart as you explore. You may need to come back for supplies."
            };
        }

        internal static bool Allowed(bool certification, bool presenting) => !certification && !presenting;
    }
}
