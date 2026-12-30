using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        // A plain personal pouch is worn by several standing adults. No bystander's
        // belongings are selectable. Only the owner can make a device available.
        internal void FitPersonalGear(PracticeRoom scene)
        {
            if (!scene || !scene.CastStage || scene.scenarioId<0) return;
            room=scene;
            var stage=scene.CastStage;
            // Skip secondary clinical clips, seated roles and minors.
            int shift=(int)((uint)scene.Visit.castSeed%3u);
            int[] roles={4,9,11};
            PersonalPouch.Mount(stage.BySlot(roles[shift]));
            if (scene.scenarioId!=0)
            {
                PersonalPouch.Mount(stage.BySlot(roles[(shift+1)%3]));
                return;
            }
            // Match both adult customers before either reaches the counter.
            // Only the consented owner can expose a selectable trainer.
            PersonalPouch.Mount(stage.BySlot(CastRoster.OtherErrand(0)));
            var carrier=stage.BySlot(0);
            var mount=PersonalPouch.Mount(carrier);
            if (!mount || !mount.Valid) return;
            var item=new GameObject("Personal injector trainer");
            item.transform.SetParent(mount.DeviceSocket,false);
            var shape=item.AddComponent<BoxCollider>();
            shape.size=new Vector3(.05f,.051f,.155f);
            shape.isTrigger=true;
            var tool=item.AddComponent<TreatmentTool>();
            tool.actionId="epinephrine";
            tool.PersonalDevice=true;
            tool.Prepare();
            if (!tool.Art)
            {
                item.SetActive(false);
                mount.gameObject.SetActive(false);
                Destroy(item);
                return;
            }
            BindPouch(mount,tool);

            // Swap only this visit's general shelf duplicates after validating the
            // real carrier and trainer. Serialized room stock is left intact.
            foreach (var other in FindObjectsByType<TreatmentTool>())
                if (other && other!=tool && other.actionId=="epinephrine" &&
                    other.gameObject.scene==scene.gameObject.scene)
                    other.gameObject.SetActive(false);
            if (!scene.TryGetComponent<WorldSignAtlas>(out var labels) || labels.signs==null) return;
            foreach (var label in labels.signs)
                if (label && label.name=="Equipment label" &&
                    label.text.IndexOf("injector",System.StringComparison.OrdinalIgnoreCase)>=0)
                    label.text="Personal\nitems";
            labels.Refresh();
        }

        void LateUpdate()
        {
            if (pouch) AdvancePouch(Time.deltaTime);
        }
    }
}
