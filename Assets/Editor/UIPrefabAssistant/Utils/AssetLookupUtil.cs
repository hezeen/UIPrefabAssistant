using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 统一的资源查找工具：按名称从 AssetDatabase 查找，并带缓存（包含“找不到”的负缓存）。
    /// 说明：FindAssets 在大项目里很重，必须避免在 OnGUI/SceneGUI 每帧调用。
    /// </summary>
    public static class AssetLookupUtil
    {
        private struct CacheKey : IEquatable<CacheKey>
        {
            public Type Type;
            public string Name;

            public bool Equals(CacheKey other) =>
                Type == other.Type && string.Equals(Name, other.Name, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is CacheKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((Type != null ? Type.GetHashCode() : 0) * 397) ^ (Name != null ? Name.GetHashCode() : 0);
                }
            }
        }

        private const int CACHE_LIMIT = 2000;
        private static readonly Dictionary<CacheKey, UnityEngine.Object> _cache = new Dictionary<CacheKey, UnityEngine.Object>();

        public static void InvalidateCache()
        {
            _cache.Clear();
        }

        public static Sprite FindSpriteByName(string name) => FindAssetByName<Sprite>(name);
        public static Texture FindTextureByName(string name) => FindAssetByName<Texture>(name);

        public static T FindAssetByName<T>(string name) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(name)) return null;
            name = name.Trim();
            if (name.Length == 0) return null;

            var key = new CacheKey { Type = typeof(T), Name = name };
            if (_cache.TryGetValue(key, out var cached))
            {
                return cached as T;
            }

            if (_cache.Count > CACHE_LIMIT)
            {
                _cache.Clear();
            }

            // 编辑器侧资源查找
            string typeName =
                typeof(T) == typeof(Sprite) ? "Sprite" :
                typeof(T) == typeof(Texture) ? "Texture2D" :
                typeof(T).Name;

            string safeName = name.Contains("\"", StringComparison.Ordinal) ? name.Replace("\"", "", StringComparison.Ordinal) : name;
            string[] guids = AssetDatabase.FindAssets($"\"{safeName}\" t:{typeName}");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                _cache[key] = asset;
                return asset;
            }

            // 负缓存：找不到也缓存
            _cache[key] = null;
            return null;
        }
    }
}


