using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefInt : UserPref<int>
    {
        public Vector2Int? Range { get; }

        public UserPrefInt(string label, int defaultValue, Vector2Int? range = null, [CallerMemberName] string name = "") : base(label, defaultValue, name)
        {
            Range = range;
        }

        protected override int Validate(int value)
        {
            if (Range.HasValue)
            {
                var range = Range.Value;

                return Mathf.Clamp(value, range.x, range.y);
            }

            return value;
        }

        protected override int GetFromPlayerPrefs(string name, int defaultValue) => PlayerPrefs.GetInt(name, defaultValue);
        protected override void SetInPlayerPrefs(string name, int value) => PlayerPrefs.SetInt(name, value);
    }
}