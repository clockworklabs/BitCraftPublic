using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefBool : UserPref<bool>
    {
        public UserPrefBool(string label, bool defaultValue, [CallerMemberName] string name = "") : base(label, defaultValue, name) { }

        protected override bool GetFromPlayerPrefs(string name, bool defaultValue) => PlayerPrefs.GetInt(name, defaultValue ? 1 : 0) == 1;
        protected override void SetInPlayerPrefs(string name, bool value) => PlayerPrefs.SetInt(name, value ? 1 : 0);
    }
}