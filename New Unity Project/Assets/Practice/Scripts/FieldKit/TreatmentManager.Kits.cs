using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        readonly ResponseKit[] kits = new ResponseKit[2];
        public ResponseKit Kit(int i) => (uint)i < (uint)kits.Length ? kits[i] : null;

        public void InstallCases(PracticeRoom room)
        {
            if (!room || room.scenarioId < 0) return;
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
            {
                if (root.name != "Location art") continue;
                PutOnTray(room, 0, root.transform.Find("Response cart"));
                PutOnTray(room, 1, root.transform.Find("South concourse/South response station/Response cart"));
            }
            if (!room.TryGetComponent<WorldSignAtlas>(out var signs) || signs.signs == null) return;
            foreach (var sign in signs.signs)
                if (sign && sign.name == "Equipment label" && sign.text.Replace('\n', ' ') == "Assessment scanner")
                    sign.text = "Observation\ncard";
            signs.Refresh();
        }

        internal ResponseKit InstallDemonstrator(PracticeRoom hub,Transform counter)
        {
            if (!hub || hub.scenarioId>=0 || !counter || kits[0]) return kits[0];
            room=hub;
            kits[0]=ResponseKit.Install(hub,counter,new Vector3(-.165f,.882f,-.138f),0);
            return kits[0];
        }

        public void PutOnTray(PracticeRoom room, int index, Transform cart)
        {
            if (!cart || (uint)index >= (uint)kits.Length || kits[index]) return;
            var top = cart.Find("Instrument worktop");
            if (!top) return;
            // The only vacant berth shared by all ten original carts faces the other approach.
            Vector3 where = top.localPosition + new Vector3(.85f, .5f * top.localScale.y + .002f, .65f);
            kits[index] = ResponseKit.Install(room, cart, where, 180f);
        }

        public bool RequestSupplies(CrowdBystander helper)
        {
            if (!helper) return false;
            float Distance(ResponseKit k) => k && k.CanSend
                ? (k.transform.position - helper.transform.position).sqrMagnitude : float.PositiveInfinity;
            int i = Distance(kits[0]) <= Distance(kits[1]) ? 0 : 1;
            return (kits[i] && kits[i].Request(helper)) || (kits[1-i] && kits[1-i].Request(helper));
        }

        public void InterruptGrip(int index)
        {
            StopPouch(index);
            foreach (var kit in kits) if (kit) kit.Interrupt(index);
        }

        public bool TryLid(int index, Transform hand, bool squeezed, bool pressed)
        {
            if (!hand) return false;
            Vector3 tip = hand.position + hand.forward * .087f;
            foreach (var kit in kits)
                if (kit && kit.Hand == index)
                    return kit.Manipulate(index, tip, squeezed, pressed);
            if (!pressed) return false;
            foreach (var kit in kits)
                if (kit && kit.Manipulate(index, tip, squeezed, pressed)) return true;
            return false;
        }
    }
}
