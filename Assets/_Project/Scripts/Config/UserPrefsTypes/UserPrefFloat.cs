using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefFloat : UserPref<float>
    {
        public Vector2? Range { get; }
        public float Step { get; }

        public UserPrefFloat(string label, float defaultValue, Vector2? range = null, float step = 0, [CallerMemberName] string name = "") : base(label, defaultValue, name)
        {
            Range = range;
            Step = step;
        }

        protected override float Validate(float value)
        {
            if (Range.HasValue)
            {
                var range = Range.Value;

                return Mathf.Clamp(value, range.x, range.y);
            }

            return value;
        }

        protected override float GetFromPlayerPrefs(string name, float defaultValue) => PlayerPrefs.GetFloat(name, defaultValue);

        protected override void SetInPlayerPrefs(string name, float value) => PlayerPrefs.SetFloat(name, value);
    }
}