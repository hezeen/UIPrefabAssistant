using System;
using UnityEngine;

namespace UIPrefabAssistant.Utils.Providers
{
    /// <summary>
    /// AI提供者接口 - 支持多种AI模型（DeepSeek、Gemini、ChatGPT等）
    /// </summary>
    public interface IAIProvider
    {
        /// <summary>
        /// 提供者名称
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// 识别图像内容
        /// </summary>
        /// <param name="imageBase64">图像的base64编码</param>
        /// <param name="onComplete">完成回调</param>
        void RecognizeImage(string imageBase64, Action<AIRecognitionData> onComplete);

        /// <summary>
        /// 检查配置是否有效
        /// </summary>
        bool IsConfigured();
    }
}

