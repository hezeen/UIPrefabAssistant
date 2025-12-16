using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UIPrefabAssistant.Utils;

namespace UIPrefabAssistant.Data
{
    #region Enums
    /// <summary>
    /// 节点类型枚举
    /// </summary>
    public enum NodeType { Empty, Image, Text, Button, List }

    /// <summary>
    /// 样式类型枚举
    /// 每个节点类型可以有多个样式，每个样式对应一个预制体
    /// </summary>
    public enum StyleType
    {
        Style1 = 1,     // 样式1
        Style2 = 2,     // 样式2
        Style3 = 3,     // 样式3
        Style4 = 4,     // 样式4
        Style5 = 5      // 样式5
    }
    #endregion

    #region Base data type
    /// <summary>
    /// 节点类型数据基类
    /// </summary>
    public abstract class NodeTypeData
    {
        public abstract NodeType Type { get; }
        public abstract string DisplayName { get; }

        /// <summary>
        /// 检测节点是否匹配此类型 - 子类必须实现
        /// </summary>
        public abstract bool CanRecognize(GameObject node);

        /// <summary>
        /// 检测节点样式 - 子类可重写以实现自定义样式识别逻辑
        /// </summary>
        public virtual StyleType DetectStyle(GameObject node)
        {
            // 默认实现：优先通过预制体引用识别，失败则返回Style1
            var config = UIPrefabAssistantConfig.GetConfig();
            if (config == null) return StyleType.Style1;

            // 尝试通过预制体引用识别
            GameObject prefabAsset = null;
            if (PrefabUtility.IsPartOfPrefabInstance(node))
            {
                prefabAsset = PrefabUtility.GetCorrespondingObjectFromSource(node) as GameObject;
            }
            else if (PrefabUtility.IsPartOfPrefabAsset(node))
            {
                prefabAsset = node;
            }

            if (prefabAsset != null)
            {
                var typeConfig = config.GetConfig(Type);
                if (typeConfig?.Styles != null)
                {
                    foreach (var styleConfig in typeConfig.Styles)
                    {
                        if (styleConfig.Prefab == prefabAsset)
                        {
                            return styleConfig.StyleType;
                        }
                    }
                }
            }

            // 默认返回第一个可用样式
            return config.GetFirstAvailableStyle(Type);
        }

        /// <summary>
        /// 绘制数据编辑器（子类必须实现）
        /// </summary>
        /// <param name="style">当前样式，用于根据样式显示不同的属性</param>
        public abstract void DrawDataEditor(StyleType style = StyleType.Style1);

        /// <summary>
        /// 获取当前样式下需要比较的属性名称列表（用于判断是否为默认值）
        /// 默认返回所有属性，子类可重写以根据样式返回特定属性
        /// </summary>
        /// <param name="style">当前样式</param>
        /// <returns>属性名称列表</returns>
        public virtual List<string> GetRelevantPropertyNames(StyleType style = StyleType.Style1)
        {
            // 默认返回所有属性名称
            var type = GetType();
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var names = new List<string>();
            
            foreach (var prop in props)
            {
                if (!prop.CanRead || !prop.CanWrite) continue;
                if (prop.GetMethod?.IsAbstract == true) continue;
                names.Add(prop.Name);
            }
            
            return names;
        }

        /// <summary>
        /// 从GameObject读取数据
        /// 默认使用PropertyMapper，子类可重写
        /// </summary>
        public virtual void ReadFromGameObject(GameObject go)
        {
            PropertyMapper.ReadDataFromGameObject(go, this);
        }

        /// <summary>
        /// 应用数据到GameObject
        /// 默认使用PropertyMapper，子类可重写
        /// </summary>
        public virtual void ApplyToGameObject(GameObject go)
        {
            PropertyMapper.ApplyDataToGameObject(go, this);
        }

        /// <summary>
        /// 重置为默认值
        /// 默认创建一个新实例并复制其属性值，子类可重写
        /// </summary>
        public virtual void ResetToDefault()
        {
            var type = GetType();
            var defaultInstance = Activator.CreateInstance(type) as NodeTypeData;
            if (defaultInstance == null) return;
            
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in props)
            {
                if (!prop.CanRead || !prop.CanWrite) continue;
                if (prop.GetMethod?.IsAbstract == true) continue;
                try
                {
                    var defaultValue = prop.GetValue(defaultInstance);
                    prop.SetValue(this, defaultValue);
                }
                catch { }
            }
        }

        /// <summary>
        /// 克隆数据
        /// 默认使用反射克隆，子类可重写以提高性能
        /// </summary>
        public virtual NodeTypeData Clone()
        {
            var type = GetType();
            var clone = Activator.CreateInstance(type) as NodeTypeData;
            if (clone == null) return null;
            
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var prop in props)
            {
                if (!prop.CanRead || !prop.CanWrite) continue;
                if (prop.GetMethod?.IsAbstract == true) continue;
                try
                {
                    var value = prop.GetValue(this);
                    prop.SetValue(clone, value);
                }
                catch { }
            }
            return clone;
        }
    }
    #endregion

    #region Node data implementations

    #region Empty
    /// <summary>
    /// 空节点数据
    /// </summary>
    public class EmptyNodeData : NodeTypeData
    {
        public override NodeType Type => NodeType.Empty;
        public override string DisplayName => "空节点";

        public override bool CanRecognize(GameObject node)
        {
            // 空节点：没有特定组件，作为默认类型
            return node != null && node.GetComponent<RectTransform>() != null;
        }

        public override void DrawDataEditor(StyleType style = StyleType.Style1)
        {
        }
    }
    #endregion

    #region Image / RawImage
    /// <summary>
    /// 图片节点数据
    /// StyleType1 (Style1) 为 Image
    /// StyleType2 (Style2) 为 RawImage
    /// </summary>
    public class ImageNodeData : NodeTypeData
    {
        public override NodeType Type => NodeType.Image;
        public override string DisplayName => "图片";

        public string ImageName { get; set; }
        public bool IsSlice { get; set; } = false;

        // 预览资源缓存，避免每帧重复查找（FindAssets 在大项目里很重）
        private string _cachedSpriteName;
        private Sprite _cachedSprite;
        private bool _cachedSpriteResolved;
        private string _cachedTextureName;
        private Texture _cachedTexture;
        private bool _cachedTextureResolved;

        public override bool CanRecognize(GameObject node)
        {
            if (node == null) return false;
            return node.GetComponent<Image>() != null || node.GetComponent<RawImage>() != null;
        }

        public override StyleType DetectStyle(GameObject node)
        {
            // 先尝试基类的预制体识别
            var style = base.DetectStyle(node);
            if (style != StyleType.Style1 || GetAvailableStyles().Count == 0)
            {
                return style;
            }

            // 通过组件特征识别样式
            if (node.GetComponent<RawImage>() != null)
                return StyleType.Style2;
            if (node.GetComponent<Image>() != null)
                return StyleType.Style1;

            return StyleType.Style1;
        }

        private List<StyleConfig> GetAvailableStyles()
        {
            var config = UIPrefabAssistantConfig.GetConfig();
            return config?.GetAvailableStyles(Type) ?? new List<StyleConfig>();
        }

        /// <summary>
        /// 样式属性映射
        /// </summary>
        private static readonly Dictionary<StyleType, List<string>> _stylePropertyMap = new()
        {
            { StyleType.Style1, new List<string> { "ImageName", "IsSlice" } },  // Image 样式
            { StyleType.Style2, new List<string> { "ImageName" } }  // RawImage 样式
        };


        public override void DrawDataEditor(StyleType style = StyleType.Style1)
        {
            EditorGUILayout.Space(5);
            
            DrawImageNameField();
            
            if (style == StyleType.Style2)
            {
                DrawTexturePreview();
            }
            else
            {
                DrawSpritePreview();
                DrawSliceToggle();
            }
        }

        private void DrawImageNameField()
        {
            ImageName = EditorGUILayout.TextField("资源名称", ImageName);
            // 轻微清洗，避免空格导致反复查找
            ImageName = string.IsNullOrEmpty(ImageName) ? ImageName : ImageName.Trim();
        }

        private void DrawTexturePreview()
        {
            EnsureTexturePreviewCached(ImageName);
            Texture previewTexture = _cachedTexture;

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.ObjectField("贴图预览", previewTexture, typeof(Texture), false);
            EditorGUI.EndDisabledGroup();

            if (previewTexture == null && !string.IsNullOrEmpty(ImageName))
            {
                EditorGUILayout.HelpBox($"未找到名为 '{ImageName}' 的贴图资源", MessageType.Warning);
            }
        }

        private void DrawSpritePreview()
        {
            EnsureSpritePreviewCached(ImageName);
            Sprite previewSprite = _cachedSprite;

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.ObjectField("精灵图预览", previewSprite, typeof(Sprite), false);
            EditorGUI.EndDisabledGroup();

            if (previewSprite == null && !string.IsNullOrEmpty(ImageName))
            {
                EditorGUILayout.HelpBox($"未找到名为 '{ImageName}' 的精灵图资源", MessageType.Warning);
            }
        }

        private void DrawSliceToggle()
        {
            EditorGUILayout.Space(5);
            IsSlice = EditorGUILayout.Toggle("是否九宫", IsSlice);
        }

        private void EnsureSpritePreviewCached(string imageName)
        {
            if (string.IsNullOrEmpty(imageName))
            {
                _cachedSpriteName = imageName;
                _cachedSprite = null;
                _cachedSpriteResolved = true;
                return;
            }

            // 允许缓存“找不到”的结果（null），避免每帧 FindAssets
            if (string.Equals(_cachedSpriteName, imageName, StringComparison.Ordinal) && _cachedSpriteResolved)
            {
                return;
            }

            _cachedSpriteName = imageName;
            _cachedSprite = AssetLookupUtil.FindSpriteByName(imageName);
            _cachedSpriteResolved = true;
        }

        private void EnsureTexturePreviewCached(string imageName)
        {
            if (string.IsNullOrEmpty(imageName))
            {
                _cachedTextureName = imageName;
                _cachedTexture = null;
                _cachedTextureResolved = true;
                return;
            }

            // 允许缓存“找不到”的结果（null），避免每帧 FindAssets
            if (string.Equals(_cachedTextureName, imageName, StringComparison.Ordinal) && _cachedTextureResolved)
            {
                return;
            }

            _cachedTextureName = imageName;
            _cachedTexture = AssetLookupUtil.FindTextureByName(imageName);
            _cachedTextureResolved = true;
        }

        public override List<string> GetRelevantPropertyNames(StyleType style = StyleType.Style1)
        {
            return _stylePropertyMap.TryGetValue(style, out var properties) 
                ? new List<string>(properties) 
                : new List<string> { "ImageName", "IsSlice" };
        }
    }
    #endregion

    #region Text
    /// <summary>
    /// 文本节点数据
    /// 属性映射：
    /// - TextContent -> ?Text.text (自动匹配Text组件的文本)
    /// - FontSize -> ?Text.fontSize (字体大小)
    /// - Color -> ?Text.color (颜色)
    /// - Alignment -> ?Text.alignment (对齐方式)
    /// </summary>
    public class TextNodeData : NodeTypeData
    {
        public override NodeType Type => NodeType.Text;
        public override string DisplayName => "文本";

        public string TextContent { get; set; } = "";
        public int FontSize { get; set; } = 14;
        public Color Color { get; set; } = Color.white;
        public TextAnchor Alignment { get; set; } = TextAnchor.MiddleCenter;

        public override bool CanRecognize(GameObject node)
        {
            if (node == null) return false;
            return node.GetComponent<Text>() != null;
        }

        public override void DrawDataEditor(StyleType style = StyleType.Style1)
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("文本内容");
            TextContent = EditorGUILayout.TextArea(TextContent, GUILayout.Height(50));
            FontSize = EditorGUILayout.IntSlider("大小", FontSize, 6, 72);
            Color = EditorGUILayout.ColorField("颜色", Color);
            Alignment = (TextAnchor)EditorGUILayout.EnumPopup("对齐", Alignment);
        }
    }
    #endregion

    #region Button
    /// <summary>
    /// 按钮节点数据
    /// 属性映射：
    /// - TextContent -> ?Text.text (自动匹配Text组件的文本，与Text类型统一)
    /// - Sprite -> ?Image.sprite (自动匹配Image组件的精灵图，与Image类型统一)
    /// </summary>
    public class ButtonNodeData : NodeTypeData
    {
        public override NodeType Type => NodeType.Button;
        public override string DisplayName => "按钮";

        public string TextContent { get; set; } = "";
        public Sprite Sprite { get; set; }

        public override bool CanRecognize(GameObject node)
        {
            if (node == null) return false;
            return node.GetComponent<Button>() != null;
        }

        public override void DrawDataEditor(StyleType style = StyleType.Style1)
        {
            EditorGUILayout.Space(5);
            TextContent = EditorGUILayout.TextField("按钮文本", TextContent);
            Sprite = (Sprite)EditorGUILayout.ObjectField("按钮图标", Sprite, typeof(Sprite), false);
        }
    }
    #endregion

    #region List (ScrollRect)
    /// <summary>
    /// 列表节点数据
    /// 属性映射：
    /// - ItemTemplate -> ScrollView/Content 下的子节点模板
    /// - Spacing -> LayoutGroup.spacing (间距)
    /// - Direction -> ScrollRect.vertical/horizontal (滚动方向)
    /// </summary>
    public class ListNodeData : NodeTypeData
    {
        public override NodeType Type => NodeType.List;
        public override string DisplayName => "列表";

        public float Spacing { get; set; } = 10f;
        public bool IsVertical { get; set; } = true;
        public int ItemCount { get; set; } = 5;

        public override bool CanRecognize(GameObject node)
        {
            if (node == null) return false;
            return node.GetComponent<ScrollRect>() != null;
        }

        public override void DrawDataEditor(StyleType style = StyleType.Style1)
        {
            EditorGUILayout.Space(5);
            IsVertical = EditorGUILayout.Toggle("垂直滚动", IsVertical);
            Spacing = EditorGUILayout.FloatField("间距", Spacing);
            ItemCount = EditorGUILayout.IntField("项目数量", ItemCount);
        }
    }
    #endregion

    #endregion
}
