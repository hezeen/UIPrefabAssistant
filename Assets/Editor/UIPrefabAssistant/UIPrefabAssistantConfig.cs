using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UIPrefabAssistant.Data
{
    /// <summary>
    /// 样式配置项 - 每个样式对应一个预制体11111
    /// </summary>
    [Serializable]
    public class StyleConfig
    {
        public StyleType StyleType;
        public GameObject Prefab;
        public string DisplayName; // 样式显示名称
        public bool KeepPrefabReference; // 是否保持预制体引用
    }

    /// <summary>
    /// 节点类型配置项 - 包含多个样式配置
    /// </summary>
    [Serializable]
    public class NodeTypeConfig
    {
        public NodeType Type;
        public string DisplayName;
        public List<StyleConfig> Styles = new List<StyleConfig>(); // 多个样式配置
        public string ExtendedData; // 扩展数据（JSON格式）
        
        /// <summary>
        /// 获取指定样式的配置
        /// </summary>
        public StyleConfig GetStyle(StyleType styleType)
        {
            return Styles?.Find(s => s.StyleType == styleType);
        }
        
        /// <summary>
        /// 获取指定样式的预制体
        /// </summary>
        public GameObject GetPrefab(StyleType styleType)
        {
            var style = GetStyle(styleType);
            return style?.Prefab;
        }
        
        /// <summary>
        /// 检查指定样式是否保持预制体引用
        /// </summary>
        public bool ShouldKeepPrefabReference(StyleType styleType)
        {
            var style = GetStyle(styleType);
            return style != null && style.KeepPrefabReference;
        }
    }

    /// <summary>
    /// UI预制体编辑器配置
    /// </summary>
    [CreateAssetMenu(fileName = "UIPrefabAssistantConfig", menuName = "UI Prefab Editor/Config")]
    public class UIPrefabAssistantConfig : ScriptableObject
    {
        [SerializeField]
        private List<NodeTypeConfig> _nodeTypeConfigs = new List<NodeTypeConfig>();

        [SerializeField]
        private string _defaultPrefabFolder = "Assets/Prefabs/UINodes/";

        [SerializeField]
        private string _nodeNamePrefix = "n";

        public List<NodeTypeConfig> NodeTypeConfigs => _nodeTypeConfigs;
        public string DefaultPrefabFolder => _defaultPrefabFolder;
        public string NodeNamePrefix => _nodeNamePrefix;

        private static UIPrefabAssistantConfig _cachedConfig;

        public static UIPrefabAssistantConfig GetConfig()
        {
            // 如果已有缓存且对象有效，直接返回
            if (_cachedConfig != null)
            {
                return _cachedConfig;
            }

            // 第一次查找或缓存失效，重新查找
            var guids = AssetDatabase.FindAssets("t:UIPrefabAssistantConfig");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var config = AssetDatabase.LoadAssetAtPath<UIPrefabAssistantConfig>(path);
                if (config != null)
                {
                    _cachedConfig = config;
                    return config;
                }
            }

            Debug.LogWarning("[UIPrefabAssistant] 未找到配置文件，请创建 UIPrefabAssistantConfig");
            return null;
        }

        /// <summary>
        /// 强制刷新配置缓存（在配置可能被修改后调用）
        /// </summary>
        public static void InvalidateConfigCache()
        {
            _cachedConfig = null;
        }

        public NodeTypeConfig GetConfig(NodeType type) => _nodeTypeConfigs?.Find(c => c.Type == type);
        public GameObject GetPrefab(NodeType type, StyleType styleType = StyleType.Style1) => GetConfig(type)?.GetPrefab(styleType);
        public bool ShouldKeepPrefabReference(NodeType type, StyleType styleType = StyleType.Style1) => GetConfig(type)?.ShouldKeepPrefabReference(styleType) ?? false;

        public StyleType GetFirstAvailableStyle(NodeType type)
        {
            var styles = GetAvailableStyles(type);
            return styles.Count > 0 ? styles[0].StyleType : StyleType.Style1;
        }

        public List<StyleConfig> GetAvailableStyles(NodeType type) => GetConfig(type)?.Styles ?? new List<StyleConfig>();
    }
}

