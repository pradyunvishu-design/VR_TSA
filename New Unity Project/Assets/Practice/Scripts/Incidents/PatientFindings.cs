namespace First180.Practice
{
    // A saved observation belongs to one person at a particular time. Reviewing a record
    // away from the person cannot pull newer patient state from the simulator.
    internal sealed class PatientFindings
    {
        readonly string[] records=new string[3];
        readonly string[] savedLabels = new string[3];
        internal bool Has(int id) => (uint)id < records.Length && !string.IsNullOrEmpty(records[id]);
        internal bool Matches(int id, int inspected) => id == inspected && Has(id);
        internal string Recall(int id)
        {
            if (!Has(id))
                return "Move closer and check the person.";
            return savedLabels[id] ??= "Last check · "+records[id];
        }
        internal string Save(int id,string observation)
        {
            if ((uint)id>=records.Length || string.IsNullOrWhiteSpace(observation)) return Recall(id);
            if (records[id] != observation) savedLabels[id]=null;
            records[id]=observation;
            return observation;
        }

        // The progression describes changes to observations. It never replaces the
        // condition-specific evidence with a generic trend, or revives resolved signs.
        internal static string Describe(ScenarioDefinition scene,PatientCourse course,Encounter encounter)
        {
            if (scene==null) return "";
            if (course==null) return scene.symptoms;
            if (course.Escalated) return course.Change;
            if (scene.id==3 && encounter!=null && encounter.Has("tourniquet") && !encounter.Has("preserve"))
                return encounter.RecoveryRequired ?
                    "No fresh bleeding. The worker is pale. Staff have brought a covered package and case." :
                    "No fresh bleeding. Staff report there is no safely recovered package.";
            if (scene.id == 2 && course.PressureMaintained && !course.FreshBleeding && !course.BleedingControlled)
                return "No fresh blood is visible while the pad is held in place." +
                    (course.Stage == PatientStage.Critical ? " Their responses are weaker." : "");
            if (course.BleedingControlled && !course.Treated)
                return "No fresh blood is appearing. The worker is still pale.";
            if (course.Stage is PatientStage.Holding or PatientStage.Responding)
                return course.Change;
            if (course.Sheltered)
                return "Out of the wind. The hiker still has numb, waxy fingers."+
                    (course.Stage==PatientStage.Critical?" Their responses are weaker.":"");
            if (course.Stage is PatientStage.Declining or PatientStage.Critical)
            {
                string current=scene.id switch
                {
                    0=>"Lip swelling, rash and strained, noisy breathing.",
                    1=>"Throat grip. Cannot speak, breathe normally or cough effectively.",
                    2=>course.PressureMaintained?"The forearm dressing is soaking through. Heavy bleeding.":
                        "Blood is soaking through the sleeve over the forearm.",
                    3=>"Part of the forearm is missing. Heavy bleeding through the cover.",
                    _=>"Pale, waxy fingers. They report numbness in freezing wind."
                };
                return current+" "+course.Change;
            }
            if (course.PressureMaintained)
                return scene.id==3 ? "Part of the arm is missing. Blood is still soaking the cloth." :
                    "Fresh blood is still appearing through the forearm dressing.";
            return scene.symptoms;
        }
    }
}
