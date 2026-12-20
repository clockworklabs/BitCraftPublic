// Silent stand-ins for the parts of the FMOD for Unity API that BitCraft uses.
// Compiled only when BITCRAFT_FMOD is not defined (i.e. FMOD for Unity is not installed).
//
// Every handle reports isValid() == false and every call returns RESULT.ERR_UNINITIALIZED,
// so BitCraft's audio layer (Audio, AudioInstance, AudioReference) skips playback and the
// game runs silently. EventReference and GUID keep FMOD's serialized field layout, so audio
// references stored in assets survive being re-saved without FMOD and work again once FMOD
// is installed.
#if !BITCRAFT_FMOD
using System;
using UnityEngine;

namespace FMOD
{
    public enum RESULT : int
    {
        OK = 0,
        ERR_UNINITIALIZED = 77,
    }

    [Serializable]
    public struct GUID : IEquatable<GUID>
    {
        public int Data1;
        public int Data2;
        public int Data3;
        public int Data4;

        public bool IsNull => Data1 == 0 && Data2 == 0 && Data3 == 0 && Data4 == 0;
        public bool Equals(GUID o) => Data1 == o.Data1 && Data2 == o.Data2 && Data3 == o.Data3 && Data4 == o.Data4;
        public override bool Equals(object obj) => obj is GUID g && Equals(g);
        public override int GetHashCode() => (Data1, Data2, Data3, Data4).GetHashCode();
        public static bool operator ==(GUID a, GUID b) => a.Equals(b);
        public static bool operator !=(GUID a, GUID b) => !a.Equals(b);
        public override string ToString() => $"{{{Data1:x8}-{Data2:x8}-{Data3:x8}-{Data4:x8}}}";
    }

    public struct VECTOR { public float x, y, z; }

    public struct ATTRIBUTES_3D
    {
        public VECTOR position;
        public VECTOR velocity;
        public VECTOR forward;
        public VECTOR up;
    }

    public struct StringWrapper
    {
        public static implicit operator string(StringWrapper w) => string.Empty;
    }
}

namespace FMOD.Studio
{
    public enum STOP_MODE : int { ALLOWFADEOUT, IMMEDIATE }
    public enum PLAYBACK_STATE : int { PLAYING, SUSTAINING, STOPPED, STARTING, STOPPING }
    public enum PARAMETER_TYPE : int { GAME_CONTROLLED }

    [Flags]
    public enum PARAMETER_FLAGS : uint
    {
        READONLY = 0x01,
        AUTOMATIC = 0x02,
        GLOBAL = 0x04,
        DISCRETE = 0x08,
        LABELED = 0x10,
    }

    public struct PARAMETER_ID { public uint data1; public uint data2; }

    public struct PARAMETER_DESCRIPTION
    {
        public StringWrapper name;
        public PARAMETER_ID id;
        public float minimum;
        public float maximum;
        public float defaultvalue;
        public PARAMETER_TYPE type;
        public PARAMETER_FLAGS flags;
        public GUID guid;
    }

    public struct EventInstance
    {
        const RESULT No = RESULT.ERR_UNINITIALIZED;
        public bool isValid() => false;
        public RESULT start() => No;
        public RESULT stop(STOP_MODE mode) => No;
        public RESULT release() => No;
        public RESULT setPaused(bool paused) => No;
        public RESULT setVolume(float volume) => No;
        public RESULT set3DAttributes(ATTRIBUTES_3D attributes) => No;
        public RESULT setParameterByName(string name, float value, bool ignoreseekspeed = false) => No;
        public RESULT setParameterByNameWithLabel(string name, string label, bool ignoreseekspeed = false) => No;
        public RESULT getPlaybackState(out PLAYBACK_STATE state) { state = PLAYBACK_STATE.STOPPED; return No; }
        public RESULT getDescription(out EventDescription description) { description = default; return No; }
    }

    public struct EventDescription
    {
        const RESULT No = RESULT.ERR_UNINITIALIZED;
        public bool isValid() => false;
        public RESULT getID(out GUID id) { id = default; return No; }
        public RESULT getPath(out string path) { path = null; return No; }
        public RESULT getMinMaxDistance(out float min, out float max) { min = max = 0; return No; }
        public RESULT getParameterDescriptionCount(out int count) { count = 0; return No; }
        public RESULT getParameterDescriptionByIndex(int index, out PARAMETER_DESCRIPTION parameter) { parameter = default; return No; }
        public RESULT getParameterDescriptionByName(string name, out PARAMETER_DESCRIPTION parameter) { parameter = default; return No; }
        public RESULT getParameterLabelByID(PARAMETER_ID id, int labelindex, out string label) { label = null; return No; }
        public RESULT createInstance(out EventInstance instance) { instance = default; return No; }
    }

    public struct System
    {
        const RESULT No = RESULT.ERR_UNINITIALIZED;
        public bool isValid() => false;
        public RESULT getEvent(string path, out EventDescription description) { description = default; return No; }
        public RESULT getEventByID(GUID id, out EventDescription description) { description = default; return No; }
        public RESULT getParameterDescriptionList(out PARAMETER_DESCRIPTION[] array) { array = Array.Empty<PARAMETER_DESCRIPTION>(); return No; }
        public RESULT setParameterByName(string name, float value, bool ignoreseekspeed = false) => No;
        public RESULT setParameterByNameWithLabel(string name, string label, bool ignoreseekspeed = false) => No;
    }
}

namespace FMODUnity
{
    [Serializable]
    public struct EventReference
    {
        public FMOD.GUID Guid;

#if UNITY_EDITOR
        public string Path;

        public bool IsNull => string.IsNullOrEmpty(Path) && Guid.IsNull;
        public static EventReference Find(string path) => new EventReference { Path = path };
        public override string ToString() => $"{Guid} ({Path})";
#else
        public bool IsNull => Guid.IsNull;
        public override string ToString() => Guid.ToString();
#endif
    }

    public static class RuntimeManager
    {
        public static FMOD.Studio.System StudioSystem => default;
        public static bool HaveAllBanksLoaded => false;
        public static void PlayOneShot(string path, Vector3 position = default) { }
        public static void PlayOneShot(EventReference eventReference, Vector3 position = default) { }
        public static void PlayOneShot(FMOD.GUID guid, Vector3 position = default) { }
        public static FMOD.Studio.EventInstance CreateInstance(EventReference eventReference) => default;
        public static FMOD.Studio.EventInstance CreateInstance(string path) => default;
        public static FMOD.Studio.EventInstance CreateInstance(FMOD.GUID guid) => default;
        public static FMOD.Studio.EventDescription GetEventDescription(EventReference eventReference) => default;
        public static FMOD.Studio.EventDescription GetEventDescription(FMOD.GUID guid) => default;
        public static FMOD.Studio.EventDescription GetEventDescription(string path) => default;
        public static EventReference PathToEventReference(string path) => default;
        public static FMOD.GUID PathToGUID(string path) => default;
    }

    public static class RuntimeUtils
    {
        public static FMOD.VECTOR ToFMODVector(this Vector3 v) => new FMOD.VECTOR { x = v.x, y = v.y, z = v.z };
        public static FMOD.ATTRIBUTES_3D To3DAttributes(this Vector3 pos) => new FMOD.ATTRIBUTES_3D { position = pos.ToFMODVector() };
        public static FMOD.ATTRIBUTES_3D To3DAttributes(this Transform t) => new FMOD.ATTRIBUTES_3D
        {
            position = t.position.ToFMODVector(),
            forward = t.forward.ToFMODVector(),
            up = t.up.ToFMODVector()
        };
        public static FMOD.ATTRIBUTES_3D To3DAttributes(this GameObject go) => go.transform.To3DAttributes();
    }

#if UNITY_EDITOR
    public static class EditorUtils
    {
        public static FMOD.Studio.System System => default;
        public static void LoadPreviewBanks() { }
        public static void UnloadPreviewBanks() { }
    }
#endif
}
#endif