using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefVolume : UserPrefInt
    {
        public UserPrefVolume(string label, int defaultValue = 100, [CallerMemberName] string name = "") : base(label, defaultValue, new Vector2Int(0, 100), name) { }
    }
}