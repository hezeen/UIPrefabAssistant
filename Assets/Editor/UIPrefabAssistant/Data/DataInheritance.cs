using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace UIPrefabAssistant.Data
{
    /// <summary>
    /// 数据继承系统 - 处理节点类型/样式切换时的数据继承和转换
    /// </summary>
    public static class DataInheritance
    {
        /// <summary>
        /// 属性继承映射规则 - 定义哪些属性可以从旧数据继承到新数据
        /// 注意：统一命名后，TextContent 和 Sprite 在 Text、Button、Image 之间可以直接继承（同名属性）
        /// </summary>
        private static readonly Dictionary<string, List<string>> _inheritanceRules = new Dictionary<string, List<string>>
        {
            // 同类型不同样式：保留所有属性（同名属性自动继承）
            ["Button->Button"] = new List<string> { "*" },
            ["Text->Text"] = new List<string> { "*" },
            ["Image->Image"] = new List<string> { "*" },
            
            // 跨类型继承：统一命名后，TextContent 和 Sprite 可以直接继承（通过 CopyCompatibleProperties）
            // Text <-> Button: TextContent 和 Sprite 会自动继承（同名属性）
            // Image <-> Button: Sprite 会自动继承（同名属性）
            // 如果需要特殊转换规则，可以在这里添加
        };

        /// <summary>
        /// 继承数据：从旧数据继承到新数据，不能继承的从预制体读取
        /// </summary>
        /// <param name="oldData">旧数据</param>
        /// <param name="newData">新数据（会被修改）</param>
        /// <param name="prefab">新类型的预制体（用于读取默认值）</param>
        /// <param name="oldType">旧类型</param>
        /// <param name="newType">新类型</param>
        public static void InheritData(NodeTypeData oldData, NodeTypeData newData, GameObject prefab, NodeType oldType, NodeType newType)
        {
            if (newData == null) return;

            // 如果类型相同，直接克隆所有兼容的数据（样式切换时保留所有数据）
            if (oldType == newType && oldData != null)
            {
                CopyCompatibleProperties(oldData, newData);
            }
            else if (oldData != null)
            {
                // 类型不同，根据继承规则转换数据
                string ruleKey = $"{oldType}->{newType}";
                if (_inheritanceRules.TryGetValue(ruleKey, out var rules))
                {
                    ApplyInheritanceRules(oldData, newData, rules);
                }
            }

            // 从预制体读取默认值（填充未继承的属性）
            if (prefab != null)
            {
                var prefabData = NodeTypeFactory.Create(newType);
                prefabData.ReadFromGameObject(prefab);
                FillMissingProperties(newData, prefabData);
            }
        }

        private static void CopyCompatibleProperties(NodeTypeData source, NodeTypeData target)
        {
            var sourceType = source.GetType();
            var targetType = target.GetType();

            foreach (var sourceProp in sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!sourceProp.CanRead) continue;

                var targetProp = targetType.GetProperty(sourceProp.Name);
                if (targetProp != null && targetProp.CanWrite && targetProp.PropertyType == sourceProp.PropertyType)
                {
                    try
                    {
                        targetProp.SetValue(target, sourceProp.GetValue(source));
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[UIPrefabAssistant] 复制属性 {sourceProp.Name} 时出错: {e.Message}");
                    }
                }
            }
        }

        private static void ApplyInheritanceRules(NodeTypeData oldData, NodeTypeData newData, List<string> rules)
        {
            var oldType = oldData.GetType();
            var newType = newData.GetType();

            foreach (var rule in rules)
            {
                if (rule == "*")
                {
                    CopyCompatibleProperties(oldData, newData);
                    continue;
                }

                var parts = rule.Split(new[] { "->" }, StringSplitOptions.None);
                if (parts.Length != 2) continue;

                string oldPropName = parts[0].Trim();
                string newPropName = parts[1].Trim();

                var oldProp = oldType.GetProperty(oldPropName);
                var newProp = newType.GetProperty(newPropName);

                if (oldProp != null && newProp != null && oldProp.CanRead && newProp.CanWrite)
                {
                    try
                    {
                        var convertedValue = ConvertValue(oldProp.GetValue(oldData), newProp.PropertyType);
                        if (convertedValue != null)
                        {
                            newProp.SetValue(newData, convertedValue);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[UIPrefabAssistant] 继承属性 {oldPropName} -> {newPropName} 时出错: {e.Message}");
                    }
                }
            }
        }

        private static void FillMissingProperties(NodeTypeData target, NodeTypeData source)
        {
            var targetType = target.GetType();
            var sourceType = source.GetType();

            foreach (var sourceProp in sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!sourceProp.CanRead) continue;

                var targetProp = targetType.GetProperty(sourceProp.Name);
                if (targetProp != null && targetProp.CanWrite)
                {
                    var currentValue = targetProp.GetValue(target);
                    var defaultValue = GetDefaultValue(targetProp.PropertyType);
                    
                    if (Equals(currentValue, defaultValue))
                    {
                        try
                        {
                            var convertedValue = ConvertValue(sourceProp.GetValue(source), targetProp.PropertyType);
                            if (convertedValue != null)
                            {
                                targetProp.SetValue(target, convertedValue);
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"[UIPrefabAssistant] 填充属性 {sourceProp.Name} 时出错: {e.Message}");
                        }
                    }
                }
            }
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null) return null;
            if (targetType.IsAssignableFrom(value.GetType())) return value;
            if (targetType == typeof(string) && value is string) return value;

            try
            {
                return Convert.ChangeType(value, targetType);
            }
            catch
            {
                return null;
            }
        }

        private static object GetDefaultValue(Type type) => type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}

