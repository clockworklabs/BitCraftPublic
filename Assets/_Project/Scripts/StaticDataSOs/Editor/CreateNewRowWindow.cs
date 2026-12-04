#if ODIN_INSPECTOR
using System;
using System.IO;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.StaticData
{
    [Serializable]
    public class CreateNewRowWindow : OdinEditorWindow
    {
        [HideLabel, InlineEditor]
        public StaticDataScriptableObject obj;
        private Action<StaticDataScriptableObject> _onCreated;

        public static void Open(StaticDataScriptableObject obj, Action<StaticDataScriptableObject> onCreated)
        {
            var w = GetWindow<CreateNewRowWindow>();
            w.obj = obj;
            w._onCreated = onCreated;
            w.Show();
        }

        [Button(Icon = SdfIconType.FileEarmark, ButtonHeight = 30)]
        public void Create()
        {
            obj.SaveToFile();
            _onCreated?.Invoke(obj);
            Close();
        }
    }
}
#endif