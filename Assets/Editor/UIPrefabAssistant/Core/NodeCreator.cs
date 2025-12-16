using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;
using UIPrefabAssistant.Utils;

namespace UIPrefabAssistant.Core
{
    /// <summary>
    /// 节点创建器 - 负责在Scene中创建UI节点
    /// </summary>
    public static class NodeCreator
    {
        public static GameObject CreateNode(Rect guiRect, SceneView sceneView, NodeType type)
        {
            var parent = DetermineParent(out var canvas);
            var localRect = ConvertToLocalRect(guiRect, sceneView.camera, canvas, parent);
            
            // 创建临时 GameObject 用于后续应用数据
            var go = CreateGameObject(localRect, parent);

            // 准备 NodeTypeData
            NodeTypeData data = NodeTypeFactory.Create(type);
            var config = UIPrefabAssistantConfig.GetConfig();
            var style = config != null ? config.GetFirstAvailableStyle(type) : StyleType.Style1;
            var prefab = config?.GetPrefab(type, style);
            // 从 prefab 读取数据（获取其他属性如 ImageName、TextContent 等）
            if (prefab != null)
            {
                data.ReadFromGameObject(prefab);
            }
            // 应用 NodeTypeData 到节点，这会正确设置位置、尺寸、缩放
            var updatedNode = PrefabUtil.ApplyToNode(go, type, style, data);
            
            Selection.activeGameObject = updatedNode ?? go;
            return updatedNode ?? go;
        }

        private static Transform DetermineParent(out Canvas canvas)
        {
            var selected = Selection.activeGameObject;
            if (selected?.GetComponent<RectTransform>() is RectTransform rt)
            {
                canvas = rt.GetComponentInParent<Canvas>();
                if (canvas) return rt.transform;
            }

            canvas = CoordinateUtils.GetOrCreateCanvas();
            return canvas.transform;
        }

        private static Rect ConvertToLocalRect(Rect guiRect, Camera camera, Canvas canvas, Transform parent)
        {
            var plane = new Plane(canvas.transform.forward, canvas.transform.position);
            var corners = new Vector3[4];
            corners[0] = CoordinateUtils.GUIToWorld(guiRect.min, camera, plane);
            corners[1] = CoordinateUtils.GUIToWorld(new Vector2(guiRect.xMax, guiRect.yMin), camera, plane);
            corners[2] = CoordinateUtils.GUIToWorld(guiRect.max, camera, plane);
            corners[3] = CoordinateUtils.GUIToWorld(new Vector2(guiRect.xMin, guiRect.yMax), camera, plane);

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            foreach (var corner in corners)
            {
                var local = parent.InverseTransformPoint(corner);
                minX = Mathf.Min(minX, local.x);
                maxX = Mathf.Max(maxX, local.x);
                minY = Mathf.Min(minY, local.y);
                maxY = Mathf.Max(maxY, local.y);
            }

            return new Rect((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, maxX - minX, maxY - minY);
        }

        private static GameObject CreateGameObject(Rect localRect, Transform parent)
        {
            var go = new GameObject(EditorUtils.NextNodeName(), typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create UINode");

            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
            rt.anchoredPosition3D = new Vector3(localRect.x, localRect.y, 0f);
            rt.sizeDelta = new Vector2(localRect.width, localRect.height);

            return go;
        }

    }
}

