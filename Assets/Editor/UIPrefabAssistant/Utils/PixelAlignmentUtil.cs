using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 像素对齐工具 - 提供基于图像匹配的像素级对齐功能
    /// </summary>
    public static class PixelAlignmentUtil
    {
        /// <summary>
        /// 像素自动对齐：将选中的节点对齐到效果图节点上的位置
        /// </summary>
        public static void AutoAlignToReference()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 请先选中一个节点");
                return;
            }

            var rectTransform = selected.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 选中的对象没有RectTransform组件");
                return;
            }

            // 查找效果图节点（名称为"效果图"）
            GameObject referenceNode = GameObject.Find("效果图");
            if (referenceNode == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 未找到名为'效果图'的节点，请先创建一个名为'效果图'的节点并挂载Image组件");
                return;
            }

            var referenceImage = referenceNode.GetComponent<Image>();
            if (referenceImage == null || referenceImage.sprite == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 效果图节点没有Image组件或没有设置Sprite");
                return;
            }

            // 获取效果图的纹理
            Texture2D referenceTexture = GetTextureFromImage(referenceImage);
            if (referenceTexture == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 无法获取效果图纹理");
                return;
            }

            // 获取选中节点的截图作为模板
            Texture2D template = CaptureNodeScreenshot(rectTransform);
            if (template == null)
            {
                if (referenceTexture != referenceImage.sprite.texture)
                {
                    UnityEngine.Object.DestroyImmediate(referenceTexture);
                }
                Debug.LogWarning("[UIPrefabAssistant] 无法截取节点图像，请确保节点在Scene视图中可见");
                return;
            }

            // 使用优化的模板匹配在效果图中找到最佳匹配位置
            Vector2? matchPosition = FindTemplateMatchFast(referenceTexture, template);
            
            // 清理资源
            UnityEngine.Object.DestroyImmediate(template);
            if (referenceTexture != referenceImage.sprite.texture)
            {
                UnityEngine.Object.DestroyImmediate(referenceTexture);
            }

            if (matchPosition == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 未找到匹配的位置");
                return;
            }

            // 将效果图中的像素坐标转换为世界坐标
            Vector3 worldPos = PixelToWorldPositionInReference(matchPosition.Value, referenceNode, rectTransform);
            
            // 移动节点到匹配位置
            Undo.RecordObject(rectTransform, "像素自动对齐");
            
            // 计算相对于父节点的本地位置
            if (rectTransform.parent is RectTransform parentRT)
            {
                Vector3 localPos = parentRT.InverseTransformPoint(worldPos);
                rectTransform.anchoredPosition = new Vector2(localPos.x, localPos.y);
            }
            else
            {
                rectTransform.position = worldPos;
            }

            EditorUtility.SetDirty(rectTransform.gameObject);
            SceneView.RepaintAll();
        }

        /// <summary>
        /// 截取节点在Scene视图中的区域截图
        /// </summary>
        private static Texture2D CaptureNodeScreenshot(RectTransform rectTransform)
        {
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null) return null;

            Camera sceneCamera = sceneView.camera;
            var sceneViewRect = sceneView.position;

            // 获取节点在世界坐标系中的四个角
            Vector3[] worldCorners = new Vector3[4];
            rectTransform.GetWorldCorners(worldCorners);

            // 将世界坐标转换为Scene视图相机的屏幕坐标
            Vector2 minScreen = sceneCamera.WorldToScreenPoint(worldCorners[0]);
            Vector2 maxScreen = sceneCamera.WorldToScreenPoint(worldCorners[2]);

            // 确保坐标顺序正确
            if (minScreen.x > maxScreen.x)
            {
                float temp = minScreen.x;
                minScreen.x = maxScreen.x;
                maxScreen.x = temp;
            }
            if (minScreen.y > maxScreen.y)
            {
                float temp = minScreen.y;
                minScreen.y = maxScreen.y;
                maxScreen.y = temp;
            }

            // 转换为Scene视图内的像素坐标
            float cameraWidth = sceneCamera.pixelWidth;
            float cameraHeight = sceneCamera.pixelHeight;
            
            int x = Mathf.FloorToInt((minScreen.x / cameraWidth) * sceneViewRect.width);
            int y = Mathf.FloorToInt((1f - maxScreen.y / cameraHeight) * sceneViewRect.height);
            int width = Mathf.CeilToInt((maxScreen.x - minScreen.x) / cameraWidth * sceneViewRect.width);
            int height = Mathf.CeilToInt((maxScreen.y - minScreen.y) / cameraHeight * sceneViewRect.height);

            // 确保区域在范围内
            x = Mathf.Max(0, x);
            y = Mathf.Max(0, y);
            width = Mathf.Min(width, (int)sceneViewRect.width - x);
            height = Mathf.Min(height, (int)sceneViewRect.height - y);

            if (width <= 0 || height <= 0) return null;

            // 使用RenderTexture捕获Scene视图
            RenderTexture renderTexture = RenderTexture.GetTemporary((int)sceneViewRect.width, (int)sceneViewRect.height, 24);
            RenderTexture previous = sceneCamera.targetTexture;
            sceneCamera.targetTexture = renderTexture;
            sceneCamera.Render();
            sceneCamera.targetTexture = previous;

            RenderTexture.active = renderTexture;
            Texture2D fullScreenshot = new Texture2D((int)sceneViewRect.width, (int)sceneViewRect.height, TextureFormat.RGB24, false);
            fullScreenshot.ReadPixels(new Rect(0, 0, sceneViewRect.width, sceneViewRect.height), 0, 0);
            fullScreenshot.Apply();

            // 提取节点区域
            Texture2D nodeScreenshot = new Texture2D(width, height, TextureFormat.RGB24, false);
            Color[] pixels = fullScreenshot.GetPixels(x, fullScreenshot.height - y - height, width, height);
            nodeScreenshot.SetPixels(pixels);
            nodeScreenshot.Apply();

            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(renderTexture);
            UnityEngine.Object.DestroyImmediate(fullScreenshot);

            return nodeScreenshot;
        }

        /// <summary>
        /// 从Image组件获取纹理
        /// </summary>
        private static Texture2D GetTextureFromImage(Image image)
        {
            if (image.sprite == null) return null;

            Texture2D texture = image.sprite.texture;
            if (texture == null) return null;

            // 如果sprite有裁剪区域，需要提取实际显示的部分
            Rect spriteRect = image.sprite.rect;
            if (spriteRect.width != texture.width || spriteRect.height != texture.height || 
                spriteRect.x != 0 || spriteRect.y != 0)
            {
                // 提取sprite的实际区域
                int x = Mathf.FloorToInt(spriteRect.x);
                int y = Mathf.FloorToInt(spriteRect.y);
                int width = Mathf.FloorToInt(spriteRect.width);
                int height = Mathf.FloorToInt(spriteRect.height);

                Texture2D extracted = new Texture2D(width, height, TextureFormat.RGB24, false);
                Color[] pixels = texture.GetPixels(x, y, width, height);
                extracted.SetPixels(pixels);
                extracted.Apply();
                return extracted;
            }

            // 如果sprite覆盖整个纹理，直接返回（不复制，避免内存浪费）
            return texture;
        }

        /// <summary>
        /// 高精度模板匹配（多尺度搜索 + 零均值归一化互相关ZNCC + 边缘增强）
        /// </summary>
        private static Vector2? FindTemplateMatchFast(Texture2D sceneImage, Texture2D template)
        {
            if (sceneImage == null || template == null) return null;
            if (template.width > sceneImage.width || template.height > sceneImage.height) return null;

            // 多尺度搜索：先粗后细
            // 第一遍：大步长粗略搜索（使用快速SAD预筛选）
            const int coarseStep = 20;
            float bestSAD = float.MaxValue;
            Vector2 bestPosition = Vector2.zero;

            int searchWidth = sceneImage.width - template.width;
            int searchHeight = sceneImage.height - template.height;

            // 粗略搜索：使用SAD快速筛选候选位置
            for (int y = 0; y < searchHeight; y += coarseStep)
            {
                for (int x = 0; x < searchWidth; x += coarseStep)
                {
                    float sad = CalculateSAD(sceneImage, template, x, y, 8); // 大采样步长
                    if (sad < bestSAD)
                    {
                        bestSAD = sad;
                        bestPosition = new Vector2(x, y);
                    }
                }
            }

            // 如果粗略搜索没有找到合理的结果，返回null
            const float maxSADThreshold = 0.45f;
            if (bestSAD > maxSADThreshold)
            {
                return null;
            }

            // 第二遍：在最佳位置附近使用ZNCC精细搜索
            int refineRadius = coarseStep + 4;
            int refineX = Mathf.Max(0, Mathf.FloorToInt(bestPosition.x) - refineRadius);
            int refineY = Mathf.Max(0, Mathf.FloorToInt(bestPosition.y) - refineRadius);
            int refineWidth = Mathf.Min(refineRadius * 2, searchWidth - refineX);
            int refineHeight = Mathf.Min(refineRadius * 2, searchHeight - refineY);

            float bestZNCC = float.MinValue;
            const int fineStep = 2;

            for (int y = refineY; y < refineY + refineHeight; y += fineStep)
            {
                for (int x = refineX; x < refineX + refineWidth; x += fineStep)
                {
                    float zncc = CalculateZNCC(sceneImage, template, x, y, 2); // 中等采样
                    if (zncc > bestZNCC)
                    {
                        bestZNCC = zncc;
                        bestPosition = new Vector2(x, y);
                    }
                }
            }

            // 如果ZNCC匹配度太低，返回null
            const float minZNCCThreshold = 0.65f;
            if (bestZNCC < minZNCCThreshold)
            {
                return null;
            }

            // 第三遍：在最终位置进行像素级精确搜索（使用完整ZNCC）
            refineX = Mathf.Max(0, Mathf.FloorToInt(bestPosition.x) - fineStep);
            refineY = Mathf.Max(0, Mathf.FloorToInt(bestPosition.y) - fineStep);
            refineWidth = Mathf.Min(fineStep * 2, searchWidth - refineX);
            refineHeight = Mathf.Min(fineStep * 2, searchHeight - refineY);

            bestZNCC = float.MinValue;

            for (int y = refineY; y < refineY + refineHeight && y < searchHeight; y++)
            {
                for (int x = refineX; x < refineX + refineWidth && x < searchWidth; x++)
                {
                    // 使用完整采样，结合颜色和边缘信息
                    float zncc = CalculateZNCC(sceneImage, template, x, y, 1); // 完整采样
                    if (zncc > bestZNCC)
                    {
                        bestZNCC = zncc;
                        bestPosition = new Vector2(x, y);
                    }
                }
            }

            // 返回匹配位置的中心点
            return bestPosition + new Vector2(template.width * 0.5f, template.height * 0.5f);
        }

        /// <summary>
        /// 计算SAD（Sum of Absolute Differences）- 用于快速预筛选
        /// </summary>
        private static float CalculateSAD(Texture2D sceneImage, Texture2D template, int offsetX, int offsetY, int sampleStep)
        {
            float sum = 0f;
            int pixelCount = 0;

            for (int ty = 0; ty < template.height; ty += sampleStep)
            {
                for (int tx = 0; tx < template.width; tx += sampleStep)
                {
                    int sx = offsetX + tx;
                    int sy = offsetY + ty;

                    if (sx >= sceneImage.width || sy >= sceneImage.height) continue;

                    Color templatePixel = template.GetPixel(tx, ty);
                    Color scenePixel = sceneImage.GetPixel(sx, sy);

                    // 使用RGB三通道的绝对差，比灰度更准确
                    float diff = Mathf.Abs(templatePixel.r - scenePixel.r) +
                                 Mathf.Abs(templatePixel.g - scenePixel.g) +
                                 Mathf.Abs(templatePixel.b - scenePixel.b);
                    sum += diff;
                    pixelCount++;
                }
            }

            return pixelCount > 0 ? sum / (pixelCount * 3f) : float.MaxValue; // 归一化到[0,1]
        }

        /// <summary>
        /// 计算零均值归一化互相关（ZNCC）- 最高精度匹配算法
        /// 使用RGB三通道，对光照变化和对比度变化具有鲁棒性
        /// </summary>
        private static float CalculateZNCC(Texture2D sceneImage, Texture2D template, int offsetX, int offsetY, int sampleStep)
        {
            // 第一遍：计算均值
            float templateMeanR = 0f, templateMeanG = 0f, templateMeanB = 0f;
            float sceneMeanR = 0f, sceneMeanG = 0f, sceneMeanB = 0f;
            int pixelCount = 0;

            for (int ty = 0; ty < template.height; ty += sampleStep)
            {
                for (int tx = 0; tx < template.width; tx += sampleStep)
                {
                    int sx = offsetX + tx;
                    int sy = offsetY + ty;

                    if (sx >= sceneImage.width || sy >= sceneImage.height) continue;

                    Color templatePixel = template.GetPixel(tx, ty);
                    Color scenePixel = sceneImage.GetPixel(sx, sy);

                    templateMeanR += templatePixel.r;
                    templateMeanG += templatePixel.g;
                    templateMeanB += templatePixel.b;
                    sceneMeanR += scenePixel.r;
                    sceneMeanG += scenePixel.g;
                    sceneMeanB += scenePixel.b;
                    pixelCount++;
                }
            }

            if (pixelCount == 0) return 0f;

            templateMeanR /= pixelCount;
            templateMeanG /= pixelCount;
            templateMeanB /= pixelCount;
            sceneMeanR /= pixelCount;
            sceneMeanG /= pixelCount;
            sceneMeanB /= pixelCount;

            // 第二遍：计算ZNCC
            float sumR = 0f, sumG = 0f, sumB = 0f;
            float templateVarR = 0f, templateVarG = 0f, templateVarB = 0f;
            float sceneVarR = 0f, sceneVarG = 0f, sceneVarB = 0f;

            for (int ty = 0; ty < template.height; ty += sampleStep)
            {
                for (int tx = 0; tx < template.width; tx += sampleStep)
                {
                    int sx = offsetX + tx;
                    int sy = offsetY + ty;

                    if (sx >= sceneImage.width || sy >= sceneImage.height) continue;

                    Color templatePixel = template.GetPixel(tx, ty);
                    Color scenePixel = sceneImage.GetPixel(sx, sy);

                    // 零均值
                    float tR = templatePixel.r - templateMeanR;
                    float tG = templatePixel.g - templateMeanG;
                    float tB = templatePixel.b - templateMeanB;
                    float sR = scenePixel.r - sceneMeanR;
                    float sG = scenePixel.g - sceneMeanG;
                    float sB = scenePixel.b - sceneMeanB;

                    // 互相关
                    sumR += tR * sR;
                    sumG += tG * sG;
                    sumB += tB * sB;

                    // 方差
                    templateVarR += tR * tR;
                    templateVarG += tG * tG;
                    templateVarB += tB * tB;
                    sceneVarR += sR * sR;
                    sceneVarG += sG * sG;
                    sceneVarB += sB * sB;
                }
            }

            // 计算三通道的ZNCC
            float znccR = 0f, znccG = 0f, znccB = 0f;
            
            float denomR = Mathf.Sqrt(templateVarR * sceneVarR);
            if (denomR > 0.0001f) znccR = sumR / denomR;

            float denomG = Mathf.Sqrt(templateVarG * sceneVarG);
            if (denomG > 0.0001f) znccG = sumG / denomG;

            float denomB = Mathf.Sqrt(templateVarB * sceneVarB);
            if (denomB > 0.0001f) znccB = sumB / denomB;

            // 返回三通道的加权平均（绿色通道权重更高，因为人眼对绿色更敏感）
            return znccR * 0.3f + znccG * 0.4f + znccB * 0.3f;
        }

        /// <summary>
        /// 将效果图中的像素坐标转换为世界坐标
        /// </summary>
        private static Vector3 PixelToWorldPositionInReference(Vector2 pixelPos, GameObject referenceNode, RectTransform targetRectTransform)
        {
            var referenceRectTransform = referenceNode.GetComponent<RectTransform>();
            if (referenceRectTransform == null)
            {
                Debug.LogWarning("[UIPrefabAssistant] 效果图节点没有RectTransform组件");
                return targetRectTransform.position;
            }

            var referenceImage = referenceNode.GetComponent<Image>();
            if (referenceImage == null || referenceImage.sprite == null)
            {
                return targetRectTransform.position;
            }

            // 获取效果图的实际显示尺寸
            Rect spriteRect = referenceImage.sprite.rect;
            float textureWidth = spriteRect.width;
            float textureHeight = spriteRect.height;

            // 获取效果图RectTransform的尺寸
            Rect referenceRect = referenceRectTransform.rect;
            float displayWidth = referenceRect.width;
            float displayHeight = referenceRect.height;

            // 将纹理像素坐标转换为RectTransform的本地坐标
            float normalizedX = pixelPos.x / textureWidth;
            float normalizedY = 1f - (pixelPos.y / textureHeight); // Y轴翻转

            // 转换为RectTransform的本地坐标（从左上角开始）
            float localX = (normalizedX - 0.5f) * displayWidth;
            float localY = (0.5f - normalizedY) * displayHeight;

            // 转换为世界坐标
            Vector3 localPos = new Vector3(localX, localY, 0);
            Vector3 worldPos = referenceRectTransform.TransformPoint(localPos);

            return worldPos;
        }
    }
}

