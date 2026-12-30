using System;
using UnityEngine;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class ScenarioProp : MonoBehaviour
    {
        [SerializeField] string prompt;
        [SerializeField] float reach;
        ScenarioLayer owner;
        Action activate;
        float next;
        public string Prompt { get => prompt; set => prompt = value; }

        internal void Configure(ScenarioLayer layer, string label, Action callback, float distance)
        {
            owner = layer;
            prompt = label;
            activate = callback;
            reach = Mathf.Clamp(distance, .45f, 2.8f);
        }

        public bool Available(float distance) => isActiveAndEnabled && owner && owner.isActiveAndEnabled &&
            owner.Running && distance >= 0f && distance <= reach && !string.IsNullOrWhiteSpace(prompt);

        public bool Use(float distance)
        {
            if (!Available(distance) || owner.Age < next || activate == null) return false;
            next = owner.Age + .22f; // simultaneous left/right selections should fire once
            activate();
            return true;
        }
    }
}
