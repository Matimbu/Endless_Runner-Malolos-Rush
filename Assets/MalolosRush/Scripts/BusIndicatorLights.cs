using UnityEngine;

namespace MalolosRush
{
    [ExecuteAlways]
    public sealed class BusIndicatorLights : MonoBehaviour
    {
        public Renderer[] lamps;
        public float period = .9f;
        void OnEnable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += Preview;
#endif
            Update();
        }
        void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= Preview;
#endif
            Set(false);
        }
        void Update() { if (Application.isPlaying) Set(Time.time % period < period * .5f); }
        void Set(bool on) { if (lamps != null) foreach (var lamp in lamps) if (lamp != null) lamp.enabled = on; }
#if UNITY_EDITOR
        void Preview()
        {
            if (Application.isPlaying || this == null || !isActiveAndEnabled) return;
            Set(UnityEditor.EditorApplication.timeSinceStartup % period < period * .5);
            UnityEditor.SceneView.RepaintAll();
        }
#endif
    }
}
