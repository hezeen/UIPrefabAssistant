using System;
using UnityEngine;
using UnityEditor;

namespace UIPrefabAssistant.Utils.Providers
{
    /// <summary>
    /// AI配置类 - 存储API密钥等信息
    /// </summary>
    [Serializable]
    public class AIConfig
    {
        [Header("API配置")]
        [Tooltip("API密钥")]
        public string ApiKey = "";

        [Tooltip("API基础URL（例如：https://api.siliconflow.cn/v1/chat/completions）")]
        public string BaseUrl = "https://api.siliconflow.cn/v1/chat/completions";

        [Tooltip("模型名称（例如：deepseek-chat）")]
        public string ModelName = "deepseek-chat";

        [Header("提供者选择")]
        [Tooltip("当前使用的AI提供者类型")]
        public AIProviderType ProviderType = AIProviderType.DeepSeek;

        /// <summary>
        /// 获取或创建默认配置
        /// </summary>
        public static AIConfig GetDefault()
        {
            // 从EditorPrefs读取配置
            var config = new AIConfig
            {
                ApiKey = EditorPrefs.GetString("UIPrefabAssistant.AI.ApiKey", ""),
                BaseUrl = EditorPrefs.GetString("UIPrefabAssistant.AI.BaseUrl", "https://api.siliconflow.cn/v1/chat/completions"),
                ModelName = EditorPrefs.GetString("UIPrefabAssistant.AI.ModelName", "deepseek-chat"),
                ProviderType = (AIProviderType)EditorPrefs.GetInt("UIPrefabAssistant.AI.ProviderType", 0)
            };
            return config;
        }

        /// <summary>
        /// 保存配置到EditorPrefs
        /// </summary>
        public void Save()
        {
            EditorPrefs.SetString("UIPrefabAssistant.AI.ApiKey", ApiKey);
            EditorPrefs.SetString("UIPrefabAssistant.AI.BaseUrl", BaseUrl);
            EditorPrefs.SetString("UIPrefabAssistant.AI.ModelName", ModelName);
            EditorPrefs.SetInt("UIPrefabAssistant.AI.ProviderType", (int)ProviderType);
        }
    }

    /// <summary>
    /// AI提供者类型枚举
    /// </summary>
    public enum AIProviderType
    {
        DeepSeek = 0,
        Gemini = 1,
        ChatGPT = 2
    }
}

