using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace UIPrefabAssistant.Utils.Providers
{
    /// <summary>
    /// DeepSeek AI提供者（硅基流动）
    /// </summary>
    public class DeepSeekProvider : IAIProvider
    {
        public string ProviderName => "DeepSeek (硅基流动)";

        private readonly AIConfig _config;

        public DeepSeekProvider(AIConfig config)
        {
            _config = config;
        }

        public bool IsConfigured()
        {
            return _config != null && 
                   !string.IsNullOrEmpty(_config.ApiKey) && 
                   !string.IsNullOrEmpty(_config.BaseUrl);
        }

        public void RecognizeImage(string imageBase64, Action<AIRecognitionData> onComplete)
        {
            if (!IsConfigured())
            {
                onComplete?.Invoke(new AIRecognitionData
                {
                    ContentType = "error",
                    TextContent = "DeepSeek API未配置，请在配置中设置API Key和Base URL"
                });
                return;
            }

            // 启动协程发送请求
            EditorCoroutineRunner.StartCoroutine(SendRequest(imageBase64, onComplete));
        }

        private IEnumerator SendRequest(string imageBase64, Action<AIRecognitionData> onComplete)
        {
            // 手动构建JSON（因为JsonUtility不支持复杂嵌套对象）
            string prompt = "请分析这个UI元素的截图，识别它是文本、图片还是按钮。如果是文本，请提取文本内容；如果是图片，请描述图片类型；如果是按钮，请提取按钮上的文字。请以JSON格式返回，格式：{\"contentType\":\"text|image|button\",\"textContent\":\"识别的文本\",\"hasImage\":true/false}";
            string escapedPrompt = prompt.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
            
            string jsonBody = $@"{{
                ""model"": ""{(_config.ModelName ?? "deepseek-chat").Replace("\"", "\\\"")}"",
                ""messages"": [
                    {{
                        ""role"": ""user"",
                        ""content"": [
                            {{
                                ""type"": ""text"",
                                ""text"": ""{escapedPrompt}""
                            }},
                            {{
                                ""type"": ""image_url"",
                                ""image_url"": {{
                                    ""url"": ""data:image/png;base64,{imageBase64}""
                                }}
                            }}
                        ]
                    }}
                ],
                ""max_tokens"": 1000,
                ""temperature"": 0.3
            }}";

            // 创建UnityWebRequest
            using (UnityWebRequest request = new UnityWebRequest(_config.BaseUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", $"Bearer {_config.ApiKey}");

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        string responseText = request.downloadHandler.text;
                        var recognitionData = ParseResponse(responseText);
                        onComplete?.Invoke(recognitionData);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[UIPrefabAssistant] 解析DeepSeek响应失败: {e.Message}\n响应内容: {request.downloadHandler.text}");
                        onComplete?.Invoke(new AIRecognitionData
                        {
                            ContentType = "error",
                            TextContent = $"解析响应失败: {e.Message}"
                        });
                    }
                }
                else
                {
                    Debug.LogError($"[UIPrefabAssistant] DeepSeek API请求失败: {request.error}");
                    onComplete?.Invoke(new AIRecognitionData
                    {
                        ContentType = "error",
                        TextContent = $"API请求失败: {request.error}"
                    });
                }
            }
        }

        private AIRecognitionData ParseResponse(string responseText)
        {
            var data = new AIRecognitionData();

            if (string.IsNullOrEmpty(responseText))
            {
                data.ContentType = "error";
                data.TextContent = "API返回空响应";
                return data;
            }

            // 手动解析JSON（因为Unity的JsonUtility不支持嵌套数组）
            // 提取choices[0].message.content
            string content = ExtractContentFromResponse(responseText);
            
            if (string.IsNullOrEmpty(content))
            {
                data.ContentType = "error";
                data.TextContent = "无法从响应中提取内容";
                return data;
            }
            
            // 尝试解析JSON格式的响应
            try
            {
                // 提取JSON部分（可能包含markdown代码块）
                int jsonStart = content.IndexOf('{');
                int jsonEnd = content.LastIndexOf('}');
                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    string jsonStr = content.Substring(jsonStart, jsonEnd - jsonStart + 1);
                    var parsed = JsonUtility.FromJson<DeepSeekParsedResponse>(jsonStr);
                    
                    data.ContentType = parsed.contentType?.ToLower() ?? "text";
                    data.TextContent = parsed.textContent ?? "";
                    data.HasImage = parsed.hasImage;
                }
                else
                {
                    // 如果没有JSON格式，尝试从文本中推断
                    data.ContentType = InferContentType(content);
                    data.TextContent = content;
                }
            }
            catch
            {
                // 解析失败，使用原始内容
                data.ContentType = InferContentType(content);
                data.TextContent = content;
            }

            return data;
        }

        /// <summary>
        /// 从DeepSeek API响应中提取content字段
        /// </summary>
        private string ExtractContentFromResponse(string json)
        {
            try
            {
                // 查找 "content": "..." 或 "content": {...}
                int contentIndex = json.IndexOf("\"content\"");
                if (contentIndex < 0) return null;

                // 找到冒号
                int colonIndex = json.IndexOf(':', contentIndex);
                if (colonIndex < 0) return null;

                // 跳过空格
                int startIndex = colonIndex + 1;
                while (startIndex < json.Length && char.IsWhiteSpace(json[startIndex]))
                    startIndex++;

                if (startIndex >= json.Length) return null;

                // 如果是字符串，提取引号内的内容
                if (json[startIndex] == '"')
                {
                    startIndex++; // 跳过开始引号
                    int endIndex = startIndex;
                    while (endIndex < json.Length && json[endIndex] != '"')
                    {
                        if (json[endIndex] == '\\' && endIndex + 1 < json.Length)
                            endIndex += 2; // 跳过转义字符
                        else
                            endIndex++;
                    }
                    if (endIndex < json.Length)
                    {
                        string content = json.Substring(startIndex, endIndex - startIndex);
                        // 处理转义字符
                        content = content.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\\"", "\"").Replace("\\\\", "\\");
                        return content;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[UIPrefabAssistant] 提取响应内容失败: {e.Message}");
            }
            return null;
        }

        private string InferContentType(string content)
        {
            string lower = content.ToLower();
            if (lower.Contains("按钮") || lower.Contains("button"))
                return "button";
            if (lower.Contains("图片") || lower.Contains("image") || lower.Contains("图像"))
                return "image";
            return "text";
        }

        #region DeepSeek API 数据结构

        [Serializable]
        private class DeepSeekParsedResponse
        {
            public string contentType;
            public string textContent;
            public bool hasImage;
        }

        #endregion
    }
}

