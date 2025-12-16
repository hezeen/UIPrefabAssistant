using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UIPrefabAssistant.Utils;

namespace UIPrefabAssistant.Data
{
    #region Converters
    /// <summary>
    /// 属性值转换器 - 用于自定义属性值的转换逻辑
    /// 转换器完全负责属性的设置和获取，外部代码不需要知道转换器的具体类型
    /// </summary>
    public interface IPropertyConverter
    {
        /// <summary>
        /// 将数据属性值应用到组件（设置属性）
        /// </summary>
        void ApplyToComponent(Component component, object dataValue);
        
        /// <summary>
        /// 从组件获取属性值并转换为数据属性值（读取属性）
        /// </summary>
        object GetFromComponent(Component component);
    }

    /// <summary>
    /// ImageName 转换器 - 将 ImageName 转换为 Sprite 或 Texture
    /// </summary>
    public class ImageNameConverter : IPropertyConverter
    {
        public void ApplyToComponent(Component component, object dataValue)
        {
            if (!(dataValue is string imageName) || string.IsNullOrEmpty(imageName))
                return;

            // 根据组件类型查找并设置对应的资源
            if (component is Image img)
            {
                var sprite = AssetLookupUtil.FindSpriteByName(imageName);
                if (sprite != null) img.sprite = sprite;
            }
            else if (component is RawImage rawImg)
            {
                var texture = AssetLookupUtil.FindTextureByName(imageName);
                if (texture != null) rawImg.texture = texture;
            }
        }

        public object GetFromComponent(Component component)
        {
            // 从组件属性值（sprite/texture）提取名称
            return component switch
            {
                Image img when img.sprite != null => img.sprite.name,
                RawImage rawImg when rawImg.texture != null => rawImg.texture.name,
                _ => null
            };
        }
    }

    /// <summary>
    /// IsSlice 转换器 - 将 bool 转换为 Image.Type
    /// </summary>
    public class IsSliceConverter : IPropertyConverter
    {
        public void ApplyToComponent(Component component, object dataValue)
        {
            if (dataValue is bool isSlice && component is Image img)
            {
                img.type = isSlice ? Image.Type.Sliced : Image.Type.Simple;
            }
        }

        public object GetFromComponent(Component component)
        {
            if (component is Image img)
            {
                return img.type == Image.Type.Sliced;
            }
            return null;
        }
    }
    #endregion

    #region Mapping rules

    /// <summary>
    /// 属性映射规则 - 定义数据属性如何映射到GameObject组件
    /// 规则：
    /// 1. 当PropertyPath不为空且Converter为null时，直接将数据属性值赋给组件属性
    /// 2. 当PropertyPath为空且Converter不为null时，通过转换器处理属性映射
    /// 路径格式：ComponentPath.PropertyPath（如 "RectTransform.anchoredPosition.x", "?Text.text"）
    /// </summary>
    [Serializable]
    public class PropertyMappingRule
    {
        public string DataPropertyName;
        public string ComponentPath; // 组件路径（如 "RectTransform", "?Image", "?Text"）
        public string PropertyPath; // 组件属性路径（如 "text", "sprite", "anchoredPosition.x"，为空时表示使用转换器处理）
        public IPropertyConverter Converter; // 属性转换器（为空时表示直接赋值）
        public bool Optional = false;

        /// <summary>
        /// 构造函数 - 自动解析路径格式 ComponentPath.PropertyPath
        /// </summary>
        /// <param name="dataProperty">数据属性名</param>
        /// <param name="targetPath">目标路径（格式：ComponentPath.PropertyPath 或 ComponentPath）</param>
        /// <param name="converter">属性转换器（可选，为空时直接赋值）</param>
        /// <param name="optional">是否可选</param>
        public PropertyMappingRule(
            string dataProperty, 
            string targetPath,
            IPropertyConverter converter = null, 
            bool optional = false)
        {
            DataPropertyName = dataProperty;
            Converter = converter;
            Optional = optional;

            // 解析路径：ComponentPath.PropertyPath（第一个点之后的所有内容都是属性路径）
            int dotIndex = targetPath.IndexOf('.');
            if (dotIndex > 0)
            {
                ComponentPath = targetPath.Substring(0, dotIndex);
                PropertyPath = targetPath.Substring(dotIndex + 1);
            }
            else
            {
                ComponentPath = targetPath;
                PropertyPath = null; // 没有属性路径，使用转换器
            }
        }
    }
    #endregion

    /// <summary>
    /// 属性映射器 - 负责将 NodeTypeData 的属性值映射到 GameObject 的组件/子节点
    /// </summary>
    public static class PropertyMapper
    {
        // 资源查找已迁移到 AssetLookupUtil，PropertyMapper 专注做“属性映射”。

        #region Mapping config
        /// <summary>
        /// 节点类型映射配置
        /// </summary>
        public static class NodeTypeMappingConfig
        {
            private static readonly Dictionary<NodeType, List<PropertyMappingRule>> _mappings = 
                new Dictionary<NodeType, List<PropertyMappingRule>>();
            private static readonly List<PropertyMappingRule> _emptyMappings = new List<PropertyMappingRule>(0);

            internal sealed class RuleGroup
            {
                public PropertyMappingRule[] Rules;
                public bool AnyOptional;
            }

            private static readonly Dictionary<NodeType, Dictionary<string, RuleGroup>> _ruleGroups =
                new Dictionary<NodeType, Dictionary<string, RuleGroup>>();
            private static readonly Dictionary<string, RuleGroup> _emptyRuleGroups =
                new Dictionary<string, RuleGroup>(0);

            static NodeTypeMappingConfig()
            {
                InitializeMappings();
            }

            private static void InitializeMappings()
            {
                // 通用属性映射（所有节点类型都有）
                var commonMappings = new List<PropertyMappingRule>();

                // Button 类型
                var buttonMappings = new List<PropertyMappingRule>(commonMappings)
                {
                    new PropertyMappingRule("TextContent", "?Text.text", optional: true),
                    new PropertyMappingRule("Sprite", "?Image.sprite", optional: true),
                };
                RegisterMappings(NodeType.Button, buttonMappings);

                // Text 类型
                var textMappings = new List<PropertyMappingRule>(commonMappings)
                {
                    new PropertyMappingRule("TextContent", "?Text.text"),
                    new PropertyMappingRule("FontSize", "?Text.fontSize"),
                    new PropertyMappingRule("Color", "?Text.color"),
                    new PropertyMappingRule("Alignment", "?Text.alignment")
                };
                RegisterMappings(NodeType.Text, textMappings);

                // Image 类型
                var imageNameConverter = new ImageNameConverter();
                var isSliceConverter = new IsSliceConverter();
                var imageMappings = new List<PropertyMappingRule>(commonMappings)
                {
                    new PropertyMappingRule("ImageName", "?Image", imageNameConverter, optional: true),
                    new PropertyMappingRule("ImageName", "?RawImage", imageNameConverter, optional: true),
                    // RawImage 不支持 sliced；并且在 RawImage 节点上不应尝试添加 Image 组件
                    new PropertyMappingRule("IsSlice", "?Image", isSliceConverter, optional: true)
                };
                RegisterMappings(NodeType.Image, imageMappings);

                // Empty 类型
                RegisterMappings(NodeType.Empty, new List<PropertyMappingRule>(commonMappings));

                // List 类型
                RegisterMappings(NodeType.List, new List<PropertyMappingRule>(commonMappings));
            }

            private static void RegisterMappings(NodeType type, List<PropertyMappingRule> rules)
            {
                _mappings[type] = rules;

                // 预先按 DataPropertyName 分组，避免 Apply/Read 时每次 GroupBy/ToList 分配
                var byProperty = new Dictionary<string, List<PropertyMappingRule>>(StringComparer.Ordinal);
                foreach (var rule in rules)
                {
                    if (!byProperty.TryGetValue(rule.DataPropertyName, out var list))
                    {
                        list = new List<PropertyMappingRule>();
                        byProperty.Add(rule.DataPropertyName, list);
                    }
                    list.Add(rule);
                }

                var grouped = new Dictionary<string, RuleGroup>(StringComparer.Ordinal);
                foreach (var kv in byProperty)
                {
                    var list = kv.Value;
                    bool anyOptional = false;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i].Optional) { anyOptional = true; break; }
                    }

                    grouped[kv.Key] = new RuleGroup
                    {
                        Rules = list.ToArray(),
                        AnyOptional = anyOptional
                    };
                }

                _ruleGroups[type] = grouped;
            }

            public static List<PropertyMappingRule> GetMappings(NodeType type) =>
                _mappings.TryGetValue(type, out var rules) ? rules : _emptyMappings;

            internal static Dictionary<string, RuleGroup> GetRuleGroups(NodeType type) =>
                _ruleGroups.TryGetValue(type, out var groups) ? groups : _emptyRuleGroups;

            public static List<PropertyMappingRule> GetMappingsForProperty(NodeType type, string propertyName)
            {
                var allRules = GetMappings(type);
                if (allRules.Count == 0) return new List<PropertyMappingRule>(0);

                var result = new List<PropertyMappingRule>();
                for (int i = 0; i < allRules.Count; i++)
                {
                    var rule = allRules[i];
                    if (string.Equals(rule.DataPropertyName, propertyName, StringComparison.Ordinal))
                    {
                        result.Add(rule);
                    }
                }
                return result;
            }
        }
        #endregion

        /// <summary>
        /// 应用数据到 GameObject（使用映射规则）
        /// </summary>
        public static void ApplyDataToGameObject(GameObject target, NodeTypeData data)
        {
            if (target == null || data == null) return;

            var dataType = data.GetType();
            var groups = NodeTypeMappingConfig.GetRuleGroups(data.Type);
            foreach (var kvp in groups)
            {
                var propertyName = kvp.Key;
                var ruleGroup = kvp.Value;
                var rules = ruleGroup.Rules;
                bool anyOptional = ruleGroup.AnyOptional;
                
                try
                {
                    var property = dataType.GetProperty(propertyName);
                    if (property == null) continue;

                    var value = property.GetValue(data);
                    if (value == null && !anyOptional) continue;

                    // 按顺序尝试每个路径，第一个成功的即停止
                    bool success = false;
                    for (int i = 0; i < rules.Length; i++)
                    {
                        var rule = rules[i];
                        var targetGo = FindGameObject(target, rule.ComponentPath, rule.Optional, out string componentName, out bool useAutoMatch);
                        if (targetGo == null) continue;
                        
                        // Optional 不等于“允许添加组件”。对于 ? 自动匹配的规则，永远不应 AddComponent（避免 Image/RawImage 互斥报错）。
                        bool allowAdd = !useAutoMatch && !rule.Optional;
                        var component = FindComponent(targetGo, componentName, useAutoMatch, allowAdd);
                        if (component == null) continue;
                        
                        SetComponentProperty(component, rule.PropertyPath, value, rule.Converter);
                        success = true;
                        break;
                    }
                    
                    if (!success && !anyOptional)
                    {
                        Debug.LogWarning($"[UIPrefabAssistant] 应用属性 {propertyName} 失败，所有路径都无效");
                    }
                }
                catch (Exception e)
                {
                    if (!anyOptional)
                    {
                        Debug.LogWarning($"[UIPrefabAssistant] 应用属性 {propertyName} 时出错: {e.Message}");
                    }
                }
            }

            // 记录预制体实例的属性修改
            if (PrefabUtility.IsPartOfPrefabInstance(target))
            {
                RecordPropertyModifications(target);
            }
        }

        /// <summary>
        /// 从 GameObject 读取数据（使用映射规则）
        /// </summary>
        public static void ReadDataFromGameObject(GameObject source, NodeTypeData data)
        {
            if (source == null || data == null) return;

            var dataType = data.GetType();
            var groups = NodeTypeMappingConfig.GetRuleGroups(data.Type);
            foreach (var kvp in groups)
            {
                var propertyName = kvp.Key;
                var ruleGroup = kvp.Value;
                var rules = ruleGroup.Rules;
                bool anyOptional = ruleGroup.AnyOptional;

                try
                {
                    // 按顺序尝试每个路径，第一个成功的即停止
                    object value = null;
                    bool componentFound = false;
                    
                    for (int i = 0; i < rules.Length; i++)
                    {
                        var rule = rules[i];
                        // 从 ComponentPath 中提取目标 GameObject、组件名和是否自动匹配
                        var targetGo = FindGameObject(source, rule.ComponentPath, rule.Optional, out string componentName, out bool useAutoMatch);
                        if (targetGo == null) continue;
                        
                        var component = FindComponent(targetGo, componentName, useAutoMatch, false);
                        if (component == null) continue;
                        
                        componentFound = true;
                        
                        // 获取属性值（即使为 null 也要获取）
                        value = GetComponentProperty(component, rule.PropertyPath, rule.Converter);
                        break; // 找到组件就停止
                    }

                    // 如果所有路径都找不到组件且不是可选属性，跳过
                    if (!componentFound && !anyOptional) continue;

                    // 设置到数据对象的属性
                    var property = dataType.GetProperty(propertyName);
                    if (property != null && property.CanWrite)
                    {
                        if (value != null)
                        {
                            var convertedValue = ConvertValue(value, property.PropertyType);
                            if (convertedValue != null)
                            {
                                property.SetValue(data, convertedValue);
                            }
                        }
                        else if (componentFound)
                        {
                            // 找到了组件但值为 null（如 sprite 为 null），设置为 null 或默认值
                            var defaultValue = property.PropertyType.IsValueType 
                                ? Activator.CreateInstance(property.PropertyType) 
                                : null;
                            property.SetValue(data, defaultValue);
                        }
                    }
                }
                catch (Exception e)
                {
                    if (!anyOptional)
                    {
                        Debug.LogWarning($"[UIPrefabAssistant] 读取属性 {propertyName} 时出错: {e.Message}");
                    }
                }
            }
        }

        #region Path parsing / component resolving

        /// <summary>
        /// 查找目标GameObject并解析组件路径
        /// </summary>
        /// <param name="root">根节点</param>
        /// <param name="componentPath">组件路径（如 "RectTransform", "?Image", "Child/Text"）</param>
        /// <param name="optional">是否可选</param>
        /// <param name="componentName">输出的组件名称</param>
        /// <param name="useAutoMatch">输出的是否自动匹配</param>
        /// <returns>目标GameObject，如果找不到则返回null</returns>
        private static GameObject FindGameObject(GameObject root, string componentPath, bool optional, out string componentName, out bool useAutoMatch)
        {
            componentName = null;
            useAutoMatch = false;
            
            if (string.IsNullOrEmpty(componentPath)) return root;

            // 检查是否自动匹配
            useAutoMatch = componentPath.StartsWith("?");
            if (useAutoMatch) componentPath = componentPath.Substring(1);

            // 检查是否有子节点路径
            int lastSlashIndex = componentPath.LastIndexOf('/');
            GameObject target = root;
            
            if (lastSlashIndex >= 0)
            {
                // 有子节点路径，先查找子节点
                string childPath = componentPath.Substring(0, lastSlashIndex);
                componentPath = componentPath.Substring(lastSlashIndex + 1);
                
                var childParts = childPath.Split('/');
                foreach (var childName in childParts)
                {
                    var child = target.transform.Find(childName);
                    if (child == null)
                    {
                        if (!optional)
                            Debug.LogWarning($"[UIPrefabAssistant] 找不到子节点: {childName} (路径: {componentPath})");
                        return null;
                    }
                    target = child.gameObject;
                }
            }
            
            // 提取组件名（可能包含属性路径，但我们只需要组件名）
            int dotIndex = componentPath.IndexOf('.');
            componentName = dotIndex >= 0 ? componentPath.Substring(0, dotIndex) : componentPath;
            
            return target;
        }
        #endregion

        #region 组件查找

        /// <summary>
        /// 查找组件（统一入口）
        /// </summary>
        /// <param name="go">目标GameObject</param>
        /// <param name="componentName">组件名称</param>
        /// <param name="useAutoMatch">是否自动匹配（自动匹配时会搜索子节点）</param>
        /// <param name="allowAdd">是否允许添加组件（如果找不到且允许添加，则尝试添加组件）</param>
        private static Component FindComponent(GameObject go, string componentName, bool useAutoMatch, bool allowAdd)
        {
            if (go == null) return null;

            var type = GetComponentType(componentName);
            if (type == null) return null;

            // 先尝试当前节点
            var component = go.GetComponent(type);
            if (component != null) return component;

            // 如果启用自动匹配，搜索子节点
            if (useAutoMatch)
            {
                component = FindComponentInChildren(go.transform, type);
                if (component != null) return component;
            }

            // 如果允许添加且未找到，尝试添加组件
            if (allowAdd)
            {
                return go.AddComponent(type);
            }

            return null;
        }

        /// <summary>
        /// 在子节点中查找组件（深度优先搜索）
        /// </summary>
        private static Component FindComponentInChildren(Transform parent, Type componentType)
        {
            if (parent == null) return null;
            
            // 先检查直接子节点
            foreach (Transform child in parent)
            {
                var component = child.gameObject.GetComponent(componentType);
                if (component != null) return component;
            }

            // 递归搜索子节点的子节点
            foreach (Transform child in parent)
            {
                var component = FindComponentInChildren(child, componentType);
                if (component != null) return component;
            }

            return null;
        }

        /// <summary>
        /// 根据组件名称获取类型
        /// </summary>
        private static Type GetComponentType(string componentName)
        {
            // 常用组件的快速查找
            switch (componentName)
            {
                case "Text": return typeof(Text);
                case "Image": return typeof(Image);
                case "Button": return typeof(Button);
                case "RectTransform": return typeof(RectTransform);
                case "Transform": return typeof(Transform);
                case "RawImage": return typeof(RawImage);
            }

            // 通用组件查找
            var type = Type.GetType($"UnityEngine.UI.{componentName}, UnityEngine.UI");
            if (type == null)
                type = Type.GetType($"UnityEngine.{componentName}, UnityEngine");
            
            return type;
        }

        #endregion

        #region Component property get/set (reflection + converters)

        /// <summary>
        /// 设置组件属性值
        /// 规则：
        /// 1. 如果 PropertyPath 不为空且 Converter 为 null：直接赋值（需要处理结构体嵌套属性）
        /// 2. 如果 PropertyPath 为空且 Converter 不为 null：通过转换器处理
        /// </summary>
        private static void SetComponentProperty(Component component, string propertyPath, object value, IPropertyConverter converter = null)
        {
            if (component == null) return;
            
            // 情况1：有属性路径，没有转换器 - 直接赋值
            if (!string.IsNullOrEmpty(propertyPath) && converter == null)
            {
                SetPropertyByReflection(component, propertyPath, value);
                return;
            }

            // 情况2：没有属性路径，有转换器 - 通过转换器处理
            if (string.IsNullOrEmpty(propertyPath) && converter != null)
            {
                converter.ApplyToComponent(component, value);
            }
        }

        /// <summary>
        /// 获取组件属性值
        /// 规则：
        /// 1. 如果 PropertyPath 不为空且 Converter 为 null：直接获取属性值
        /// 2. 如果 PropertyPath 为空且 Converter 不为 null：通过转换器获取
        /// </summary>
        private static object GetComponentProperty(Component component, string propertyPath, IPropertyConverter converter = null)
        {
            if (component == null) return null;
            
            // 情况1：有属性路径，没有转换器 - 直接获取
            if (!string.IsNullOrEmpty(propertyPath) && converter == null)
            {
                return GetPropertyByReflection(component, propertyPath);
            }

            // 情况2：没有属性路径，有转换器 - 通过转换器获取
            if (string.IsNullOrEmpty(propertyPath) && converter != null)
            {
                return converter.GetFromComponent(component);
            }

            return null;
        }


        /// <summary>
        /// 通过反射遍历属性路径，返回目标对象和属性/字段
        /// </summary>
        private static (object target, MemberInfo member) TraversePropertyPath(object root, string propertyPath)
        {
            if (root == null || string.IsNullOrEmpty(propertyPath)) return (null, null);
            
            var type = root.GetType();
            var parts = propertyPath.Split('.');
            object current = root;

            // 遍历到倒数第二个部分
            for (int i = 0; i < parts.Length - 1; i++)
            {
                // 先尝试属性，再尝试字段
                var prop = type.GetProperty(parts[i]);
                if (prop != null)
                {
                    current = prop.GetValue(current);
                    if (current == null) return (null, null);
                    type = current.GetType();
                }
                else
                {
                    var field = type.GetField(parts[i]);
                    if (field == null) return (null, null);
                    current = field.GetValue(current);
                    if (current == null) return (null, null);
                    type = current.GetType();
                }
            }

            // 获取最终属性或字段
            var finalProp = type.GetProperty(parts[parts.Length - 1]);
            if (finalProp != null)
                return (current, finalProp);
            
            var finalField = type.GetField(parts[parts.Length - 1]);
            return (current, finalField);
        }

        /// <summary>
        /// 通过反射设置属性（处理嵌套属性，特别是结构体）
        /// </summary>
        private static void SetPropertyByReflection(Component component, string propertyPath, object value)
        {
            if (component == null || string.IsNullOrEmpty(propertyPath)) return;

            var parts = propertyPath.Split('.');
            if (parts.Length == 0) return;

            // 如果只有一个部分，直接设置
            if (parts.Length == 1)
            {
                var prop = component.GetType().GetProperty(parts[0]);
                if (prop != null && prop.CanWrite)
                {
                    var convertedValue = ConvertValue(value, prop.PropertyType);
                    if (convertedValue != null)
                    {
                        prop.SetValue(component, convertedValue);
                    }
                }
                return;
            }

            // 处理嵌套属性（如 anchoredPosition.x）
            // 需要先获取父对象（如 anchoredPosition），修改其值，再设置回去
            object current = component;
            var type = component.GetType();

            // 遍历到倒数第二个属性
            for (int i = 0; i < parts.Length - 1; i++)
            {
                // 先尝试属性，再尝试字段
                var prop = type.GetProperty(parts[i]);
                if (prop != null)
                {
                    current = prop.GetValue(current);
                    if (current == null) return;
                    type = current.GetType();
                }
                else
                {
                    var field = type.GetField(parts[i]);
                    if (field == null) return;
                    current = field.GetValue(current);
                    if (current == null) return;
                    type = current.GetType();
                }
            }

            // 获取最后一个属性或字段（要修改的属性）
            var finalProp = type.GetProperty(parts[parts.Length - 1]);
            var finalField = type.GetField(parts[parts.Length - 1]);
            
            if (finalProp == null && finalField == null) return;
            if (finalProp != null && !finalProp.CanWrite) return;
            if (finalField != null && finalField.IsInitOnly) return;

            // 如果父对象是结构体（如 Vector2, Vector3），需要特殊处理
            var parentProp = component.GetType().GetProperty(parts[0]);
            if (parentProp != null && parentProp.PropertyType.IsValueType && !parentProp.PropertyType.IsPrimitive)
            {
                // 获取整个结构体
                object structValue = parentProp.GetValue(component);
                if (structValue == null) return;

                // 修改结构体的字段或属性
                Type targetType = finalProp != null ? finalProp.PropertyType : finalField.FieldType;
                var convertedValue = ConvertValue(value, targetType);
                if (convertedValue != null)
                {
                    if (finalProp != null)
                        finalProp.SetValue(structValue, convertedValue);
                    else if (finalField != null)
                        finalField.SetValue(structValue, convertedValue);
                    
                    // 将修改后的结构体设置回组件
                    parentProp.SetValue(component, structValue);
                }
            }
            else
            {
                // 普通对象属性或字段，直接设置
                Type targetType = finalProp != null ? finalProp.PropertyType : finalField.FieldType;
                var convertedValue = ConvertValue(value, targetType);
                if (convertedValue != null)
                {
                    if (finalProp != null)
                        finalProp.SetValue(current, convertedValue);
                    else if (finalField != null)
                        finalField.SetValue(current, convertedValue);
                }
            }
        }

        /// <summary>
        /// 通过反射获取属性
        /// </summary>
        private static object GetPropertyByReflection(Component component, string propertyPath)
        {
            var (target, member) = TraversePropertyPath(component, propertyPath);
            if (target == null || member == null) return null;
            
            if (member is PropertyInfo prop)
                return prop.GetValue(target);
            else if (member is FieldInfo field)
                return field.GetValue(target);
            
            return null;
        }

        #endregion

        #region Utility

        /// <summary>
        /// 类型转换
        /// </summary>
        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null) return null;
            
            // 如果类型兼容，直接返回
            if (targetType.IsAssignableFrom(value.GetType())) return value;
            
            // Unity对象类型特殊处理
            if (value is UnityEngine.Object unityObj && targetType.IsAssignableFrom(typeof(UnityEngine.Object)))
            {
                if (targetType.IsInstanceOfType(unityObj))
                    return unityObj;
                return null;
            }

            // 特殊类型转换
            if (targetType == typeof(int) && value is float f)
                return (int)f;
            if (targetType == typeof(float) && value is int i)
                return (float)i;
            if (targetType == typeof(string) && value != null)
                return value.ToString();

            // 对于实现了IConvertible的类型，使用Convert.ChangeType
            if (value is IConvertible)
            {
                try
                {
                    return Convert.ChangeType(value, targetType);
                }
                catch
                {
                    return null;
                }
            }

            return null;
        }

        /// <summary>
        /// 记录预制体实例的属性修改
        /// </summary>
        private static void RecordPropertyModifications(GameObject go)
        {
            foreach (var comp in go.GetComponents<Component>())
            {
                if (comp != null && !(comp is Transform) && !(comp is RectTransform))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
                }
            }
        }

        #endregion
    }
}
