using System.Collections;
using UnityEditor;
using UnityEngine;

namespace UIPrefabAssistant.Utils.Providers
{
    /// <summary>
    /// Editor协程运行器 - 在Editor中运行协程
    /// </summary>
    public static class EditorCoroutineRunner
    {
        private static EditorCoroutineRunnerBehaviour _instance;

        private static EditorCoroutineRunnerBehaviour Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("EditorCoroutineRunner");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    _instance = go.AddComponent<EditorCoroutineRunnerBehaviour>();
                }
                return _instance;
            }
        }

        public static Coroutine StartCoroutine(IEnumerator routine)
        {
            return Instance.StartCoroutine(routine);
        }

        public static void StopCoroutine(Coroutine routine)
        {
            if (_instance != null)
            {
                Instance.StopCoroutine(routine);
            }
        }

        private class EditorCoroutineRunnerBehaviour : MonoBehaviour
        {
            private void OnDestroy()
            {
                _instance = null;
            }
        }
    }
}

