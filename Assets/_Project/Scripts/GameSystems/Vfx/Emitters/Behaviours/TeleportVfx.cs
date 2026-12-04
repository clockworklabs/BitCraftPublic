using System;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Unity.Collections;
using UnityEngine;
using Key = BitCraft.VFX.VfxEvents.AnimEventKey;

namespace BitCraft.VFX.Emitters
{
    [Serializable]
    public class TeleportVfx : VFXSourceBehaviour
    {
        [SerializeField]
        private VfxReference channelVfx;

        [SerializeField]
        private float channelVfxSwimOffset = -3.0f;

        [SerializeField]
        private Animator teleportFxAnimator;

        [SerializeField]
        private string teleportStartTrigger, teleportEndTrigger, teleportArriveTrigger;

        public static bool IsSwimmingDebug;

        private static readonly int CancelTriggerHash = Animator.StringToHash("Cancel");
        private static readonly int IsSwimmingHash = Animator.StringToHash("IsSwimming");
        private static int _teleportStartTriggerHash, _teleportEndTriggerHash, _teleportArriveTriggerHash;

        private VfxInstance _channelVfxInstance;
        private SubscriptionDictionary<ulong, VfxEvents.TeleportEventType>.SubscriptionToken _teleportToken;
        private SubscriptionDictionary<ulong>.SubscriptionToken _deathToken;
        private bool _isSwimming;

        public override void OnEnable()
        {
            _teleportToken = VfxEvents.OnTeleportEvent.Subscribe(EntityId, OnTeleportEvent);
            _deathToken = VfxEvents.OnDeath.Subscribe(EntityId, Cancel);

            if (_teleportStartTriggerHash == 0)
            {
                _teleportStartTriggerHash = Animator.StringToHash(teleportStartTrigger);
                _teleportEndTriggerHash = Animator.StringToHash(teleportEndTrigger);
                _teleportArriveTriggerHash = Animator.StringToHash(teleportArriveTrigger);
            }

            Cancel();
        }

        public override void OnDisable()
        {
            VfxEvents.OnTeleportEvent.Unsubscribe(_teleportToken);
            VfxEvents.OnDeath.Unsubscribe(_deathToken);
            Cancel();
        }

        public override string GetDescription()
        {
            return "Controls the teleport VFX for this player.";
        }

        private void Cancel()
        {
            StopChannelFx();
            teleportFxAnimator.SetTrigger(CancelTriggerHash);

            teleportFxAnimator.ResetTrigger(_teleportStartTriggerHash);
            teleportFxAnimator.ResetTrigger(_teleportEndTriggerHash);
            teleportFxAnimator.ResetTrigger(_teleportArriveTriggerHash);
            teleportFxAnimator.SetBool(IsSwimmingHash, false);
        }

        private void OnTeleportEvent(VfxEvents.TeleportEventType eventType)
        {
            Player player = null;

            // MainSceneController.Shared is null in a testing scene.
            if (MainSceneController.Shared != null &&
                !MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(EntityId, out player))
            {
                return;
            }

            _isSwimming = player != null ? player.IsSwimming : IsSwimmingDebug;

            switch (eventType)
            {
                case VfxEvents.TeleportEventType.ChannelStart:
                    teleportFxAnimator.SetBool(IsSwimmingHash, _isSwimming);
                    teleportFxAnimator.SetTrigger(_teleportStartTriggerHash);
                    StartChannel();
                    break;

                case VfxEvents.TeleportEventType.ChannelEnd:
                    teleportFxAnimator.SetTrigger(_teleportEndTriggerHash);
                    StopChannelFx();
                    break;

                case VfxEvents.TeleportEventType.Arrive:
                    if (player != null)
                    {
                        player.Animator.Animator.CrossFade("Teleport-Arrive", 0);
                    }
                    teleportFxAnimator.SetTrigger(_teleportArriveTriggerHash);
                    break;

                case VfxEvents.TeleportEventType.Cancel:
                    Cancel();
                    break;
            }
        }

        private void StartChannel()
        {
            _channelVfxInstance = Vfx.CreateInstance(channelVfx, GameObject);

            var pos = Transform.position;
            pos += Vector3.up * (_isSwimming ? channelVfxSwimOffset : 0);
            _channelVfxInstance.transform.position = pos;

            _channelVfxInstance.Play();
        }

        private void StopChannelFx()
        {
            if (_channelVfxInstance == null)
            {
                return;
            }

            _channelVfxInstance.StopAndRelease();
            _channelVfxInstance = null;
        }
    }
}