using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefString : UserPref<string>
    {
        public UserPrefString(string label, string defaultValue, [CallerMemberName] string name = "") : base(label, defaultValue, name) { }

        protected override string GetFromPlayerPrefs(string name, string defaultValue) => PlayerPrefs.GetString(name, defaultValue);
        protected override void SetInPlayerPrefs(string name, string value) => PlayerPrefs.SetString(name, value);
    }
}