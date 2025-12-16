using System.Linq;
using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;

namespace UIPrefabAssistant.UI
{
    /// <summary>
    /// 类型选择器组件
    /// </summary>
    public class TypeSelector
    {
        private static NodeType[] _types;
        private static string[] _names;

        public void Draw(ref NodeType currentType, GameObject node, NodeCacheItem cacheItem)
        {
            EnsureCache();
            int currentIndex = 0;

            for (int i = 0; i < _types.Length; i++)
            {
                if (_types[i] == currentType) currentIndex = i;
            }

            int newIndex = EditorGUILayout.Popup("类型", currentIndex, _names);

            if (newIndex != currentIndex)
            {
                Undo.RecordObject(node, "Change Node Type");
                
                var oldType = currentType;
                var oldData = cacheItem.Data?.Clone();
                currentType = _types[newIndex];
                cacheItem.Type = currentType;
                
                // 检查新类型是否有当前样式，如果没有则设置为第一个可用样式
                var config = UIPrefabAssistantConfig.GetConfig();
                var availableStyles = config?.GetAvailableStyles(currentType);
                if (availableStyles != null && availableStyles.Count > 0)
                {
                    // 检查当前样式是否在新类型的可用样式中
                    bool styleExists = availableStyles.Any(s => s.StyleType == cacheItem.Style);
                    if (!styleExists)
                    {
                        // 如果当前样式不存在，设置为第一个可用样式
                        cacheItem.Style = availableStyles[0].StyleType;
                    }
                }
                else
                {
                    // 如果没有可用样式，设置为默认值
                    cacheItem.Style = StyleType.Style1;
                }
                
                var newData = NodeTypeFactory.Create(currentType);
                var prefab = config?.GetPrefab(currentType, cacheItem.Style);
                DataInheritance.InheritData(oldData, newData, prefab, oldType, currentType);
                
                cacheItem.Data = newData;
                EditorUtility.SetDirty(node);
            }
        }

        private static void EnsureCache()
        {
            if (_types != null && _names != null) return;

            _types = NodeTypeFactory.GetAllTypes();
            _names = new string[_types.Length];
            for (int i = 0; i < _types.Length; i++)
            {
                _names[i] = GetDisplayName(_types[i]);
            }
        }

        private static string GetDisplayName(NodeType type)
        {
            return type switch
            {
                NodeType.Empty => "空节点",
                NodeType.Image => "图片",
                NodeType.Text => "文本",
                NodeType.Button => "按钮",
                _ => type.ToString()
            };
        }
    }
}

