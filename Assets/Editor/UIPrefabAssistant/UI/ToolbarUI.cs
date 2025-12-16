using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;
using UIPrefabAssistant.Utils;

namespace UIPrefabAssistant.UI
{
    /// <summary>
    /// 工具栏UI - 左侧工具栏和类型按钮
    /// </summary>
    public class ToolbarUI
    {
        private Rect _toggleRect;
        private Rect _toolbarBackgroundRect;
        private SceneView _currentSceneView;
        private bool _createMode;
        private NodeType _currentType;

        // 缓存按钮配置，避免每帧 SceneGUI 分配数组/列表/GUIContent
        private ButtonConfig[] _buttonConfigs;

        private const float BUTTON_SIZE = 26;
        private const float BUTTON_SPACING = 4f;
        private const float SECTION_SPACING = 10f;
        private const float START_X = 8f;

        // 按钮类型
        private enum ButtonType
        {
            TypeToggle,  // 类型选择按钮（Toggle）
            Action,     // 操作按钮（Action）
            Align       // 对齐按钮（Align）
        }

        // 统一按钮配置
        private struct ButtonConfig
        {
            public ButtonType Type;
            public string Tooltip;
            public System.Action Action;
            public AlignmentUtil.AlignType? AlignType;
            public NodeType? NodeType;
            public GUIContent Content;
            public bool IsSeparator;
        }


        public void Draw(ref bool enabled, ref bool createMode, ref NodeType currentType, SceneView sceneView)
        {
            _currentSceneView = sceneView;
            _createMode = createMode;
            _currentType = currentType;
            
            _toggleRect = new Rect(8, 8, 130, 22);
            enabled = GUI.Toggle(_toggleRect, enabled, "UI Prefab Editor");

            if (!enabled) return;

            // 获取所有按钮配置（带缓存）
            var buttons = GetOrCreateButtonConfigs();
            
            // 绘制所有按钮
            float currentY = _toggleRect.yMax + 8;
            foreach (var config in buttons)
            {
                if (config.IsSeparator)
                {
                    currentY += SECTION_SPACING;
                    continue;
                }

                var rect = DrawButton(START_X, currentY, config, ref createMode, ref currentType);
                currentY += BUTTON_SIZE + BUTTON_SPACING;
            }

            createMode = _createMode;
            currentType = _currentType;

            // 绘制工具栏背景
            DrawToolbarBackground();
        }

        /// <summary>
        /// 按钮配置数据
        /// </summary>
        private struct ButtonConfigData
        {
            public ButtonType Type;
            public string IconName;
            public string Tooltip;
            public NodeType? NodeType;
            public System.Action Action;
            public AlignmentUtil.AlignType? AlignType;
            public bool IsSeparator;
        }

        /// <summary>
        /// 获取所有按钮配置
        /// </summary>
        private ButtonConfig[] GetOrCreateButtonConfigs()
        {
            if (_buttonConfigs != null) return _buttonConfigs;

            var configs = new[]
            {
                // 类型选择按钮
                new ButtonConfigData { Type = ButtonType.TypeToggle, IconName = "GameObject Icon", Tooltip = "空节点 (Empty)", NodeType = NodeType.Empty },
                new ButtonConfigData { Type = ButtonType.TypeToggle, IconName = "Image Icon", Tooltip = "图片 (Image)", NodeType = NodeType.Image },
                new ButtonConfigData { Type = ButtonType.TypeToggle, IconName = "Text Icon", Tooltip = "文本 (Text)", NodeType = NodeType.Text },
                new ButtonConfigData { Type = ButtonType.TypeToggle, IconName = "Button Icon", Tooltip = "按钮 (Button)", NodeType = NodeType.Button },
                new ButtonConfigData { Type = ButtonType.TypeToggle, IconName = "d_ScrollRect Icon", Tooltip = "列表 (List)", NodeType = NodeType.List },
                
                new ButtonConfigData { IsSeparator = true },
                
                // 组合/取消组合
                new ButtonConfigData { Type = ButtonType.Action, IconName = "d_Toolbar Plus", Tooltip = "组合选中节点", Action = AlignmentUtil.GroupNodes },
                new ButtonConfigData { Type = ButtonType.Action, IconName = "d_Toolbar Minus", Tooltip = "取消组合", Action = AlignmentUtil.UngroupNodes },
                
                new ButtonConfigData { IsSeparator = true },
                
                // 对齐按钮
                new ButtonConfigData { Type = ButtonType.Align, IconName = "align_horizontally_left", Tooltip = "左对齐", AlignType = AlignmentUtil.AlignType.Left },
                new ButtonConfigData { Type = ButtonType.Align, IconName = "align_horizontally_center", Tooltip = "水平居中", AlignType = AlignmentUtil.AlignType.Center },
                new ButtonConfigData { Type = ButtonType.Align, IconName = "align_horizontally_right", Tooltip = "右对齐", AlignType = AlignmentUtil.AlignType.Right },
                new ButtonConfigData { Type = ButtonType.Align, IconName = "align_vertically_top", Tooltip = "上对齐", AlignType = AlignmentUtil.AlignType.Top },
                new ButtonConfigData { Type = ButtonType.Align, IconName = "align_vertically_center", Tooltip = "垂直居中", AlignType = AlignmentUtil.AlignType.Middle },
                new ButtonConfigData { Type = ButtonType.Align, IconName = "align_vertically_bottom", Tooltip = "下对齐", AlignType = AlignmentUtil.AlignType.Bottom },
                
                new ButtonConfigData { IsSeparator = true },
                
                // 尺寸调整
                new ButtonConfigData { Type = ButtonType.Action, IconName = "align_horizontally_left", Tooltip = "与父节点相同宽度", Action = AlignmentUtil.SetSameWidthAsParent },
                new ButtonConfigData { Type = ButtonType.Action, IconName = "align_vertically_top", Tooltip = "与父节点相同高度", Action = AlignmentUtil.SetSameHeightAsParent },
                new ButtonConfigData { Type = ButtonType.Action, IconName = "d_ScaleTool", Tooltip = "父物体自适应子物体大小", Action = AlignmentUtil.FitParentToChildren },
                
                new ButtonConfigData { IsSeparator = true },
                
                // 像素自动对齐
                new ButtonConfigData { Type = ButtonType.Action, IconName = "Shader Icon", Tooltip = "像素自动对齐到效果图", Action = PixelAlignmentUtil.AutoAlignToReference }
            };

            var buttons = new System.Collections.Generic.List<ButtonConfig>();
            foreach (var config in configs)
            {
                if (config.IsSeparator)
                {
                    buttons.Add(new ButtonConfig { IsSeparator = true });
                }
                else
                {
                    buttons.Add(new ButtonConfig
                    {
                        Type = config.Type,
                        Content = EditorGUIUtility.IconContent(config.IconName),
                        Tooltip = config.Tooltip,
                        NodeType = config.NodeType,
                        Action = config.Action,
                        AlignType = config.AlignType
                    });
                }
            }

            _buttonConfigs = buttons.ToArray();
            return _buttonConfigs;
        }

        /// <summary>
        /// 统一绘制按钮方法
        /// </summary>
        private Rect DrawButton(float x, float y, ButtonConfig config, ref bool createMode, ref NodeType currentType)
        {
            var rect = new Rect(x, y, BUTTON_SIZE, BUTTON_SIZE);

            switch (config.Type)
            {
                case ButtonType.TypeToggle:
                    bool isSelected = _createMode && _currentType == config.NodeType.Value;
                    bool nowSelected = GUI.Toggle(rect, isSelected, config.Content, GUI.skin.button);
                    if (nowSelected != isSelected)
                    {
                        _createMode = nowSelected;
                        _currentType = config.NodeType.Value;
                    }
                    break;

                case ButtonType.Action:
                    if (config.Content != null && GUI.Button(rect, config.Content))
                    {
                        config.Action?.Invoke();
                    }
                    break;

                case ButtonType.Align:
                    if (config.Content != null && GUI.Button(rect, config.Content))
                    {
                        AlignmentUtil.Align(config.AlignType.Value);
                    }
                    break;
            }

            CheckAndShowTooltip(rect, config.Tooltip);
            return rect;
        }


        /// <summary>
        /// 绘制工具栏背景，阻挡点击空白区域
        /// </summary>
        private void DrawToolbarBackground()
        {
            float toolbarTop = _toggleRect.y;
            float toolbarHeight = _currentSceneView != null
                ? _currentSceneView.position.height - 20f  // MARGIN * 2
                : 400f; // 备用高度
            
            _toolbarBackgroundRect = new Rect(0, toolbarTop, BUTTON_SIZE + 16, toolbarHeight);
            
            var oldColor = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.65f);
            GUI.Box(_toolbarBackgroundRect, GUIContent.none);
            GUI.color = oldColor;
        }

        /// <summary>
        /// 检查并显示tooltip
        /// </summary>
        private void CheckAndShowTooltip(Rect rect, string tooltip)
        {
            if (rect.Contains(Event.current.mousePosition) && !string.IsNullOrEmpty(tooltip))
            {
                ShowTooltip(tooltip, rect);
            }
        }

        /// <summary>
        /// 显示自定义tooltip（在指定区域右下方）
        /// </summary>
        private void ShowTooltip(string text, Rect buttonRect)
        {
            if (string.IsNullOrEmpty(text)) return;

            var evt = Event.current;
            if (evt.type != EventType.Repaint && evt.type != EventType.Layout) return;

            // 计算tooltip位置（按钮右下方）
            var tooltipStyle = GUI.skin.box;
            var content = new GUIContent(text);
            var size = tooltipStyle.CalcSize(content);
            
            // 添加一些padding
            size.x += 8;
            size.y += 4;

            float tooltipX = buttonRect.xMax + 4;
            float tooltipY = buttonRect.yMax + 4;

            // 确保tooltip不超出屏幕
            if (tooltipX + size.x > Screen.width)
            {
                tooltipX = buttonRect.x - size.x - 4; // 显示在左侧
            }
            if (tooltipY + size.y > Screen.height)
            {
                tooltipY = buttonRect.y - size.y - 4; // 显示在上方
            }

            var tooltipRect = new Rect(tooltipX, tooltipY, size.x, size.y);

            // 绘制tooltip背景
            var oldColor = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.9f);
            GUI.Box(tooltipRect, GUIContent.none);
            GUI.color = oldColor;

            // 绘制tooltip文本
            var textRect = new Rect(tooltipRect.x + 4, tooltipRect.y + 2, tooltipRect.width - 8, tooltipRect.height - 4);
            GUI.Label(textRect, text, EditorStyles.whiteLabel);
        }

        public bool IsMouseOver(Vector2 mousePos)
        {
            return _toolbarBackgroundRect.Contains(mousePos) || _toggleRect.Contains(mousePos);
        }
    }
}

