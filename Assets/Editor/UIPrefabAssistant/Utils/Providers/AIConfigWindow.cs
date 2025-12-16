using UnityEditor;
using UnityEngine;
using UIPrefabAssistant.Utils.Providers;

namespace UIPrefabAssistant.Utils.Providers
{
    /// <summary>
    /// AI配置窗口 - 用于设置API密钥等信息
    /// </summary>
    public class AIConfigWindow : EditorWindow
    {
        private AIConfig _config;
        private Vector2 _scrollPosition;

        [MenuItem("Tools/UIPrefabAssistant/AI配置")]
        public static void ShowWindow()
        {
            var window = GetWindow<AIConfigWindow>("AI配置");
            window.minSize = new Vector2(400, 300);
            window.Show();
        }

        private void OnEnable()
        {
            _config = AIConfig.GetDefault();
        }

        private void OnGUI()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("AI配置", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // 提供者类型选择
            EditorGUILayout.LabelField("AI提供者", EditorStyles.label);
            _config.ProviderType = (AIProviderType)EditorGUILayout.EnumPopup("提供者类型", _config.ProviderType);
            EditorGUILayout.HelpBox("当前支持：DeepSeek (硅基流动)\nGemini 和 ChatGPT 将在后续版本中支持", MessageType.Info);
            EditorGUILayout.Space(10);

            // API配置
            EditorGUILayout.LabelField("API配置", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            _config.ApiKey = EditorGUILayout.TextField("API密钥", _config.ApiKey);
            EditorGUILayout.HelpBox("请输入您的API密钥。密钥将保存在本地EditorPrefs中，不会上传到服务器。", MessageType.Info);
            EditorGUILayout.Space(5);

            _config.BaseUrl = EditorGUILayout.TextField("API基础URL", _config.BaseUrl);
            EditorGUILayout.HelpBox("DeepSeek默认URL: https://api.siliconflow.cn/v1/chat/completions", MessageType.Info);
            EditorGUILayout.Space(5);

            _config.ModelName = EditorGUILayout.TextField("模型名称", _config.ModelName);
            EditorGUILayout.HelpBox("DeepSeek默认模型: deepseek-chat", MessageType.Info);
            EditorGUILayout.Space(10);

            // 测试连接
            EditorGUILayout.LabelField("测试", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);
            
            EditorGUI.BeginDisabledGroup(string.IsNullOrEmpty(_config.ApiKey));
            if (GUILayout.Button("测试连接", GUILayout.Height(30)))
            {
                TestConnection();
            }
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.Space(10);

            // 保存按钮
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("保存配置", GUILayout.Width(100), GUILayout.Height(30)))
            {
                SaveConfig();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
        }

        private void SaveConfig()
        {
            if (string.IsNullOrEmpty(_config.ApiKey))
            {
                EditorUtility.DisplayDialog("错误", "请输入API密钥", "确定");
                return;
            }

            if (string.IsNullOrEmpty(_config.BaseUrl))
            {
                EditorUtility.DisplayDialog("错误", "请输入API基础URL", "确定");
                return;
            }

            _config.Save();
            EditorUtility.DisplayDialog("成功", "配置已保存", "确定");
            Debug.Log("[UIPrefabAssistant] AI配置已保存");
        }

        private void TestConnection()
        {
            var provider = AIProviderFactory.CreateProvider(_config);
            if (!provider.IsConfigured())
            {
                EditorUtility.DisplayDialog("错误", "配置不完整，请检查API密钥和URL", "确定");
                return;
            }

            EditorUtility.DisplayDialog("提示", "连接测试功能将在后续版本中实现", "确定");
        }
    }
}

