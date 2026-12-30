using System;
using UnityEngine;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class ScenarioProp : MonoBehaviour
    {
        [SerializeField] string prompt;
        [SerializeField] float reach;
        Func<bool> running;
        Func<float> clock;
        Action activate;
        float next;
        public string Prompt { get => prompt; set => prompt = value; }

        internal void Configure(ScenarioLayer layer, string label, Action callback, float distance)
        {
            Bind(label, callback, distance, () => layer && layer.isActiveAndEnabled && layer.Running,
                () => layer.Age);
        }

        // Room equipment can also be used in the gallery, which has no incident layer.
        internal void Bind(string label, Action callback, float distance, Func<bool> available, Func<float> seconds)
        {
            running = available;
            clock = seconds;
            next = 0;
            prompt = label;
            activate = callback;
            reach = Mathf.Clamp(distance, .45f, 2.8f);
        }

        public bool Available(float distance) => isActiveAndEnabled && running != null && running() &&
            clock != null && distance >= 0f && distance <= reach && !string.IsNullOrWhiteSpace(prompt);

        public bool Use(float distance)
        {
            if (!Available(distance) || clock() < next || activate == null) return false;
            next = clock() + .22f; // simultaneous left/right selections should fire once
            activate();
            return true;
        }
    }
}
