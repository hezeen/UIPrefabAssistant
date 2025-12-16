using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;
using UIPrefabAssistant.UI;
using UIPrefabAssistant.Utils;

namespace UIPrefabAssistant.Core
{
    /// <summary>
    /// UI编辑器核心控制器 - 管理编辑器的主要逻辑和事件处理
    /// </summary>
    [InitializeOnLoad]
    public static class UIEditorCore
    {
        private static readonly Color DragPreviewColor = new Color(0f, 0.5f, 1f, 0.8f);
        private static readonly Color SelectedBorderColor1 = new Color(0.2f, 0.9f, 0.4f, 1f);
        private static readonly Color SelectedBorderColor2 = new Color(0.4f, 1f, 0.6f, 0.8f);
        private static readonly Color NormalBorderColor = new Color(0.5f, 0.7f, 1f, 0.4f);
        // === 编辑器状态 ===
        private static bool _isEnabled;
        private static bool _isCreateMode;
        private static NodeType _selectedNodeType = NodeType.Empty;
        private static GameObject _lastSelectedNode;

        // === 拖拽创建 ===
        private static bool _isDragging;
        private static Vector2 _dragStartPos;
        private static Vector2 _dragCurrentPos;

        // === UI组件 ===
        private static readonly ToolbarUI _toolbar = new ToolbarUI();
        private static readonly NodePropertyPanel _propertyPanel = new NodePropertyPanel();

        // === 缓存 UI 节点（用于绘制边框）===
        private static readonly List<RectTransform> _uiNodeCache = new List<RectTransform>(128);
        private static bool _nodeCacheDirty = true;
        private static bool _hasUiNodes = false; // 标记是否有UI节点，避免空场景时也查找

        static UIEditorCore()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.hierarchyChanged += InvalidateNodeCache;
        }

        public static bool IsEnabled => _isEnabled;

        public static void Toggle()
        {
            _isEnabled = !_isEnabled;
            if (!_isEnabled)
            {
                _isCreateMode = false;
                ResetDragState();
                // 禁用时不清除缓存，保持性能优化
            }
            SceneView.RepaintAll();
        }

        private static void OnSelectionChanged()
        {
            var current = Selection.activeGameObject;
            if (current != _lastSelectedNode && 
                current != null && 
                current.GetComponent<RectTransform>() != null)
            {
                _propertyPanel.OnSelectionChanged();
                _lastSelectedNode = current;
            }
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            var evt = Event.current;

            Handles.BeginGUI();
            _toolbar.Draw(ref _isEnabled, ref _isCreateMode, ref _selectedNodeType, sceneView);

            if (_isEnabled)
            {
                DrawEnabledOverlay(sceneView);
            }

            Handles.EndGUI();

            if (!_isEnabled) return;

            // 阻止工具栏和属性面板区域的点击穿透
            if (ShouldBlockEvent(evt)) return;

            // 处理创建模式下的拖拽操作
            if (_isCreateMode)
            {
                HandleCreateDrag(evt, sceneView);
            }
        }

        private static void DrawEnabledOverlay(SceneView sceneView)
        {
            if (_isCreateMode)
            {
                DrawDragPreview();
            }

            DrawAllNodeBorders();
            _propertyPanel.Draw(sceneView);
        }

        private static bool ShouldBlockEvent(Event evt)
        {
            if (_toolbar.IsMouseOver(evt.mousePosition) || _propertyPanel.IsMouseInPanel(evt.mousePosition))
            {
                if (evt.type == EventType.MouseDown || evt.type == EventType.MouseUp)
                {
                    int blockId = GUIUtility.GetControlID(FocusType.Passive);
                    GUIUtility.hotControl = evt.type == EventType.MouseDown ? blockId : 0;
                    evt.Use();
                }
                return true;
            }
            return false;
        }

        private static void HandleCreateDrag(Event evt, SceneView sceneView)
        {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);

            if (evt.type == EventType.Layout)
            {
                HandleUtility.AddDefaultControl(controlId);
            }

            bool dragFinished = ProcessDragEvent(evt, controlId);

            if (dragFinished)
            {
                if (_isDragging)
                {
                    var dragRect = GetDragRect();
                    if (dragRect.width > 6 && dragRect.height > 6)
                    {
                        NodeCreator.CreateNode(dragRect, sceneView, _selectedNodeType);
                    }
                }
                else
                {
                    Selection.activeGameObject = HandleUtility.PickGameObject(evt.mousePosition, true);
                }

                _isCreateMode = false;
                ResetDragState();
            }

            if (_isDragging)
            {
                sceneView.Repaint();
            }
        }

        private static bool ProcessDragEvent(Event evt, int controlId)
        {
            if (evt.button != 0) return false;

            switch (evt.type)
            {
                case EventType.MouseDown when !evt.alt:
                    GUIUtility.hotControl = controlId;
                    _isDragging = false;
                    _dragStartPos = _dragCurrentPos = evt.mousePosition;
                    evt.Use();
                    return false;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId)
                    {
                        if (!_isDragging)
                        {
                            var delta = evt.mousePosition - _dragStartPos;
                            if (delta.magnitude > 2f) _isDragging = true;
                        }
                        _dragCurrentPos = evt.mousePosition;
                        evt.Use();
                    }
                    return false;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        GUIUtility.hotControl = 0;
                        evt.Use();
                        return true;
                    }
                    break;
            }

            return false;
        }

        private static void ResetDragState()
        {
            _isDragging = false;
            _dragStartPos = _dragCurrentPos = Vector2.zero;
        }

        private static Rect GetDragRect()
        {
            return Rect.MinMaxRect(
                Mathf.Min(_dragStartPos.x, _dragCurrentPos.x),
                Mathf.Min(_dragStartPos.y, _dragCurrentPos.y),
                Mathf.Max(_dragStartPos.x, _dragCurrentPos.x),
                Mathf.Max(_dragStartPos.y, _dragCurrentPos.y)
            );
        }

        private static void DrawDragPreview()
        {
            if (!_isDragging) return;
            EditorUtils.DrawBorder(GetDragRect(), 2f, DragPreviewColor);
        }

        private static void DrawAllNodeBorders()
        {
            // 仅在重绘事件时绘制，避免在拖拽/布局事件中进行大量遍历
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            // 如果之前确认没有UI节点且缓存未标记脏，直接跳过
            if (!_hasUiNodes && !_nodeCacheDirty)
            {
                return;
            }

            var selected = Selection.activeGameObject;

            var uiNodes = GetCachedUiNodes();
            
            // 更新是否有UI节点的标记
            _hasUiNodes = uiNodes.Count > 0;
            
            // 如果没有UI节点，直接返回
            if (!_hasUiNodes)
            {
                return;
            }

            var corners = new Vector3[4];
            foreach (var rt in uiNodes)
            {
                // 检查节点是否仍然有效（可能已被销毁）
                if (rt == null || rt.gameObject == null) continue;

                rt.GetWorldCorners(corners);

                float minX = float.MaxValue, maxX = float.MinValue;
                float minY = float.MaxValue, maxY = float.MinValue;

                for (int i = 0; i < 4; i++)
                {
                    var p = HandleUtility.WorldToGUIPoint(corners[i]);
                    minX = Mathf.Min(minX, p.x);
                    maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y);
                    maxY = Mathf.Max(maxY, p.y);
                }

                var borderRect = Rect.MinMaxRect(minX, minY, maxX, maxY);
                bool isSelected = rt.gameObject == selected;

                if (isSelected)
                {
                    EditorUtils.DrawBorder(borderRect, 2.5f, SelectedBorderColor1);
                    EditorUtils.DrawBorder(borderRect, 1f, SelectedBorderColor2);
                }
                else
                {
                    EditorUtils.DrawBorder(borderRect, 1f, NormalBorderColor);
                }
            }
        }

        private static IReadOnlyList<RectTransform> GetCachedUiNodes()
        {
            // 仅在标记为脏时刷新缓存
            if (_nodeCacheDirty)
            {
                _uiNodeCache.Clear();
                
                var allRects = Object.FindObjectsOfType<RectTransform>();
                foreach (var rt in allRects)
                {
                    if (rt != null && rt.gameObject != null && EditorUtils.IsUINode(rt.gameObject))
                    {
                        _uiNodeCache.Add(rt);
                    }
                }
                
                _nodeCacheDirty = false;
            }

            return _uiNodeCache;
        }

        private static void InvalidateNodeCache()
        {
            _nodeCacheDirty = true;
        }
    }
}

