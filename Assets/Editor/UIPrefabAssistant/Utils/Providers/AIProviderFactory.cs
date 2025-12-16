using System;
using UnityEngine;

namespace UIPrefabAssistant.Utils.Providers
{
    /// <summary>
    /// AI提供者工厂 - 创建不同的AI提供者实例
    /// </summary>
    public static class AIProviderFactory
    {
        /// <summary>
        /// 创建AI提供者实例
        /// </summary>
        public static IAIProvider CreateProvider(AIConfig config)
        {
            if (config == null)
            {
                config = AIConfig.GetDefault();
            }

            switch (config.ProviderType)
            {
                case AIProviderType.DeepSeek:
                    return new DeepSeekProvider(config);
                
                case AIProviderType.Gemini:
                    // TODO: 实现Gemini提供者
                    Debug.LogWarning("[UIPrefabAssistant] Gemini提供者尚未实现，使用DeepSeek作为后备");
                    return new DeepSeekProvider(config);
                
                case AIProviderType.ChatGPT:
                    // TODO: 实现ChatGPT提供者
                    Debug.LogWarning("[UIPrefabAssistant] ChatGPT提供者尚未实现，使用DeepSeek作为后备");
                    return new DeepSeekProvider(config);
                
                default:
                    return new DeepSeekProvider(config);
            }
        }
    }
}

