using BitCraft.Audio.Params;
using FMOD.Studio;
using FMODUnity;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using FMOD;
using UnityEngine;
using Debug = UnityEngine.Debug;
using STOP_MODE = FMOD.Studio.STOP_MODE;

namespace BitCraft.Audio
{
    public class AudioInstance : MonoBehaviour
    {
        public ulong Id { get; private set; }
        public bool InPool { get; set; }

        private AudioReference _audioReference;

        [ShowInInspector, HideInEditorMode]
        public List<ParamProvider> ParamProviders { get; private set; } = new();
        public GUID FmodEventInstanceGuid { get; private set; }

        private bool _markedForRelease = false;
        private EventInstance _fmodEventInstance;
        private Transform _follow;
        private bool _isFollowing;
        private Vector3 _prevPosition;

        public void Initialize(ulong Id, AudioReference audioReference, Transform transform = null, ulong entityId = 0)
        {
            this.Id = Id;

            var fmodRef = audioReference.Event;
            if (fmodRef.IsNull)
            {
                Debug.LogError("Attempted to initialize an AudioInstance with an invalid event!");
                return;
            }

            this._audioReference = audioReference;
            audioReference.InstantiateParamProviders(ParamProviders, transform, entityId);
            ParamProviders.RemoveAll(a => a == null);

            try
            {
                _fmodEventInstance = RuntimeManager.CreateInstance(fmodRef);
            }
            catch (Exception e)
            {
                Debug.LogError($"Exception when trying to create audio instance: {e}");
            }

            if (!_fmodEventInstance.isValid())
            {
#if !BITCRAFT_FMOD
                // FMOD for Unity is not installed (see ThirdPartyShims/README.md): audio is silent by design.
#elif UNITY_EDITOR
                Debug.LogError($"Invalid fmod event instance: {fmodRef.Path} ({fmodRef.Guid})");
#else
                Debug.LogError($"Invalid fmod event instance: {fmodRef.Guid}");
#endif
                enabled = false;
                return;
            }

            _fmodEventInstance.set3DAttributes(this.transform.To3DAttributes());
            if (_fmodEventInstance.getDescription(out var desc) == RESULT.OK &&
                desc.getID(out var guid) == RESULT.OK)
            {
                FmodEventInstanceGuid = guid;
            }
            else
            {
                FmodEventInstanceGuid = new GUID();
            }

            gameObject.SetActive(true);
            _markedForRelease = false;
            _prevPosition = this.transform.position;
        }

        public void Follow(Transform t)
        {
            _isFollowing = true;
            _follow = t;
            transform.position = _follow.position;
        }

        public void Follow(GameObject o)
        {
            Follow(o.transform);
        }

        public void StopFollow()
        {
            _isFollowing = false;
            _follow = null;
        }

        public void Play()
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.start();
            }
        }

        public void Stop(bool fade = false)
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.stop(fade ? STOP_MODE.ALLOWFADEOUT : STOP_MODE.IMMEDIATE);
            }
        }

        public void Pause(bool pause)
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.setPaused(pause);
            }
        }

        public void SetVolume(float volume)
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.setVolume(volume);
            }
        }

        public void SetParam(string name, float value)
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.setParameterByName(name, value);
            }
        }

        public void SetParam(string name, string value)
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.setParameterByNameWithLabel(name, value);
            }
        }

        public void PlayThenRelease()
        {
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.start();
            }

            _markedForRelease = true;
        }

        public void Release()
        {
            if (InPool)
            {
                return;
            }

            ParamProviders.Clear();
            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.release();
            }

            // Protection against weirdness when OnDestroy() is called when play mode ends.
            if (this != null)
            {
                StopFollow();
                transform.position = Audio.AudioObj.transform.position;
                gameObject.SetActive(false);
                Audio.ReturnToPool(this);
            }
        }

        public void StopAndRelease()
        {
            Stop();
            Release();
        }

        public bool IsPlaying()
        {
            if (!_fmodEventInstance.isValid())
            {
                return false;
            }

            _fmodEventInstance.getPlaybackState(out var state);
            return state != PLAYBACK_STATE.STOPPED;
        }

        private void OnEnable()
        {
            foreach (var provider in ParamProviders)
            {
                provider?.SetEnabled(true);
            }
        }

        private void OnDisable()
        {
            foreach (var provider in ParamProviders)
                provider?.SetEnabled(false);
        }

        public void UpdateManual()
        {
            if (_isFollowing)
            {
                if (_follow != null)
                {
                    transform.position = _follow.position;
                }
                else
                {
                    Release();
                }
            }

            TickParams();

            var curPos = transform.position;
            if ((curPos - _prevPosition).sqrMagnitude > 0.001f)
            {
                if (_fmodEventInstance.isValid())
                {
                    _fmodEventInstance.set3DAttributes(transform.To3DAttributes());
                }
                _prevPosition = curPos;
            }

            if (_markedForRelease && !IsPlaying())
            {
                Release();
            }
        }

        public bool IsSameAudio(AudioInstance inst)
        {
            return inst.FmodEventInstanceGuid == FmodEventInstanceGuid;
        }

        public bool IsSameAudio(AudioReference audioRef)
        {
            if (audioRef.IsNull)
            {
                return false;
            }
            return FmodEventInstanceGuid == audioRef.Event.Guid;
        }

        private void OnDestroy()
        {
            foreach (var provider in ParamProviders)
                provider?.SetEnabled(false);

            if (_fmodEventInstance.isValid())
            {
                _fmodEventInstance.stop(STOP_MODE.IMMEDIATE);
                _fmodEventInstance.release();
            }
        }

        private void TickParams()
        {
            for (int i = 0; i < ParamProviders.Count; i++)
            {
                var provider = ParamProviders[i];
                provider.Update();

                if (provider.IsDirty)
                {
                    if (provider.ParamType == AudioParam.Type.Float)
                        SetParam(provider.ParamName, provider.FloatParam);

                    else if (provider.ParamType == AudioParam.Type.String)
                        SetParam(provider.ParamName, provider.StringParam);

                    provider.IsDirty = false;
                }
            }
        }
    }
}