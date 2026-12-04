using BitCraft;
using FMOD.Studio;
using FMODUnity;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Audio
{
    public static class Audio
    {
        public static GameObject AudioObj
        {
            get
            {
                if (!audioObj) audioObj = GameObject.Find("Audio");
                if (!audioObj) audioObj = new GameObject("Audio");
                return audioObj;
            }
        }

        private static GameObject audioObj = null;

        private static ResourcePool<AudioInstance> pool = new(Generate);
#if UNITY_EDITOR //Seems like we only use this dict for inspector GUI
        private static Dictionary<ulong, AudioInstance> activeInstances = new(256);
#endif
        private static ulong currentId;
        private static bool _loggedOverflowError;
        public static bool GameStarted { get; private set; } = false;
        public const int MaxInstanceCount = 1024;

#if UNITY_EDITOR
        public const string AudioSOPath = "Assets/_Project/StaticAssets/ScriptableObjects/Audio";
#endif
        public static void InitPreConnect()
        {
            EventAudio.InitPreConnect();

            MasterVolume_OnValueChanged(UserPrefs.MasterVolume);
            SfxVolume_OnValueChanged(UserPrefs.SfxVolume);
            UIVolume_OnValueChanged(UserPrefs.UiVolume);
            MusicVolume_OnValueChanged(UserPrefs.MusicVolume);
            AmbienceVolume_OnValueChanged(UserPrefs.AmbienceVolume);

            UserPrefs.MasterVolume.ValueChanged += MasterVolume_OnValueChanged;
            UserPrefs.SfxVolume.ValueChanged += SfxVolume_OnValueChanged;
            UserPrefs.MusicVolume.ValueChanged += MusicVolume_OnValueChanged;
            UserPrefs.AmbienceVolume.ValueChanged += AmbienceVolume_OnValueChanged;
            UserPrefs.UiVolume.ValueChanged += UIVolume_OnValueChanged;
        }

        public static void InitPostConnect()
        {
            EventAudio.InitPostConnect();
        }

        private static void MasterVolume_OnValueChanged(int newValue) => SetGlobalParam("RTPC_Volume_Master", newValue / 100f);

        private static void SfxVolume_OnValueChanged(int newValue) => SetGlobalParam("RTPC_Volume_SFX", newValue / 100f);

        private static void MusicVolume_OnValueChanged(int newValue) => SetGlobalParam("RTPC_Volume_MX", newValue / 100f);

        private static void UIVolume_OnValueChanged(int newValue) => SetGlobalParam("RTPC_Volume_UI", newValue / 100f);

        private static void AmbienceVolume_OnValueChanged(int newValue) => SetGlobalParam("RTPC_Volume_Ambience", newValue / 100f);

        public static void NotifyGameStarted()
        {
            GameStarted = true;

            if (SurroundingTileSampler.Instance && GameInitializer.IsFirstInit)
            {
                SurroundingTileSampler.Instance.Init();
            }
        }

        public static void OnDisconnect()
        {
            GameStarted = false;
        }

        public static void PlayOneShot(AudioReference audioRef, Transform sourceEntityTransform = null,
            ulong entityId = 0, Vector3 position = default, float volume = 1.0f)
        {
            if (audioRef.IsNull)
                return;

            if (AudioUpdateManager.Instance.InstanceCount >= MaxInstanceCount)
            {
                if (!_loggedOverflowError)
                {
                    var worstOffenderData = AudioUpdateManager.Instance.GetMostCommonAudio();
                    Debug.LogError($"Audio instance overflow. Not playing one-shot audio. Most common audio is " +
                                   $"{worstOffenderData.guid} with {worstOffenderData.count} instances. This error will only log once.");
                    _loggedOverflowError = true;
                }
                return;
            }

            var inst = CreateInstance(audioRef, sourceEntityTransform, entityId, position);
            inst.SetVolume(volume);
            inst.PlayThenRelease();
        }

        public static void PlayOneShot(AudioReference audioRef, Vector3 position, float volume = 1.0f)
        {
            PlayOneShot(audioRef, null, 0, position, volume);
        }

        public static void PlayOneShot(string eventPath, Vector3 position = default)
        {
            try
            {
                RuntimeManager.PlayOneShot(eventPath, position);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error in Audio.PlayOneShot: {e}");
            }
        }

        public static void PlayOneShot(EventReference eventRef, Vector3 position = default)
        {
            try
            {
                RuntimeManager.PlayOneShot(eventRef, position);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error in Audio.PlayOneShot: {e}");
            }
        }

        public static AudioInstance CreateInstance(string eventPath, Vector3 position = default)
        {
            AudioReference audioRef = new AudioReference(eventPath);
            return CreateInstance(audioRef, position);
        }

        public static AudioInstance CreateInstance(FMOD.GUID eventGUID, Vector3 position = default)
        {
            AudioReference audioRef = new AudioReference(eventGUID);
            return CreateInstance(audioRef, position);
        }

        public static AudioInstance CreateInstance(EventReference eventRef, Vector3 position = default)
        {
            AudioReference audioRef = new AudioReference(eventRef);
            return CreateInstance(audioRef, position);
        }

        public static AudioInstance CreateInstance(AudioReference audioRef, Vector3 position)
        {
            return CreateInstance(audioRef, null, 0, position);
        }

        public static AudioInstance CreateInstance(AudioReference audioRef, Transform sourceEntityTransform = null,
            ulong entityId = 0, Vector3 position = default)
        {
            //Register for updates
            AudioInstance inst = pool.Get();
            inst.InPool = false;
            AudioUpdateManager.Instance.Register(inst);

            if (entityId == 0)
                entityId = GetEntityIdFromTransform(sourceEntityTransform);

            inst.transform.position = position;
            inst.Initialize(currentId++, audioRef, sourceEntityTransform, entityId);

            if (sourceEntityTransform)
                inst.Follow(sourceEntityTransform);

#if UNITY_EDITOR
            var descr = RuntimeManager.GetEventDescription(audioRef.Event);
            if (descr.isValid())
            {
                if (descr.getPath(out var path) == FMOD.RESULT.OK)
                    inst.name = $"Audio_{Path.GetFileName(path)}";
            }
            
            activeInstances.Add(inst.Id, inst);
#endif
            return inst;
        }

        public static void ReturnToPool(AudioInstance audioInstance)
        {
#if UNITY_EDITOR
            activeInstances.Remove(audioInstance.Id);
#endif
            AudioUpdateManager.Instance.Unregister(audioInstance);
            pool.Add(audioInstance);
            audioInstance.InPool = true;
        }

        public static void SetGlobalParam(string paramName, float value)
        {
            try
            {
                RuntimeManager.StudioSystem.setParameterByName(paramName, value);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error when setting float audio global param: {e}");
            }
        }

        public static void SetGlobalParam(string paramName, string value)
        {
            try
            {
                RuntimeManager.StudioSystem.setParameterByNameWithLabel(paramName, value);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error when setting string audio global param: {e}");
            }
        }

        public static float GetAudioVolumeForEntity(ulong entityId)
        {
            if (AudioUpdateManager.IsStandaloneMode)
            {
                return 1.0f;
            }

            if (entityId == Player.LocalEntityId)
            {
                return 1.0f;
            }
            if (PlayerState.TryGet(entityId, out _))
            {
                return UserPrefs.OtherPlayerVolume / 100f;
            }
            if (EnemyState.TryGet(entityId, out _))
            {
                return UserPrefs.EnemyVolume / 100f;
            }

            return 1.0f;
        }

        public static AudioInstance FindInstance(ulong Id)
        {
#if UNITY_EDITOR
            if (activeInstances.TryGetValue(Id, out var inst))
                return inst;
#endif
            return null;
        }

        public static AudioInstance FindInstance(Predicate<AudioInstance> predicate)
        {
#if UNITY_EDITOR
            return activeInstances.Values.FirstOrDefault(x => predicate(x));
#else
            return null;
#endif
        }

        private static AudioInstance Generate()
        {
            GameObject obj = new GameObject();
            obj.transform.SetParent(AudioObj.transform);
            return obj.AddComponent<AudioInstance>();
        }

        private static ulong GetEntityIdFromTransform(Transform transform)
        {
            if (!transform)
                return 0;

            var entity = transform.GetComponentInParent<IEntity>();
            if (entity == null)
                return 0;

            return entity.EntityId;
        }
    }
}