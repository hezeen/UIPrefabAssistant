using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 预制体工具类 - 管理预制体应用
    /// </summary>
    public static class PrefabUtil
    {
        public static GameObject ApplyToNode(GameObject oldNode, NodeType type, StyleType style = StyleType.Style1, NodeTypeData data = null)
        {
            if (!IsValidNode(oldNode, out var oldRt)) return null;

            var originalName = oldNode.name;
            var originalParent = oldNode.transform.parent;
            var originalSiblingIndex = oldNode.transform.GetSiblingIndex();
            var originalRect = SaveRectTransform(oldRt);
            var config = UIPrefabAssistantConfig.GetConfig();
            var keepReference = config != null && config.ShouldKeepPrefabReference(type, style);

            Undo.RegisterCompleteObjectUndo(oldNode, "Apply Node Type");

            GameObject newNode = CreateNewNode(type, style, keepReference);
            if (newNode == null)
            {
                Debug.LogError($"[UIPrefabAssistant] 无法创建新节点");
                return null;
            }

            Undo.RegisterCreatedObjectUndo(newNode, "Apply Node Type");
            ApplyOldNodeProperties(newNode, originalName, originalParent, originalSiblingIndex, originalRect, keepReference);
            ApplyExtensionData(newNode, data);
            Undo.DestroyObjectImmediate(oldNode);

            EditorUtility.SetDirty(newNode);
            return newNode;
        }

        private static bool IsValidNode(GameObject node, out RectTransform rt)
        {
            rt = null;
            if (node == null || !node) return false;
            rt = node.GetComponent<RectTransform>();
            return rt != null;
        }

        private static GameObject CreateNewNode(NodeType type, StyleType style, bool keepReference)
        {
            var config = UIPrefabAssistantConfig.GetConfig();
            var prefab = config != null ? config.GetPrefab(type, style) : null;
            
            if (prefab != null)
            {
                var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(prefab));
                if (prefabAsset == null)
                {
                    Debug.LogError($"[UIPrefabAssistant] 无法加载预制体: {prefab.name}");
                    return null;
                }

                var instance = PrefabUtility.InstantiatePrefab(prefabAsset) as GameObject;
                if (!keepReference && instance != null)
                {
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                return instance;
            }
            
            var go = new GameObject("NewNode");
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void ApplyOldNodeProperties(GameObject newNode, string originalName, Transform originalParent, int originalSiblingIndex, RectTransformData originalRect, bool keepReference)
        {
            if (newNode == null) return;

            newNode.name = originalName;
            newNode.transform.SetParent(originalParent);
            newNode.transform.SetSiblingIndex(originalSiblingIndex);

            var newRt = newNode.GetComponent<RectTransform>();
            if (newRt != null)
            {
                newRt.anchoredPosition3D = originalRect.AnchoredPosition3D;
                newRt.anchorMin = originalRect.AnchorMin;
                newRt.anchorMax = originalRect.AnchorMax;
                newRt.pivot = originalRect.Pivot;
                newRt.localRotation = originalRect.LocalRotation;
                newRt.localScale = originalRect.LocalScale;
                
                if (!keepReference)
                {
                    newRt.sizeDelta = originalRect.SizeDelta;
                }
            }
        }

        private static RectTransformData SaveRectTransform(RectTransform rt)
        {
            return new RectTransformData
            {
                AnchoredPosition3D = rt.anchoredPosition3D,
                SizeDelta = rt.sizeDelta,
                AnchorMin = rt.anchorMin,
                AnchorMax = rt.anchorMax,
                Pivot = rt.pivot,
                LocalRotation = rt.localRotation,
                LocalScale = rt.localScale
            };
        }

        private static void ApplyExtensionData(GameObject node, NodeTypeData data)
        {
            if (node == null || data == null) return;

            try
            {
                data.ApplyToGameObject(node);
                if (PrefabUtility.IsPartOfPrefabInstance(node))
                {
                    RecordPropertyModifications(node);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[UIPrefabAssistant] 应用数据到节点 {node.name} 时出错: {e.Message}");
            }
        }

        private static void RecordPropertyModifications(GameObject node)
        {
            foreach (var comp in node.GetComponents<Component>())
            {
                if (comp != null && !(comp is Transform) && !(comp is RectTransform))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
                }
            }
        }

        /// <summary>
        /// RectTransform 数据容器
        /// </summary>
        private struct RectTransformData
        {
            public Vector3 AnchoredPosition3D;
            public Vector2 SizeDelta;
            public Vector2 AnchorMin;
            public Vector2 AnchorMax;
            public Vector2 Pivot;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
        }
    }
}

