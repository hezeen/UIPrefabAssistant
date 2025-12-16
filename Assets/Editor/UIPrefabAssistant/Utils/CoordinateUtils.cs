using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 坐标转换工具
    /// </summary>
    public static class CoordinateUtils
    {
        public static Vector3 GUIToWorld(Vector2 guiPos, Camera camera, Plane plane)
        {
            var ray = HandleUtility.GUIPointToWorldRay(guiPos);
            if (plane.Raycast(ray, out var distance))
            {
                return ray.GetPoint(distance);
            }
            return camera.ScreenToWorldPoint(new Vector3(guiPos.x, camera.pixelHeight - guiPos.y, 10f));
        }

        public static Canvas GetOrCreateCanvas()
        {
            var selected = Selection.activeGameObject;
            if (selected != null)
            {
                var canvas = selected.GetComponentInParent<Canvas>(true);
                if (canvas != null) return canvas;
            }

            var existing = Object.FindObjectOfType<Canvas>();
            if (existing != null) return existing;

            return CreateWorldSpaceCanvas();
        }

        private static Canvas CreateWorldSpaceCanvas()
        {
            var go = new GameObject("Canvas", 
                typeof(RectTransform), 
                typeof(Canvas), 
                typeof(CanvasScaler), 
                typeof(GraphicRaycaster));

            Undo.RegisterCreatedObjectUndo(go, "Create Canvas");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1920, 1080);
            rt.localScale = Vector3.one * 0.01f;

            return canvas;
        }
    }
}

