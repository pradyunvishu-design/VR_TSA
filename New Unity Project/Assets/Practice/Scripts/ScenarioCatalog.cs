using System;

namespace First180.Practice
{
    [Serializable]
    public class ScenarioDefinition
    {
        public int id;
        public string title, location, scene, normal, incident, symptoms;
        public string[] actions, instructions;
        public float timeLimit = 90f;
    }

    // Small, editable case data. These are game interactions, not clinical credentials.
    public static class ScenarioCatalog
    {
        public const string Hub = "TrainingHub";
        public static readonly ScenarioDefinition[] All =
        {
            new ScenarioDefinition {
                id=0, title="Anaphylaxis", location="Switchback Coffee", scene="Cafe_Anaphylaxis",
                normal="The café is open. People collect drinks at the counter and carry them through the reading room.",
                incident="A customer suddenly struggles to breathe after eating.",
                symptoms="A new rash, lip swelling and strained, noisy breathing. They can only manage a few words after eating.",
                actions=new[]{"safety","call","epinephrine","monitor"},
                instructions=new[]
                {
                    "Check for hazards. Ask permission to help and check breathing. The customer needs help using their own device.",
                    "Send someone to call 911 now. Help with the patient’s prescribed injector promptly, even if the caller is still busy.",
                    "If trained, confirm their prescribed device. Pull the blue cap straight off. Press the orange end against the middle outer thigh for 3 seconds after activation.",
                    "Lift straight off and check the guard. Stay with them. Recheck breathing and responsiveness until EMS takes over."
                }
            },
            new ScenarioDefinition {
                id=1, title="Obstructed Airways", location="Relay Hall", scene="Dining_ObstructedAirways",
                normal="Lunch is underway. Follow the tray line between the serving hall and the south commons.",
                incident="A diner stands up, grabs their throat and cannot speak.",
                symptoms="A diner grips their throat and nods but cannot speak, breathe normally or cough effectively.",
                actions=new[]{"safety","call","backblows","thrusts","monitor"},
                instructions=new[]
                {
                    "Check safety. Ask if they are choking. They can nod but cannot speak, breathe or cough effectively.",
                    "Have someone call 911 now. Begin care promptly. We will use controlled practice motions only.",
                    "If trained, lean them forward with support. Simulate up to five heel-of-hand blows between the shoulder blades. Stop if cleared.",
                    "Still blocked. From behind this adult, simulate up to five inward and upward thrusts above the navel. Stop if cleared.",
                    "Breathing has resumed. Stop the maneuvers and reassess until help arrives. If blockage persists, trained responders alternate sets while the person responds."
                }
            },
            new ScenarioDefinition {
                id=2, title="Traumatic Hemorrhaging", location="Parcel Exchange", scene="Road_Hemorrhaging",
                normal="A van has arrived. Walk the loading lane and parcel exchange as the crew sorts deliveries.",
                incident="A crash is heard. A worker has a serious arm wound.",
                symptoms="Blood rapidly soaks the sleeve over the forearm. The worker looks pale, feels dizzy and still responds.",
                actions=new[]{"safety","call","pressure","tourniquet","monitor"},
                instructions=new[]
                {
                    "Check the loading lane is safe. Ask permission and use a barrier for blood contact.",
                    "Send someone to call 911 and get the bleeding kit. Start safe direct pressure immediately.",
                    "Maintain firm, direct pressure over the wound using a dressing. The indicator measures your input, not how long real pressure lasts.",
                    "Bleeding persists. If trained, place the commercial trainer 2–3 inches above the wound, clear of joints. Tighten until bleeding stops, secure and note time.",
                    "Keep them warm, watch for changes and report the time. Leave the tourniquet secured for EMS."
                }
            },
            new ScenarioDefinition {
                id=3, title="Lost Limb", location="Fabrication Workshop", scene="Workshop_LostLimb",
                normal="The workshop is running. Workers move between the tool benches and the assembly floor.",
                incident="Equipment stops with a bang. A worker has an amputated forearm.",
                symptoms="A covered forearm injury with heavy bleeding. Part of the limb is missing. The worker responds. Equipment is isolated.",
                actions=new[]{"safety","call","pressure","tourniquet","preserve","monitor"},
                instructions=new[]
                {
                    "Check equipment is isolated. Ask permission and use protection for contact with blood.",
                    "Have someone call 911 and bring the bleeding kit. The injured person comes first.",
                    "Apply direct pressure over the covered wound. Keep pressure while preparing further bleeding control.",
                    "Bleeding persists. If trained, place the commercial trainer above the wound, clear of joints. Tighten until bleeding stops. Secure and note time.",
                    "Once bleeding is controlled, wrap the recovered part in a clean damp cloth, seal it in a bag and cool the bag externally. Avoid direct ice or water contact.",
                    "Keep them warm. Recheck breathing and bleeding. Report what happened and send the sealed package with EMS."
                }
            },
            new ScenarioDefinition {
                id=4, title="Frostbite", location="North Ridge", scene="Trail_Frostbite",
                normal="Hikers are arriving at the refuge. The marked trail leads out to North Ridge Lookout.",
                incident="A hiker removes a glove and notices numb, waxy fingers.",
                symptoms="The hiker is alert. Exposed fingers feel numb and look pale and waxy. The return route crosses freezing wind.",
                actions=new[]{"safety","call","shelter","protect","monitor"},
                instructions=new[]
                {
                    "Check wind exposure, permission, breathing and alertness. Look for signs of hypothermia before focusing on the hand.",
                    "Ask for a simulated rescue call on this remote trail. Move out of the wind without waiting.",
                    "Provide shelter from wind, dry insulation and room for swelling. Check the return route for refreezing risk.",
                    "Freezing exposure is likely on this route. Avoid field thawing. Separate fingers with gauze and add a loose dry dressing. Never rub.",
                    "Keep the hiker warm. Recheck alertness and breathing, and arrange prompt medical assessment. Keep the hand protected."
                }
            }
        };

        public static readonly string[] ActionIds = {
            "safety","call","epinephrine","backblows","thrusts","pressure","tourniquet","preserve","shelter","protect","monitor","water","rub","loosen"
        };
        public static readonly string[] ActionLabels = {
            "Check safety / consent / PPE","Activate simulated emergency response","Assist with prescribed epinephrine","Give up to five back blows","Give up to five abdominal thrusts","Apply direct pressure","Apply trained-use tourniquet","Bag and cool detached part","Move into shelter / dry clothing","Protect with loose dry dressings","Monitor and hand over to EMS","Offer a drink of water","Rub the cold tissue","Loosen the tourniquet"
        };
        public static string Label(string action)
        {
            int index=Array.IndexOf(ActionIds,action);
            return index>=0 ? ActionLabels[index] : action;
        }
        public static string WhyWrong(string action, int scenario = -1)
        {
            if (action == "water") return "A drink cannot treat this emergency and may be unsafe when swallowing is impaired.";
            if (action == "rub") return "Rubbing cold, numb tissue risks further injury. Protect it gently.";
            if (action == "loosen") return "Leave a secured tourniquet in place. Removing it can restart severe bleeding.";
            if (action == "backblows" || action == "thrusts")
                return scenario == 1 ? "Check whether the obstruction has cleared. Stop maneuvers when breathing returns." :
                    "Check for a severe airway obstruction before using choking maneuvers.";
            if (action == "epinephrine")
                return "Confirm severe allergic symptoms and the patient's own prescribed device. Follow its directions.";
            if (action == "preserve") return "Control life-threatening bleeding first. Never delay aid to collect a part.";
            if (action == "tourniquet") return "Check the bleeding and placement first. This trainer is for life-threatening limb bleeding.";
            if (action == "pressure") return "Check safety, locate the wound and use direct pressure for severe bleeding.";
            return "Check the patient and the urgency of the next action.";
        }
    }
}
