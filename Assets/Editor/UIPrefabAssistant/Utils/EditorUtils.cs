using UnityEditor;
using UnityEngine;

namespace UIPrefabAssistant.Utils
{
    /// <summary>
    /// 编辑器通用工具
    /// </summary>
    public static class EditorUtils
    {
        private const string NODE_NAME_PREFIX_KEY = "UIPrefabAssistant.NodeNamePrefix";
        private const string NEXT_NODE_ID_KEY = "UIPrefabAssistant.NextNodeId";

        public static string NextNodeName()
        {
            var prefix = EditorPrefs.GetString(NODE_NAME_PREFIX_KEY, "n");
            var id = EditorPrefs.GetInt(NEXT_NODE_ID_KEY, 1);

            string name;
            int attempts = 0;

            do
            {
                name = prefix + id;
                if (GameObject.Find(name) == null) break;
                id++;
            } while (++attempts < 1000);

            EditorPrefs.SetInt(NEXT_NODE_ID_KEY, id + 1);
            return name;
        }

        public static void DrawBorder(Rect rect, float thickness, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static bool IsUINode(GameObject go) => go != null && go.name.StartsWith("n");
    }
}

