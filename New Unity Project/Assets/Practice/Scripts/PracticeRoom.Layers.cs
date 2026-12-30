using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        public ScenarioLayer Layer { get; private set; }
        public event System.Action<string, Vector3> LocalCue;
        internal void EmitLocalCue(string cue, Vector3 position)
        {
            if (!Paused && result == null && !string.IsNullOrEmpty(cue)) LocalCue?.Invoke(cue, position);
        }

        // Optional per-venue hooks. An absent enhancement never prevents loading a baseline scene.
        partial void InstallCafe();
        partial void InstallDining();
        partial void InstallParcel();
        partial void InstallWorkshop();
        partial void InstallTrail();

        void InstallLayer()
        {
            switch (scenarioId)
            {
                case 0: InstallCafe(); break;
                case 1: InstallDining(); break;
                case 2: InstallParcel(); break;
                case 3: InstallWorkshop(); break;
                case 4: InstallTrail(); break;
            }
        }

        void UseLayer<T>() where T : ScenarioLayer
        {
            if (Layer) throw new System.InvalidOperationException("Only one scenario layer can own the room.");
            Layer = gameObject.AddComponent<T>();
            Layer.Install(this);
        }
    }
}
