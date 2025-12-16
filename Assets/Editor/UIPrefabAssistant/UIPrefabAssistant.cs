using UnityEditor;
using UIPrefabAssistant.Core;

namespace UIPrefabAssistant
{
    /// <summary>
    /// UIPrefabAssistant - 主入口
    /// </summary>
    [InitializeOnLoad]
    public static class UIPrefabAssistant
    {
        [MenuItem("Tools/UI Prefab Editor/Toggle %#u")]
        public static void Toggle() => UIEditorCore.Toggle();

        [MenuItem("Tools/UI Prefab Editor/Toggle %#u", true)]
        public static bool ToggleValidate()
        {
            Menu.SetChecked("Tools/UI Prefab Editor/Toggle", UIEditorCore.IsEnabled);
            return true;
        }
    }
}
