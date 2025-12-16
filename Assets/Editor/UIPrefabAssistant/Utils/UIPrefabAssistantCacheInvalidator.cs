using UnityEditor;
using UIPrefabAssistant.Data;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 统一管理编辑器侧缓存的失效时机，避免资源/配置变更后仍读取旧缓存。
    /// </summary>
    [InitializeOnLoad]
    public static class UIPrefabAssistantCacheInvalidator
    {
        static UIPrefabAssistantCacheInvalidator()
        {
            // 项目资源结构变化（导入、删除、重命名、移动等）时触发
            EditorApplication.projectChanged += InvalidateAll;
        }

        private static void InvalidateAll()
        {
            UIPrefabAssistantConfig.InvalidateConfigCache();
            AssetLookupUtil.InvalidateCache();
        }
    }

    /// <summary>
    /// 更精确的资源变更回调（导入管线触发），用于及时清理缓存。
    /// </summary>
    internal sealed class UIPrefabAssistantAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            // 这里选择简单可靠：只要资源有变动就清缓存（避免各种边界条件）
            UIPrefabAssistantConfig.InvalidateConfigCache();
            AssetLookupUtil.InvalidateCache();
        }
    }
}


