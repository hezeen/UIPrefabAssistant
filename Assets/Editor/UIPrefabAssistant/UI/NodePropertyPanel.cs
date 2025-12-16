using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;
using UIPrefabAssistant.Utils;

namespace UIPrefabAssistant.UI
{
    /// <summary>
    /// 节点属性面板 - 右侧属性编辑面板
    /// </summary>
    public class NodePropertyPanel
    {
        private const float PANEL_WIDTH = 280f;
        private const float MARGIN = 10f;
        private const float CONTENT_PADDING = 10f;

        private Rect _panelRect;
        private GameObject _currentNode;
        private bool _isRecognizing;
        private int _lastNodeInstanceID;
        private bool _defaultStateDirty = true;
        private bool _isDefaultCached = true;

        private NodeCacheItem _currentItem;
        private readonly TypeSelector _typeSelector = new TypeSelector();
        private readonly StyleSelector _styleSelector = new StyleSelector();

        private static GUIStyle _panelStyle;
        private static Texture2D _bgTexture;

        public Rect PanelRect => _panelRect;

        public bool IsMouseInPanel(Vector2 mousePos) => _panelRect.width > 0 && _panelRect.Contains(mousePos);

        public void OnSelectionChanged()
        {
            _currentNode = null;
            _lastNodeInstanceID = 0;
            _currentItem = null;
            _defaultStateDirty = true;
        }

        public NodeTypeData GetCurrentData()
        {
            return _currentItem?.Data;
        }

        public void Draw(SceneView sceneView)
        {
            if (!TryResolveCurrentNode())
            {
                _panelRect = Rect.zero;
                return;
            }

            InitStyles();

            if (!TryEnsureRecognizedItem())
            {
                _panelRect = Rect.zero;
                return;
            }

            float height = sceneView.position.height - MARGIN * 2;
            _panelRect = new Rect(sceneView.position.width - PANEL_WIDTH - MARGIN, MARGIN, PANEL_WIDTH, height);

            GUI.Box(_panelRect, GUIContent.none, _panelStyle);

            var contentRect = new Rect(
                _panelRect.x + CONTENT_PADDING,
                _panelRect.y + CONTENT_PADDING,
                _panelRect.width - CONTENT_PADDING * 2,
                _panelRect.height - CONTENT_PADDING * 2
            );

            GUILayout.BeginArea(contentRect);
            DrawContent();
            GUILayout.EndArea();
        }

        private bool TryResolveCurrentNode()
        {
            // 优先使用 Apply 后更新的 _currentNode（避免 Selection 切换导致面板闪烁）
            if (_currentNode != null && _currentNode)
            {
                return _currentNode.GetComponent<RectTransform>() != null;
            }

            var selected = Selection.activeGameObject;
            if (selected != null && selected.GetComponent<RectTransform>() != null)
            {
                _currentNode = selected;
                return true;
            }

            _currentNode = null;
            return false;
        }

        private bool TryEnsureRecognizedItem()
        {
            // 选中节点变化时才重新识别
            int currentInstanceID = _currentNode.GetInstanceID();
            if (currentInstanceID != _lastNodeInstanceID)
            {
                _lastNodeInstanceID = currentInstanceID;
                _currentItem = NodeTypeFactory.Recognize(_currentNode);
                _defaultStateDirty = true;
            }

            return _currentItem != null;
        }

        private void DrawContent()
        {
            DrawHeader(_currentNode, _currentItem);
            EditorGUILayout.Space(10);

            HandleTypeSelector();
            HandleStyleSelector();

            EditorGUILayout.Space(10);
            DrawDataEditor();

            GUILayout.FlexibleSpace();
            EditorGUILayout.Space(5);
            DrawActionButtons(_currentNode, _currentItem);
        }

        private void HandleTypeSelector()
        {
            var oldType = _currentItem.Type;
            _typeSelector.Draw(ref _currentItem.Type, _currentNode, _currentItem);
            if (oldType == _currentItem.Type) return;

            // 类型变化时：重建数据，并重新识别样式 + 读回当前节点数据
            _currentItem.Data = NodeTypeFactory.Create(_currentItem.Type);
            if (_currentItem.Data != null)
            {
                _currentItem.Style = _currentItem.Data.DetectStyle(_currentNode);
                _currentItem.Data.ReadFromGameObject(_currentNode);
            }
            _defaultStateDirty = true;
        }

        private void HandleStyleSelector()
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("样式", EditorStyles.boldLabel);

            var oldStyle = _currentItem.Style;
            _styleSelector.Draw(ref _currentItem.Style, _currentItem.Type, _currentItem, _currentNode);
            if (oldStyle == _currentItem.Style) return;

            // 样式变化时：重新读取数据（由 Data/继承逻辑决定哪些字段生效）
            _currentItem.Data?.ReadFromGameObject(_currentNode);
            _defaultStateDirty = true;
        }

        private void DrawDataEditor()
        {
            EditorGUI.BeginChangeCheck();
            _currentItem.Data?.DrawDataEditor(_currentItem.Style);
            if (!EditorGUI.EndChangeCheck()) return;

            EditorUtility.SetDirty(_currentNode);
            _defaultStateDirty = true;
        }

        private void DrawHeader(GameObject node, NodeCacheItem item)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(node.name, EditorStyles.label, GUILayout.Width(120));
            
            GUILayout.FlexibleSpace();
            
            bool isDefaultData = EnsureDefaultState(item);
            GUI.enabled = !isDefaultData;
            if (GUILayout.Button("重置", GUILayout.Width(38), GUILayout.Height(20)))
            {
                ResetToDefaultData(item);
            }
            GUI.enabled = true;
            
            GUI.enabled = !_isRecognizing;
            if (GUILayout.Button(_isRecognizing ? "..." : "AI", GUILayout.Width(38), GUILayout.Height(20)))
            {
                PerformAIRecognition(node);
            }
            GUI.enabled = true;
            
            EditorGUILayout.EndHorizontal();
        }

        private void DrawActionButtons(GameObject node, NodeCacheItem item)
        {
            if (GUILayout.Button("应用", GUILayout.Height(28)))
            {
                var appliedStyle = item.Style;
                var appliedType = item.Type;
                var updatedNode = PrefabUtil.ApplyToNode(node, appliedType, appliedStyle, item.Data);
                
                if (updatedNode != null)
                {
                    Selection.activeGameObject = updatedNode;
                    _currentNode = updatedNode;
                    _lastNodeInstanceID = updatedNode.GetInstanceID();
                    
                    // 应用后重新识别节点
                    _currentItem = NodeTypeFactory.Recognize(updatedNode);
                    _defaultStateDirty = true;
                }
                SceneView.RepaintAll();
            }
        }

        private void PerformAIRecognition(GameObject node)
        {
            _isRecognizing = true;
            SceneView.RepaintAll();

            AIUtil.RecognizeNode(node, result =>
            {
                _isRecognizing = false;

                if (result.Success)
                {
                    if (_currentItem == null)
                    {
                        _currentItem = new NodeCacheItem();
                    }

                    if (result.TypeData != null)
                    {
                        _currentItem.Type = result.RecognizedType;
                        _currentItem.Data = result.TypeData;
                        Debug.Log($"[UIPrefabAssistant] AI识别成功: {node.name} -> {result.RecognizedType}");
                    }
                    else
                    {
                        _currentItem.Type = result.RecognizedType;
                        _currentItem.Data = NodeTypeFactory.Create(result.RecognizedType);
                        Debug.LogWarning($"[UIPrefabAssistant] AI识别成功但数据为空，使用默认数据");
                    }
                }
                else
                {
                    Debug.LogError($"[UIPrefabAssistant] AI识别失败: {result.ErrorMessage}");
                    EditorUtility.DisplayDialog("AI识别失败", result.ErrorMessage, "确定");
                }

                _defaultStateDirty = true;
                SceneView.RepaintAll();
            });
        }

        /// <summary>
        /// 检查当前数据是否为默认值（与预制体的默认值比较）
        /// </summary>
        private bool IsDefaultData(NodeCacheItem item)
        {
            if (item == null || item.Data == null) return true;

            var config = UIPrefabAssistantConfig.GetConfig();
            var prefab = config?.GetPrefab(item.Type, item.Style);
            
            if (prefab == null)
            {
                var defaultData = NodeTypeFactory.Create(item.Type);
                defaultData.ResetToDefault();
                return DataEquals(item.Data, defaultData, item.Style);
            }
            else
            {
                var defaultData = NodeTypeFactory.Create(item.Type);
                defaultData.ReadFromGameObject(prefab);
                return DataEquals(item.Data, defaultData, item.Style);
            }
        }

        /// <summary>
        /// 比较两个 NodeTypeData 是否相等（根据样式只比较相关属性）
        /// </summary>
        private bool DataEquals(NodeTypeData data1, NodeTypeData data2, StyleType style)
        {
            if (data1 == null || data2 == null) return data1 == data2;
            if (data1.GetType() != data2.GetType()) return false;

            var relevantPropertyNames = data1.GetRelevantPropertyNames(style);
            var type = data1.GetType();
            
            foreach (var propertyName in relevantPropertyNames)
            {
                var prop = type.GetProperty(propertyName);
                if (prop == null || !prop.CanRead) continue;
                if (prop.GetMethod?.IsAbstract == true) continue;

                try
                {
                    var val1 = prop.GetValue(data1);
                    var val2 = prop.GetValue(data2);
                    
                    if (!Equals(val1, val2))
                    {
                        return false;
                    }
                }
                catch
                {
                    // 忽略无法读取的属性
                }
            }

            return true;
        }

        /// <summary>
        /// 重置数据为默认值（从预制体读取）
        /// </summary>
        private void ResetToDefaultData(NodeCacheItem item)
        {
            if (item == null || item.Data == null) return;

            var config = UIPrefabAssistantConfig.GetConfig();
            var prefab = config?.GetPrefab(item.Type, item.Style);
            
            if (prefab != null)
            {
                var defaultData = NodeTypeFactory.Create(item.Type);
                defaultData.ReadFromGameObject(prefab);
                
                var dataType = item.Data.GetType();
                var props = dataType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                foreach (var prop in props)
                {
                    if (!prop.CanRead || !prop.CanWrite) continue;
                    if (prop.GetMethod?.IsAbstract == true) continue;
                    
                    try
                    {
                        var defaultValue = prop.GetValue(defaultData);
                        prop.SetValue(item.Data, defaultValue);
                    }
                    catch
                    {
                        // 忽略无法设置的属性
                    }
                }
            }
            else
            {
                item.Data.ResetToDefault();
            }
            
            EditorUtility.SetDirty(_currentNode);
            SceneView.RepaintAll();
            _defaultStateDirty = true;
        }

        private static void InitStyles()
        {
            if (_bgTexture == null)
            {
                _bgTexture = new Texture2D(1, 1);
                _bgTexture.SetPixel(0, 0, new Color(0.2f, 0.2f, 0.2f, 0.65f));
                _bgTexture.Apply();
            }

            if (_panelStyle == null)
            {
                _panelStyle = new GUIStyle
                {
                    normal = { background = _bgTexture }
                };
            }
        }

        // 避免在每帧 GUI 绘制时重复做反射/预制体比较
        private bool EnsureDefaultState(NodeCacheItem item)
        {
            if (!_defaultStateDirty)
            {
                return _isDefaultCached;
            }

            _isDefaultCached = IsDefaultData(item);
            _defaultStateDirty = false;
            return _isDefaultCached;
        }
    }
}
