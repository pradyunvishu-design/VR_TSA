using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // A portable filing rack on the near sorting carton. The guarded reader and the
    // staff trolley run independently of the two paper slips on the pedestrian side.
    [DefaultExecutionOrder(470)] // Read the handcart after the shared walking and grip poses.
    public sealed class ParcelActivity : ScenarioLayer
    {
        const float PocketOffset = .121f;
        const float RowPitch = 81f * 1.606f / 551f; // Dock plan artwork in parcel_print.py
        static readonly Quaternion RackRotation = Quaternion.Euler(36f, -52f, 0f);
        static readonly Vector3 RackHinge = new Vector3(0f, .804f, -18.50f)
            + Quaternion.Euler(0f, -52f, 0f) * new Vector3(0f, 0f, -.128f);

        readonly Transform[] slips = new Transform[2];
        readonly GameObject[] pockets = new GameObject[2];
        readonly ScenarioProp[] fileControls = new ScenarioProp[2];
        internal ScenarioProp IntroControl => fileControls[currentBay];
        internal bool IntroDone { get; private set; }
        internal bool IntroMismatch { get; private set; }
        readonly List<Transfer> transfers = new List<Transfer>(13);
        Transform routeIndex, trolley, spindle;
        float lastCartX, jostledAt = -1f;
        bool rolling;
        Vector3 slipOrigin, firstRow;
        float row, destinationRow, nextGlance;
        int currentBay, slipsLeft, selectedBay, clerkIndex;
        float slipStarted;
        bool slipMoving, cartEast;
        System.Random random;
        Transform[] schedules;

        protected override void OnSetup()
        {
            Transform finishes = null;
            foreach (var root in Room.gameObject.scene.GetRootGameObjects())
                if (root.name == "Location art") finishes = root.transform.Find("Venue finishes");
            if (!finishes || !finishes.gameObject.activeInHierarchy) return;

            MeshRenderer pallet = null;
            foreach (var mesh in finishes.GetComponentsInChildren<MeshRenderer>())
            {
                if (mesh.name == "Sorting pallet and floor scale") pallet = mesh;
                if (mesh.name.StartsWith("Loop East ", System.StringComparison.Ordinal))
                    transfers.Add(new Transfer(mesh, true));
                else if (mesh.name.StartsWith("Loop Bridge ", System.StringComparison.Ordinal))
                    transfers.Add(new Transfer(mesh, false));
            }
            if (!pallet) return;
            random = new System.Random(Visit.seed ^ 0x525637);
            trolley = Room.transform.Find("Loading lane parcel trolley");
            if (trolley)
            {
                lastCartX = trolley.position.x;
                cartEast = lastCartX > 2.316f;
            }
            InstallRack(pallet, finishes);

            // The office monitor and two check-in monitors face their existing seated staff.
            schedules = new[]
            {
                Schedule(-9.626f, -6.195f), Schedule(1.154f, -25.610f), Schedule(-1.112f, -25.586f)
            };
            clerkIndex = random.Next(schedules.Length);
            nextGlance = .6f;
        }

        void InstallRack(MeshRenderer pallet, Transform finishes)
        {
            var asset = Resources.Load<GameObject>("ParcelDispatch/RiversideFile");
            if (!asset || !asset.transform.Find("North Ridge slip") ||
                !asset.transform.Find("Relay Hall slip") || !asset.transform.Find("Dispatch folio")) return;

            // Both models use the same exporter, survey points and import settings. Reuse
            // the venue's validated metre scale and handedness, including mirrored imports.
            var source = pallet.transform.parent;
            var mount = new GameObject("Dispatch artwork").transform;
            mount.SetParent(Contents, false);
            mount.localScale = finishes.localScale;
            var model = Instantiate(asset, mount, false).transform;
            model.localPosition = source.localPosition;
            model.localRotation = source.localRotation;
            model.localScale = source.localScale;
            foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
            {
                mesh.sharedMaterial = pallet.sharedMaterial;
                mesh.shadowCastingMode = ShadowCastingMode.Off;
                mesh.lightProbeUsage = LightProbeUsage.Off;
                mesh.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            var docket = model.Find("Trolley docket");
            if (docket && trolley)
            {
                spindle = new GameObject("Manifest pivot").transform;
                spindle.SetParent(Contents, false);
                // Preserve the imported axes and scale. Only our clip follows the shared cart.
                docket.SetParent(spindle, true);
                FollowCart();
            }
            else if (docket) docket.gameObject.SetActive(false);

            routeIndex = model.Find("Route index");
            if (routeIndex) firstRow = routeIndex.position;
            slips[0] = model.Find("North Ridge slip");
            slips[1] = model.Find("Relay Hall slip");
            slipOrigin = slips[0].position;
            currentBay = random.Next(2);
            slipsLeft = 2;
            slips[currentBay].position = slipOrigin + RackRotation * Vector3.back * .006f;
            for (int i = 0; i < 2; ++i)
            {
                int bay = i;
                var pocket = new GameObject("Receiving pocket 0" + (i + 1));
                pocket.transform.SetParent(Contents, false);
                pocket.transform.SetPositionAndRotation(RackHinge + RackRotation * new Vector3(PocketX(i), .082f, -.035f), RackRotation);
                var shape = pocket.AddComponent<BoxCollider>();
                shape.size = new Vector3(.222f, .108f, .012f);
                shape.isTrigger = true;
                fileControls[i] = Interactable(shape, "File slip in 0" + (i + 1), () => FileSlip(bay), 2.1f);
                pockets[i] = pocket;
            }
        }

        static float PocketX(int bay) => bay == 0 ? -PocketOffset : PocketOffset;

        void FileSlip(int bay)
        {
            if (Emergency || slipMoving || slipsLeft == 0) return;
            selectedBay = bay;
            slipStarted = Age;
            slipMoving = true;
            // A second hand can select the other pocket in the same frame.
            EnablePockets(false);
            Cue("parcel.paper_lift", RackHinge + RackRotation * new Vector3(0f, .257f, -.012f));
        }

        void EnablePockets(bool active)
        {
            foreach (var pocket in pockets)
                if (pocket) pocket.SetActive(active);
        }

        void MoveSlip()
        {
            bool match = selectedBay == currentBay;
            float t = Mathf.Clamp01((Age - slipStarted) / (match ? .66f : .40f));
            float stack = slipsLeft == 2 ? -.006f : 0f;
            Vector3 offset;
            if (match)
            {
                // Align the long edge above the mouth before sliding behind the fabric.
                float across = Mathf.SmoothStep(0f, 1f, t / .51f);
                float drop = Mathf.SmoothStep(0f, 1f, (t - .44f) / .56f);
                float lift = Mathf.Sin(across * Mathf.PI);
                offset = new Vector3(PocketX(currentBay) * across, .014f * lift - .153f * drop,
                    Mathf.Lerp(stack, -.009f, across) - .025f * lift);
            }
            else
            {
                // A mismatched slip rustles back onto the stack. No score or HUD feedback.
                float flex = Mathf.Sin(t * Mathf.PI);
                offset = new Vector3(PocketX(selectedBay) * .32f * flex, .009f * flex, stack - .018f * flex);
            }
            slips[currentBay].position = slipOrigin + RackRotation * offset;
            if (t < 1f) return;
            slipMoving = false;
            IntroMismatch = !match;
            if (match)
            {
                IntroDone = true;
                --slipsLeft;
                currentBay = 1 - currentBay;
                if (!Emergency) Cue("parcel.paper_seat", pockets[selectedBay].transform.position);
            }
            if (!Emergency && slipsLeft > 0) EnablePockets(true);
        }

        protected override void OnTick(float delta)
        {
            if (slipMoving) MoveSlip();
            if (routeIndex && row != destinationRow)
            {
                row = Mathf.MoveTowards(row, destinationRow, 3.7f * delta);
                routeIndex.position = firstRow + Vector3.down * (row * RowPitch);
            }
            if (Emergency || schedules == null) return;
            foreach (var transfer in transfers)
            {
                if (!transfer.Passed()) continue;
                if (transfer.East)
                {
                    destinationRow = transfer.Row;
                    Cue("parcel.reader", new Vector3(10.19f, 1.68f, -16.412f));
                }
                else Cue("parcel.bridge", new Vector3(3.11f, 4.39f, -10.066f));
            }
            if (trolley)
            {
                // Use actual travel at the edge of the green lane, with a small dead band
                // so a waiting worker's hand sway doesn't keep rattling the casters.
                float x = trolley.position.x;
                rolling = Mathf.Abs(x - lastCartX) > .25f * delta;
                lastCartX = x;
                float distance = x - 2.316f;
                if (cartEast ? distance < -.07f : distance > .07f)
                {
                    cartEast = !cartEast;
                    jostledAt = Age;
                    Cue("parcel.casters", trolley.position + Vector3.up * .063f);
                }
            }
            if (Age < nextGlance) return;
            var staff = Person(CastRoster.Nursery + 1 + clerkIndex);
            if (staff && staff.Seated && !staff.IsTalking && staff.Activity == VenueActivity.Idle)
                staff.LookAt(schedules[clerkIndex], 1.6f);
            clerkIndex = (clerkIndex + 1) % schedules.Length;
            nextGlance = Age + 1.9f + (float)random.NextDouble() * 1.4f;
        }

        // This only copies the finished shared pose. All time comes from the layer clock.
        void LateUpdate()
        {
            if (spindle && trolley && Running) FollowCart();
        }

        void FollowCart()
        {
            float t = Age - jostledAt;
            float tilt = t < 1f ? -8f * Mathf.Exp(-4.8f * t) * Mathf.Sin(11f * t) : 0f;
            var pivot = trolley.TransformPoint(new Vector3(0f, .697f, .022f));
            spindle.SetPositionAndRotation(pivot, trolley.rotation * Quaternion.Euler(tilt, 0f, 0f));
        }

        Transform Schedule(float x, float z)
        {
            var screen = new GameObject("Desk schedule gaze").transform;
            screen.SetParent(Contents, false);
            screen.position = new Vector3(x, 1.05f, z);
            return screen;
        }

        protected override void OnIncident()
        {
            // The shared cart-latch sound, dropped parcels and crew reactions take over.
            // Let paper already in motion settle silently, with no more interaction rays.
            EnablePockets(false);
            if (rolling) jostledAt = Age;
        }

        sealed class Transfer
        {
            readonly Transform carton;
            readonly float crossing;
            float previous;
            public readonly bool East;
            public readonly int Row;

            public Transfer(MeshRenderer mesh, bool east)
            {
                carton = mesh.transform;
                East = east;
                // Loop East cycles Relay Hall, Switchback, North Ridge. The wall lists
                // North Ridge first. Imported meshes have a common origin, not a box pivot.
                int number = mesh.name[mesh.name.Length - 1] - '0';
                Row = (number + 1) % 3;
                previous = Coordinate;
                crossing = previous + (east ? -16.412f - mesh.bounds.center.z : 3.11f - mesh.bounds.center.x);
            }

            float Coordinate => East ? carton.position.z : carton.position.x;

            public bool Passed()
            {
                if (!carton) return false;
                float now = Coordinate;
                bool crossed = previous < crossing && now >= crossing;
                previous = now;
                return crossed;
            }
        }
    }
}
