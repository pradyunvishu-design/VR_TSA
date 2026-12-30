# PULSE room activity

The shared practice system owns the clock, treatment validation, care targets, patient state, camera, microphone, controls, scoring, audio mix and transitions. A room may add physical, optional environmental interactions via one `ScenarioLayer`. Any clinical response still goes through the shared treatment system. Local actions must never be required to unlock assessment or save a real person's data.

| ID | Local owner | Scene in Assets/Practice/Scenes | Extension method |
| --- | --- | --- | --- |
| 0 | Cafe | Cafe_Anaphylaxis | InstallCafe |
| 1 | Dining | Dining_ObstructedAirways | InstallDining |
| 2 | Parcel | Road_Hemorrhaging | InstallParcel |
| 3 | Workshop | Workshop_LostLimb | InstallWorkshop |
| 4 | Trail | Trail_Frostbite | InstallTrail |

Keep each local layer with its own optional model, tests and materials under `Assets/Practice/Scenarios/<Local owner>/`. Preserve the scene and its GUID. A layer that can mount at load needs no serialized scene edit. Validate one room at a time before saving any Editor scene. Shared infrastructure and `Resources/Places` are outside local ownership. The gallery belongs to the main integration project.

## Attachment

Add a `PracticeRoom` partial containing only the local method. Define a layer whose file matches its concrete type. The following café example illustrates the hook.

```csharp
namespace First180.Practice
{
    public partial class PracticeRoom
    {
        partial void InstallCafe() => UseLayer<CafeActivity>();
    }

    public sealed class CafeActivity : ScenarioLayer
    {
        protected override void OnSetup() { }
        protected override void OnTick(float delta) { }
        protected override void OnIncident() { }
        protected override void OnCare(string action, bool accepted) { }
    }
}
```

- Use `Contents` to parent added geometry and `Visit` to read pre-drawn variation. `Age` advances only during active play. `Person(slot)` may be null if a rig fails to import. Preserve the clinical animation and avoid exposing the lead before onset.
- `Interactable(Collider shape, string prompt, System.Action activate, float reach)` binds a small real-world control to both desktop click/E and the VR trigger. Use a short neutral verb that describes the prop. Keep the handle away from treatment targets, dining path, patient marks and exits. Disable it when appropriate. Put the collider on the actual surface and keep purely ornamental objects free of collision.
- `Cue(string cue, Vector3 position)` requests a sound from the shared system. Use a stable, room-specific ID, record the physical trigger and intended sound in the room notes, and arrange for the shared implementation to register it. Avoid answer cues and narration. No purchases, external audio, real transmissions or emergency calls.
- `Training` is true only in guided mode. In assessment, limit feedback to facts the person can observe or hear. An off-axis cue should come from a real source in the environment. Avoid pulsing markers, diagnostic labels and camera movement.
- Compile the scenario against the real project, run the local tests and add a device checklist. Include both desktop and tracked interaction, denied-microphone fallback, pause, two visits, a treatment, and a return to the hub. An offline proof is separate from an Editor screenshot or a headset test.
