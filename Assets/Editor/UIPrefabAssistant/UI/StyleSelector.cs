using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Data;

namespace UIPrefabAssistant.UI
{
    /// <summary>
    /// 样式选择器 - 使用 Toggle 按钮选择样式
    /// </summary>
    public class StyleSelector
    {
        private static GUIStyle _toggleButtonStyle;
        private const float BUTTON_WIDTH = 50f;
        private const float BUTTON_HEIGHT = 22f;
        private const float BUTTON_SPACING = 4f;
        private const float VIEW_PADDING = 50f;

        /// <summary>
        /// 绘制样式选择器
        /// </summary>
        public void Draw(ref StyleType currentStyle, NodeType nodeType, NodeCacheItem cacheItem, GameObject node)
        {
            var config = UIPrefabAssistantConfig.GetConfig();
            if (config == null) return;

            var availableStyles = config.GetAvailableStyles(nodeType);
            if (availableStyles.Count == 0) return; // 没有样式配置，不显示

            InitToggleButtonStyle();

            int buttonsPerRow = CalculateButtonsPerRow();
            
            int buttonIndex = 0;
            EditorGUILayout.BeginHorizontal();
            
            foreach (var styleConfig in availableStyles)
            {
                if (buttonIndex > 0 && buttonIndex % buttonsPerRow == 0)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }

                bool isSelected = currentStyle == styleConfig.StyleType;
                string label = string.IsNullOrEmpty(styleConfig.DisplayName) 
                    ? GetStyleDisplayName(styleConfig.StyleType) 
                    : styleConfig.DisplayName;

                bool newSelected = GUILayout.Toggle(isSelected, label, _toggleButtonStyle, 
                    GUILayout.Width(BUTTON_WIDTH), GUILayout.Height(BUTTON_HEIGHT));
                
                if (newSelected && !isSelected)
                {
                    // 切换样式
                    if (node != null) Undo.RecordObject(node, "Change Node Style");
                    
                    var oldData = cacheItem.Data?.Clone();
                    currentStyle = styleConfig.StyleType;
                    cacheItem.Style = currentStyle;
                    
                    var prefab = config?.GetPrefab(nodeType, currentStyle);
                    DataInheritance.InheritData(oldData, cacheItem.Data, prefab, nodeType, nodeType);
                    
                    if (node != null) EditorUtility.SetDirty(node);
                    
                    // 强制刷新UI，使属性面板根据新样式重新绘制
                    SceneView.RepaintAll();
                }
                
                buttonIndex++;
            }
            
            EditorGUILayout.EndHorizontal();
        }

        private static int CalculateButtonsPerRow()
        {
            float availableWidth = EditorGUIUtility.currentViewWidth - VIEW_PADDING;
            return Mathf.Max(1, Mathf.FloorToInt((availableWidth + BUTTON_SPACING) / (BUTTON_WIDTH + BUTTON_SPACING)));
        }

        private static void InitToggleButtonStyle()
        {
            if (_toggleButtonStyle == null)
            {
                _toggleButtonStyle = new GUIStyle(GUI.skin.button);
                _toggleButtonStyle.margin = new RectOffset(2, 2, 2, 2);
            }
        }

        private static string GetStyleDisplayName(StyleType styleType)
        {
            switch (styleType)
            {
                case StyleType.Style1: return "样式1";
                case StyleType.Style2: return "样式2";
                case StyleType.Style3: return "样式3";
                case StyleType.Style4: return "样式4";
                case StyleType.Style5: return "样式5";
                default: return styleType.ToString();
            }
        }
    }
}

