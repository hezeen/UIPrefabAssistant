using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UIPrefabAssistant.Data
{
    /// <summary>
    /// 节点数据项 - 存储节点的类型、样式和数据
    /// </summary>
    public class NodeCacheItem
    {
        public NodeType Type;
        public StyleType Style = StyleType.Style1;
        public NodeTypeData Data;
    }

    /// <summary>
    /// 节点类型工厂 - 统一管理所有节点类型，并提供节点识别功能
    /// </summary>
    public static class NodeTypeFactory
    {
        private static readonly NodeType[] _priorityOrder =
            { NodeType.Button, NodeType.List, NodeType.Text, NodeType.Image, NodeType.Empty };
        private static readonly NodeType[] _allTypes = (NodeType[])Enum.GetValues(typeof(NodeType));
        private static readonly Dictionary<NodeType, Func<NodeTypeData>> _creators = 
            new Dictionary<NodeType, Func<NodeTypeData>>();

        static NodeTypeFactory()
        {
            Register(NodeType.Empty, () => new EmptyNodeData());
            Register(NodeType.Image, () => new ImageNodeData());
            Register(NodeType.Text, () => new TextNodeData());
            Register(NodeType.Button, () => new ButtonNodeData());
            Register(NodeType.List, () => new ListNodeData());
        }

        public static void Register(NodeType type, Func<NodeTypeData> creator) => _creators[type] = creator;

        public static NodeTypeData Create(NodeType type)
        {
            if (_creators.TryGetValue(type, out var creator)) return creator();
            Debug.LogWarning($"[UIPrefabAssistant] 未注册的类型: {type}");
            return new EmptyNodeData();
        }

        /// <summary>
        /// 获取所有 NodeType（缓存，避免每次 Enum.GetValues 分配）
        /// </summary>
        public static NodeType[] GetAllTypes() => _allTypes;

        /// <summary>
        /// 检测节点类型 - 通过遍历所有注册的类型来识别
        /// </summary>
        public static NodeType DetectType(GameObject node)
        {
            if (node == null) return NodeType.Empty;
            
            // 按优先级检测：Button > List > Text > Image > Empty
            // 通过调用每个类型的 CanRecognize 方法来判断
            foreach (var type in _priorityOrder)
            {
                if (_creators.TryGetValue(type, out var creator))
                {
                    var instance = creator();
                    if (instance.CanRecognize(node))
                    {
                        return type;
                    }
                }
            }
            
            return NodeType.Empty;
        }

        /// <summary>
        /// 识别节点并创建数据项 - 每次调用都会重新识别和读取
        /// </summary>
        public static NodeCacheItem Recognize(GameObject node)
        {
            if (node == null) return null;
            
            // 步骤1：识别节点类型
            var nodeType = DetectType(node);
            
            // 步骤2：创建对应的数据对象
            var data = Create(nodeType);
            if (data == null) return null;
            
            // 步骤3：识别节点样式（由数据对象自己识别）
            var detectedStyle = data.DetectStyle(node);
            
            // 步骤4：创建缓存项并读取节点数据
            var item = new NodeCacheItem
            {
                Type = nodeType,
                Style = detectedStyle,
                Data = data
            };
            
            item.Data.ReadFromGameObject(node);
            
            return item;
        }
    }
}
