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
            0 => "Switchback Coffee. Walk the floor. I'll hold this side of the aisle — watch the counter and reading room, not me.",
            1 => "Relay Hall. Follow the tray line. I'll stay off your working side while you read how people move.",
            2 => "Parcel Exchange. Walk the loading lane. I'll keep to your left. Watch the crew, not the robot.",
            3 => "Fabrication Workshop. I'll hover off the benches. Walk the floor and watch how the work actually runs.",
            4 => "North Ridge. I'll hold the lee side of the path. Walk the refuge, then look out along the marked trail.",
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
                    1 => "Walk up, look, and ask before you touch. I'll stay out of the working lane.",
                    _ => "Ask for the last step if you need it. Watch the person, not me. I will not name the condition."
                };
            }
            return topic switch
            {
                0 => string.IsNullOrEmpty(location) ? Opening(scenario) : location + " Walk it. I stay off to the side.",
                1 => "Look for a change in breathing, movement or appearance. Don't wait for someone to announce it.",
                _ => "Ask me if you want another look at the room. I will not hover in your face or do the work."
            };
        }

        internal static bool Allowed(bool certification, bool presenting) => !certification && !presenting;
    }
}
