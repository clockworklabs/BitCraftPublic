//using Sirenix.OdinInspector;
//using System;
//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;

//namespace BitCraft.Audio
//{
//    public class PlayerActionAudioMap : ScriptableObject
//    {
//        [Serializable]
//        public struct PlayerActionAudioEntry : ISearchFilterable
//        {
//            [HideInInspector]
//            public PopupType Key;

//            [InlineProperty, HideLabel]
//            public PopupAudioSet Value;

//            public bool Equals(PopupAudioEntry x, PopupAudioEntry y)
//            {
//                return x.Key == y.Key;
//            }

//            public int GetHashCode(PopupAudioEntry obj)
//            {
//                return Key.GetHashCode();
//            }

//            public bool IsMatch(string searchString)
//            {
//                bool eventPathContainsString = false;

//#if UNITY_EDITOR
//                // FMOD event paths are not compiled into the build, so these lines would throw errors.
//                eventPathContainsString = Value.Open.Event.Path.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
//                                          Value.Close.Event.Path.Contains(searchString, StringComparison.OrdinalIgnoreCase);
//#endif

//                return Key.ToString().Contains(searchString, StringComparison.OrdinalIgnoreCase) || eventPathContainsString;
//            }
//        }
//    }
//}
