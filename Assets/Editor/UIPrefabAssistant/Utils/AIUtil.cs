using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UIPrefabAssistant.Data;
using UIPrefabAssistant.Utils.Providers;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// AI识别结果
    /// </summary>
    public class AIRecognitionResult
    {
        public bool Success;
        public NodeType RecognizedType;
        public NodeTypeData TypeData;
        public string ErrorMessage;
    }

    /// <summary>
    /// AI识别数据（从图像识别结果解析）
    /// </summary>
    public class AIRecognitionData
    {
        public string ContentType; // "text", "image", "button", etc.
        public string TextContent; // 识别的文本内容
        public Color? DominantColor; // 主要颜色
        public bool HasImage; // 是否包含图片
        public int? FontSize; // 识别的字体大小（如果可识别）
    }

    /// <summary>
    /// AI工具类 - 管理AI图像识别功能
    /// </summary>
    public static class AIUtil
    {
        private static IAIProvider _currentProvider;
        private static AIConfig _config;

        /// <summary>
        /// 获取或设置当前AI配置
        /// </summary>
        public static AIConfig Config
        {
            get
            {
                if (_config == null)
                {
                    _config = AIConfig.GetDefault();
                }
                return _config;
            }
            set
            {
                _config = value;
                if (_config != null)
                {
                    _config.Save();
                    _currentProvider = null; // 重置提供者
                }
            }
        }

        /// <summary>
        /// 获取当前AI提供者
        /// </summary>
        private static IAIProvider GetProvider()
        {
            if (_currentProvider == null)
            {
                _currentProvider = AIProviderFactory.CreateProvider(Config);
            }
            return _currentProvider;
        }

        /// <summary>
        /// 识别节点并自动填充参数
        /// </summary>
        public static void RecognizeNode(GameObject node, Action<AIRecognitionResult> onComplete)
        {
            if (node == null)
            {
                onComplete?.Invoke(new AIRecognitionResult
                {
                    Success = false,
                    ErrorMessage = "节点为空"
                });
                return;
            }

            var rectTransform = node.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                onComplete?.Invoke(new AIRecognitionResult
                {
                    Success = false,
                    ErrorMessage = "节点没有RectTransform组件"
                });
                return;
            }

            var provider = GetProvider();
            if (!provider.IsConfigured())
            {
                onComplete?.Invoke(new AIRecognitionResult
                {
                    Success = false,
                    ErrorMessage = "AI未配置，请在设置中配置API密钥"
                });
                return;
            }

            // 异步执行：截图 -> 转base64 -> AI识别 -> 填充数据
            EditorApplication.delayCall += () =>
            {
                try
                {
                    // 1. 截取节点区域
                    Texture2D screenshot = CaptureNodeScreenshot(rectTransform);
                    if (screenshot == null)
                    {
                        onComplete?.Invoke(new AIRecognitionResult
                        {
                            Success = false,
                            ErrorMessage = "截图失败，请确保节点在Scene视图中可见"
                        });
                        return;
                    }

                    // 2. 转换为base64
                    string imageBase64 = TextureToBase64(screenshot);
                    UnityEngine.Object.DestroyImmediate(screenshot);

                    if (string.IsNullOrEmpty(imageBase64))
                    {
                        onComplete?.Invoke(new AIRecognitionResult
                        {
                            Success = false,
                            ErrorMessage = "图像转换失败"
                        });
                        return;
                    }

                    // 3. 调用AI提供者识别
                    provider.RecognizeImage(imageBase64, (recognitionData) =>
                    {
                        // 4. 根据识别结果填充数据
                        var result = FillDataFromRecognition(node, recognitionData);
                        onComplete?.Invoke(result);
                    });
                }
                catch (Exception e)
                {
                    onComplete?.Invoke(new AIRecognitionResult
                    {
                        Success = false,
                        ErrorMessage = $"识别过程出错: {e.Message}"
                    });
                }
            };
        }

        /// <summary>
        /// 截取节点在Scene视图中的区域截图
        /// </summary>
        private static Texture2D CaptureNodeScreenshot(RectTransform rectTransform)
        {
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 没有活动的Scene视图");
                return null;
            }

            // 获取节点在世界坐标系中的四个角
            Vector3[] worldCorners = new Vector3[4];
            rectTransform.GetWorldCorners(worldCorners);

            // 将世界坐标转换为Scene视图的屏幕坐标
            Vector2 minScreen = HandleUtility.WorldToGUIPoint(worldCorners[0]);
            Vector2 maxScreen = HandleUtility.WorldToGUIPoint(worldCorners[2]);

            // 确保坐标有效
            if (minScreen.x >= maxScreen.x || minScreen.y >= maxScreen.y)
            {
                Debug.LogWarning("[UIPrefabAssistant] 节点区域无效，可能不在Scene视图可见范围内");
                return null;
            }

            // 计算截图区域
            int x = Mathf.FloorToInt(minScreen.x);
            int y = Mathf.FloorToInt(Screen.height - maxScreen.y); // Unity屏幕坐标Y轴是反的
            int width = Mathf.CeilToInt(maxScreen.x - minScreen.x);
            int height = Mathf.CeilToInt(maxScreen.y - minScreen.y);

            // 确保区域在屏幕范围内
            x = Mathf.Max(0, x);
            y = Mathf.Max(0, y);
            width = Mathf.Min(width, Screen.width - x);
            height = Mathf.Min(height, Screen.height - y);

            if (width <= 0 || height <= 0)
            {
                Debug.LogWarning("[UIPrefabAssistant] 截图区域尺寸无效");
                return null;
            }

            // 截取屏幕
            Texture2D screenshot = new Texture2D(width, height, TextureFormat.RGB24, false);
            screenshot.ReadPixels(new Rect(x, y, width, height), 0, 0);
            screenshot.Apply();

            return screenshot;
        }

        /// <summary>
        /// 将Texture2D转换为Base64字符串
        /// </summary>
        private static string TextureToBase64(Texture2D texture)
        {
            try
            {
                // 转换为PNG格式的字节数组
                byte[] imageBytes = texture.EncodeToPNG();
                if (imageBytes == null || imageBytes.Length == 0)
                {
                    return null;
                }

                // 转换为Base64字符串
                return Convert.ToBase64String(imageBytes);
            }
            catch (Exception e)
            {
                Debug.LogError($"[UIPrefabAssistant] 图像转Base64失败: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 计算图像的平均颜色
        /// </summary>
        private static Color CalculateAverageColor(Texture2D image)
        {
            Color sum = Color.black;
            int pixelCount = 0;

            for (int x = 0; x < image.width; x += 4) // 采样以提高性能
            {
                for (int y = 0; y < image.height; y += 4)
                {
                    sum += image.GetPixel(x, y);
                    pixelCount++;
                }
            }

            return sum / pixelCount;
        }

        /// <summary>
        /// 计算颜色方差（用于判断是文本还是图片）
        /// </summary>
        private static float CalculateColorVariance(Texture2D image, Color averageColor)
        {
            float variance = 0f;
            int pixelCount = 0;

            for (int x = 0; x < image.width; x += 4)
            {
                for (int y = 0; y < image.height; y += 4)
                {
                    Color pixel = image.GetPixel(x, y);
                    float diff = Vector3.Distance(
                        new Vector3(pixel.r, pixel.g, pixel.b),
                        new Vector3(averageColor.r, averageColor.g, averageColor.b)
                    );
                    variance += diff * diff;
                    pixelCount++;
                }
            }

            return variance / pixelCount;
        }

        /// <summary>
        /// 根据AI识别结果填充节点数据
        /// </summary>
        private static AIRecognitionResult FillDataFromRecognition(GameObject node, AIRecognitionData recognitionData)
        {
            try
            {
                NodeType recognizedType;
                NodeTypeData typeData;

                // 根据识别结果确定节点类型
                switch (recognitionData.ContentType.ToLower())
                {
                    case "text":
                        recognizedType = NodeType.Text;
                        typeData = NodeTypeFactory.Create(NodeType.Text);
                        var textData = typeData as TextNodeData;
                        if (textData != null)
                        {
                            textData.TextContent = recognitionData.TextContent ?? "";
                            if (recognitionData.DominantColor.HasValue)
                            {
                                textData.Color = recognitionData.DominantColor.Value;
                            }
                            if (recognitionData.FontSize.HasValue)
                            {
                                textData.FontSize = recognitionData.FontSize.Value;
                            }
                        }
                        break;

                    case "image":
                        recognizedType = NodeType.Image;
                        typeData = NodeTypeFactory.Create(NodeType.Image);
                        var imageData = typeData as ImageNodeData;
                        if (imageData != null && recognitionData.DominantColor.HasValue)
                        {
                            // 可以创建一个纯色Sprite（如果需要）
                            // 这里只是示例，实际可能需要更复杂的处理
                        }
                        break;

                    case "button":
                        recognizedType = NodeType.Button;
                        typeData = NodeTypeFactory.Create(NodeType.Button);
                        var buttonData = typeData as ButtonNodeData;
                        if (buttonData != null)
                        {
                            buttonData.TextContent = recognitionData.TextContent;
                        }
                        break;

                    default:
                        recognizedType = NodeType.Empty;
                        typeData = NodeTypeFactory.Create(NodeType.Empty);
                        break;
                }

                return new AIRecognitionResult
                {
                    Success = true,
                    RecognizedType = recognizedType,
                    TypeData = typeData
                };
            }
            catch (Exception e)
            {
                return new AIRecognitionResult
                {
                    Success = false,
                    ErrorMessage = $"填充数据失败: {e.Message}"
                };
            }
        }

    }
}

