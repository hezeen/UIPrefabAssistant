using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 对齐辅助工具类 - 提供各种对齐和分布功能
    /// </summary>
    public static class AlignmentUtil
    {
        /// <summary>
        /// 对齐类型
        /// </summary>
        public enum AlignType
        {
            Left,       // 左对齐
            Center,     // 水平居中
            Right,      // 右对齐
            Top,        // 上对齐
            Middle,     // 垂直居中
            Bottom      // 下对齐
        }

        /// <summary>
        /// 分布类型
        /// </summary>
        public enum DistributeType
        {
            Horizontal, // 水平等距分布
            Vertical    // 垂直等距分布
        }

        /// <summary>
        /// 获取所有选中的UI节点（RectTransform）
        /// </summary>
        private static List<RectTransform> GetSelectedRectTransforms()
        {
            var list = new List<RectTransform>();
            foreach (var obj in Selection.gameObjects)
            {
                var rt = obj.GetComponent<RectTransform>();
                if (rt != null)
                {
                    list.Add(rt);
                }
            }
            return list;
        }

        /// <summary>
        /// 对齐选中的节点（每个节点相对于其父节点对齐）
        /// </summary>
        public static void Align(AlignType alignType)
        {
            var rects = GetSelectedRectTransforms();
            if (rects.Count == 0) return;

            Undo.RecordObjects(rects.Cast<Object>().ToArray(), $"对齐: {alignType}");

            // 每个节点相对于其父节点对齐
            foreach (var rt in rects)
            {
                var parent = rt.parent as RectTransform;
                if (parent == null) continue;

                switch (alignType)
                {
                    case AlignType.Left:
                        AlignToParentLeft(rt, parent);
                        break;
                    case AlignType.Center:
                        AlignToParentCenter(rt, parent);
                        break;
                    case AlignType.Right:
                        AlignToParentRight(rt, parent);
                        break;
                    case AlignType.Top:
                        AlignToParentTop(rt, parent);
                        break;
                    case AlignType.Middle:
                        AlignToParentMiddle(rt, parent);
                        break;
                    case AlignType.Bottom:
                        AlignToParentBottom(rt, parent);
                        break;
                }
            }

            // 标记所有修改的对象为dirty
            foreach (var rt in rects)
            {
                EditorUtility.SetDirty(rt.gameObject);
            }
        }

        /// <summary>
        /// 获取RectTransform的左边界（在本地坐标系中）
        /// </summary>
        private static float GetLeftEdge(RectTransform rt)
        {
            return rt.anchoredPosition.x - rt.rect.width * rt.pivot.x;
        }

        /// <summary>
        /// 获取RectTransform的右边界（在本地坐标系中）
        /// </summary>
        private static float GetRightEdge(RectTransform rt)
        {
            return rt.anchoredPosition.x + rt.rect.width * (1f - rt.pivot.x);
        }

        /// <summary>
        /// 获取RectTransform的上边界（在本地坐标系中）
        /// </summary>
        private static float GetTopEdge(RectTransform rt)
        {
            return rt.anchoredPosition.y + rt.rect.height * (1f - rt.pivot.y);
        }

        /// <summary>
        /// 获取RectTransform的下边界（在本地坐标系中）
        /// </summary>
        private static float GetBottomEdge(RectTransform rt)
        {
            return rt.anchoredPosition.y - rt.rect.height * rt.pivot.y;
        }

        /// <summary>
        /// 设置RectTransform的左边界位置
        /// </summary>
        private static void SetLeftEdge(RectTransform rt, float leftEdge)
        {
            var pos = rt.anchoredPosition;
            pos.x = leftEdge + rt.rect.width * rt.pivot.x;
            rt.anchoredPosition = pos;
        }

        /// <summary>
        /// 设置RectTransform的右边界位置
        /// </summary>
        private static void SetRightEdge(RectTransform rt, float rightEdge)
        {
            var pos = rt.anchoredPosition;
            pos.x = rightEdge - rt.rect.width * (1f - rt.pivot.x);
            rt.anchoredPosition = pos;
        }

        /// <summary>
        /// 设置RectTransform的上边界位置
        /// </summary>
        private static void SetTopEdge(RectTransform rt, float topEdge)
        {
            var pos = rt.anchoredPosition;
            pos.y = topEdge - rt.rect.height * (1f - rt.pivot.y);
            rt.anchoredPosition = pos;
        }

        /// <summary>
        /// 设置RectTransform的下边界位置
        /// </summary>
        private static void SetBottomEdge(RectTransform rt, float bottomEdge)
        {
            var pos = rt.anchoredPosition;
            pos.y = bottomEdge + rt.rect.height * rt.pivot.y;
            rt.anchoredPosition = pos;
        }

        /// <summary>
        /// 获取父节点的左边界（在父节点的本地坐标系中）
        /// </summary>
        private static float GetParentLeftEdge(RectTransform parent)
        {
            return -parent.rect.width * parent.pivot.x;
        }

        /// <summary>
        /// 获取父节点的右边界（在父节点的本地坐标系中）
        /// </summary>
        private static float GetParentRightEdge(RectTransform parent)
        {
            return parent.rect.width * (1f - parent.pivot.x);
        }

        /// <summary>
        /// 获取父节点的上边界（在父节点的本地坐标系中）
        /// </summary>
        private static float GetParentTopEdge(RectTransform parent)
        {
            return parent.rect.height * (1f - parent.pivot.y);
        }

        /// <summary>
        /// 获取父节点的下边界（在父节点的本地坐标系中）
        /// </summary>
        private static float GetParentBottomEdge(RectTransform parent)
        {
            return -parent.rect.height * parent.pivot.y;
        }

        /// <summary>
        /// 相对于父节点左对齐
        /// </summary>
        private static void AlignToParentLeft(RectTransform rt, RectTransform parent)
        {
            float parentLeft = GetParentLeftEdge(parent);
            SetLeftEdge(rt, parentLeft);
        }

        /// <summary>
        /// 相对于父节点水平居中对齐
        /// </summary>
        private static void AlignToParentCenter(RectTransform rt, RectTransform parent)
        {
            var pos = rt.anchoredPosition;
            pos.x = 0f; // 父节点的中心是0
            rt.anchoredPosition = pos;
        }

        /// <summary>
        /// 相对于父节点右对齐
        /// </summary>
        private static void AlignToParentRight(RectTransform rt, RectTransform parent)
        {
            float parentRight = GetParentRightEdge(parent);
            SetRightEdge(rt, parentRight);
        }

        /// <summary>
        /// 相对于父节点上对齐
        /// </summary>
        private static void AlignToParentTop(RectTransform rt, RectTransform parent)
        {
            float parentTop = GetParentTopEdge(parent);
            SetTopEdge(rt, parentTop);
        }

        /// <summary>
        /// 相对于父节点垂直居中对齐
        /// </summary>
        private static void AlignToParentMiddle(RectTransform rt, RectTransform parent)
        {
            var pos = rt.anchoredPosition;
            pos.y = 0f; // 父节点的中心是0
            rt.anchoredPosition = pos;
        }

        /// <summary>
        /// 相对于父节点下对齐
        /// </summary>
        private static void AlignToParentBottom(RectTransform rt, RectTransform parent)
        {
            float parentBottom = GetParentBottomEdge(parent);
            SetBottomEdge(rt, parentBottom);
        }

        /// <summary>
        /// 等距分布选中的节点
        /// </summary>
        public static void Distribute(DistributeType distributeType)
        {
            var rects = GetSelectedRectTransforms();
            if (rects.Count < 3) return;

            Undo.RecordObjects(rects.Cast<Object>().ToArray(), $"分布: {distributeType}");

            if (distributeType == DistributeType.Horizontal)
            {
                DistributeHorizontal(rects);
            }
            else
            {
                DistributeVertical(rects);
            }

            // 标记所有修改的对象为dirty
            foreach (var rt in rects)
            {
                EditorUtility.SetDirty(rt.gameObject);
            }
        }

        /// <summary>
        /// 水平等距分布
        /// </summary>
        private static void DistributeHorizontal(List<RectTransform> rects)
        {
            // 按左边界排序
            var sorted = rects.OrderBy(GetLeftEdge).ToList();
            
            float firstLeft = GetLeftEdge(sorted.First());
            float lastRight = GetRightEdge(sorted.Last());
            float totalWidth = lastRight - firstLeft;
            
            float totalItemWidth = sorted.Sum(rt => rt.rect.width);
            float spacing = (totalWidth - totalItemWidth) / (sorted.Count - 1);

            float currentLeft = firstLeft;
            foreach (var rt in sorted)
            {
                SetLeftEdge(rt, currentLeft);
                currentLeft += rt.rect.width + spacing;
            }
        }

        /// <summary>
        /// 垂直等距分布
        /// </summary>
        private static void DistributeVertical(List<RectTransform> rects)
        {
            // 按下边界排序
            var sorted = rects.OrderBy(GetBottomEdge).ToList();
            
            float firstBottom = GetBottomEdge(sorted.First());
            float lastTop = GetTopEdge(sorted.Last());
            float totalHeight = lastTop - firstBottom;
            
            float totalItemHeight = sorted.Sum(rt => rt.rect.height);
            float spacing = (totalHeight - totalItemHeight) / (sorted.Count - 1);

            float currentBottom = firstBottom;
            foreach (var rt in sorted)
            {
                SetBottomEdge(rt, currentBottom);
                currentBottom += rt.rect.height + spacing;
            }
        }

        /// <summary>
        /// 递归获取所有子节点（包括嵌套的子节点）
        /// </summary>
        private static void GetAllChildrenRecursive(RectTransform parent, List<RectTransform> result)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                var childRT = child.GetComponent<RectTransform>();
                if (childRT != null && childRT.gameObject.activeSelf)
                {
                    result.Add(childRT);
                    // 递归获取子节点的子节点
                    GetAllChildrenRecursive(childRT, result);
                }
            }
        }

        /// <summary>
        /// 组合选中的节点：为选中的节点添加父物体
        /// 父物体大小为所有选中子节点最左上角-最右下角组合起来的区域
        /// 不影响选中子物体的位置
        /// </summary>
        public static void GroupNodes()
        {
            var selected = Selection.gameObjects;
            if (selected == null || selected.Length < 2) return;

            var rects = new List<RectTransform>();
            foreach (var obj in selected)
            {
                var rt = obj.GetComponent<RectTransform>();
                if (rt != null) rects.Add(rt);
            }

            if (rects.Count < 2) return;

            // 检查是否有共同的父节点
            var commonParent = rects[0].parent;
            bool allSameParent = rects.All(rt => rt.parent == commonParent);
            if (!allSameParent)
            {
                Debug.LogWarning("[UIPrefabAssistant] 选中的节点必须具有相同的父节点");
                return;
            }

            // 计算所有选中节点的边界（世界坐标）
            float minWorldX = float.MaxValue, maxWorldX = float.MinValue;
            float minWorldY = float.MaxValue, maxWorldY = float.MinValue;

            foreach (var rt in rects)
            {
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    minWorldX = Mathf.Min(minWorldX, corner.x);
                    maxWorldX = Mathf.Max(maxWorldX, corner.x);
                    minWorldY = Mathf.Min(minWorldY, corner.y);
                    maxWorldY = Mathf.Max(maxWorldY, corner.y);
                }
            }

            // 创建新的父物体
            var parentGO = new GameObject("Group");
            var parentRT = parentGO.AddComponent<RectTransform>();
            
            // 设置父物体的父节点
            parentRT.SetParent(commonParent, false);

            // 计算父物体的大小和位置（在父节点的本地坐标系中）
            Vector3 minWorldCorner = new Vector3(minWorldX, minWorldY, 0);
            Vector3 maxWorldCorner = new Vector3(maxWorldX, maxWorldY, 0);
            
            Vector3 minLocalCorner = commonParent.InverseTransformPoint(minWorldCorner);
            Vector3 maxLocalCorner = commonParent.InverseTransformPoint(maxWorldCorner);

            // 计算中心点和大小
            float centerX = (minLocalCorner.x + maxLocalCorner.x) * 0.5f;
            float centerY = (minLocalCorner.y + maxLocalCorner.y) * 0.5f;
            float width = maxLocalCorner.x - minLocalCorner.x;
            float height = maxLocalCorner.y - minLocalCorner.y;

            // 保存所有子节点的世界位置
            var childWorldPositions = new Dictionary<RectTransform, Vector3>();
            foreach (var rt in rects)
            {
                childWorldPositions[rt] = rt.position;
            }

            // 设置父物体的大小和位置
            parentRT.sizeDelta = new Vector2(width, height);
            parentRT.anchoredPosition = new Vector2(centerX, centerY);

            // 将所有选中的节点移动到新父物体下，保持世界位置不变
            Undo.RegisterCreatedObjectUndo(parentGO, "组合节点");
            foreach (var rt in rects)
            {
                Undo.SetTransformParent(rt, parentRT, "组合节点");
                rt.position = childWorldPositions[rt];
            }

            Selection.activeGameObject = parentGO;
            EditorUtility.SetDirty(parentGO);
        }

        /// <summary>
        /// 取消组合：移除选中的节点，将其子节点提升到该节点的父级
        /// 不影响子物体的位置
        /// 支持多个选中：可以同时取消多个节点的组合
        /// </summary>
        public static void UngroupNodes()
        {
            var selected = Selection.gameObjects;
            if (selected == null || selected.Length == 0) return;

            var nodesToRemove = new List<GameObject>();
            var allChildrenToMove = new List<(Transform child, Transform newParent, Vector3 worldPos)>();

            // 遍历所有选中的节点
            foreach (var selectedObj in selected)
            {
                if (selectedObj == null) continue;

                var transform = selectedObj.transform;
                
                // 检查是否有子节点
                if (transform.childCount == 0) continue;

                // 获取该节点的父节点（子节点将移动到这里）
                var parent = transform.parent;
                if (parent == null)
                {
                    Debug.LogWarning($"[UIPrefabAssistant] 节点 {selectedObj.name} 没有父节点，无法取消组合");
                    continue;
                }

                // 保存所有子节点的世界位置
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    var childRT = child.GetComponent<RectTransform>();
                    if (childRT != null)
                    {
                        var worldPos = childRT.position;
                        allChildrenToMove.Add((child, parent, worldPos));
                    }
                }

                // 标记该节点待删除
                nodesToRemove.Add(selectedObj);
            }

            if (nodesToRemove.Count == 0)
            {
                Debug.LogWarning("[UIPrefabAssistant] 选中的节点都没有子节点，无法取消组合");
                return;
            }

            // 执行取消组合操作
            var newSelection = new List<GameObject>();

            // 先将所有子节点移动到新的父节点下，保持世界位置不变
            foreach (var (child, newParent, worldPos) in allChildrenToMove)
            {
                Undo.SetTransformParent(child, newParent, "取消组合");
                var childRT = child.GetComponent<RectTransform>();
                if (childRT != null)
                {
                    childRT.position = worldPos;
                    newSelection.Add(childRT.gameObject);
                }
            }

            // 删除被取消组合的节点
            foreach (var nodeToRemove in nodesToRemove)
            {
                Undo.DestroyObjectImmediate(nodeToRemove);
            }

            // 选中第一个移动的子节点
            if (newSelection.Count > 0)
            {
                Selection.objects = newSelection.ToArray();
            }
        }

        /// <summary>
        /// 设置选中节点与父节点相同宽度（支持多选）
        /// </summary>
        public static void SetSameWidthAsParent()
        {
            var rects = GetSelectedRectTransforms();
            if (rects.Count == 0) return;

            Undo.RecordObjects(rects.Cast<Object>().ToArray(), "设置相同宽度");

            foreach (var rt in rects)
            {
                if (rt.parent is RectTransform parentRT)
                {
                    var sizeDelta = rt.sizeDelta;
                    sizeDelta.x = parentRT.rect.width;
                    rt.sizeDelta = sizeDelta;
                    EditorUtility.SetDirty(rt.gameObject);
                }
            }
        }

        /// <summary>
        /// 设置选中节点与父节点相同高度（支持多选）
        /// </summary>
        public static void SetSameHeightAsParent()
        {
            var rects = GetSelectedRectTransforms();
            if (rects.Count == 0) return;

            Undo.RecordObjects(rects.Cast<Object>().ToArray(), "设置相同高度");

            foreach (var rt in rects)
            {
                if (rt.parent is RectTransform parentRT)
                {
                    var sizeDelta = rt.sizeDelta;
                    sizeDelta.y = parentRT.rect.height;
                    rt.sizeDelta = sizeDelta;
                    EditorUtility.SetDirty(rt.gameObject);
                }
            }
        }

        /// <summary>
        /// 父物体自适应子物体大小（子物体位置不变，只调整父物体大小和位置）
        /// 计算所有子节点（包括嵌套）的边界，调整父物体使其包含所有子节点
        /// </summary>
        public static void FitParentToChildren()
        {
            var selected = Selection.activeGameObject;
            if (selected == null) return;

            var parentRT = selected.GetComponent<RectTransform>();
            if (parentRT == null) return;

            // 递归获取所有子节点（包括嵌套的）
            var allChildren = new List<RectTransform>();
            GetAllChildrenRecursive(parentRT, allChildren);

            if (allChildren.Count == 0) return;

            Undo.RecordObject(parentRT, "父物体自适应子物体大小");
            
            // 保存所有子节点的本地位置（相对于父物体）
            var childLocalPositions = new Dictionary<RectTransform, Vector2>();
            foreach (var child in allChildren)
            {
                childLocalPositions[child] = child.anchoredPosition;
            }

            // 计算所有子节点在父节点本地坐标系下的边界
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            foreach (var child in allChildren)
            {
                // 获取子节点的四个角在父节点坐标系中的位置
                Vector2 childMin = new Vector2(
                    child.anchoredPosition.x - child.rect.width * child.pivot.x,
                    child.anchoredPosition.y - child.rect.height * child.pivot.y
                );
                Vector2 childMax = new Vector2(
                    child.anchoredPosition.x + child.rect.width * (1f - child.pivot.x),
                    child.anchoredPosition.y + child.rect.height * (1f - child.pivot.y)
                );

                minX = Mathf.Min(minX, childMin.x);
                maxX = Mathf.Max(maxX, childMax.x);
                minY = Mathf.Min(minY, childMin.y);
                maxY = Mathf.Max(maxY, childMax.y);
            }

            // 计算padding（在本地坐标系中）
            const float padding = 5f;
            minX -= padding;
            maxX += padding;
            minY -= padding;
            maxY += padding;

            // 计算新的中心点和尺寸
            float newCenterX = (minX + maxX) * 0.5f;
            float newCenterY = (minY + maxY) * 0.5f;
            float newWidth = maxX - minX;
            float newHeight = maxY - minY;

            // 计算父物体中心点的偏移量
            Vector2 centerOffset = new Vector2(newCenterX, newCenterY);

            // 设置父物体的新尺寸
            parentRT.sizeDelta = new Vector2(newWidth, newHeight);

            // 调整父物体的位置（使其中心移动到计算出的中心）
            parentRT.anchoredPosition += centerOffset;

            // 恢复所有子节点的本地位置，并减去父物体的偏移
            foreach (var kvp in childLocalPositions)
            {
                kvp.Key.anchoredPosition = kvp.Value - centerOffset;
            }

            EditorUtility.SetDirty(parentRT.gameObject);
        }

        /// <summary>
        /// 像素自动对齐：将选中的节点对齐到效果图节点上的位置
        /// </summary>
        public static void AutoAlignToReference()
        {
            PixelAlignmentUtil.AutoAlignToReference();
        }
    }
}

