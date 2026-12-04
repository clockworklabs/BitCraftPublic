using System.Collections.Generic;
using lisandroct.Core.Utils;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ChatBubbles
    {
        public partial class PlayerBubble : RishElement<PlayerBubbleProps, PlayerBubbleState>, IMountingListener, IPropsListener
        {
            private Player _player;
            private Player Player
            {
                set
                {
                    if (_player != null)
                    {
                        _player.PlayerMoved.Remove(Sappy.OnPlayerMove);
                        CharacterTransforms.UnregisterPositionCallback(CharacterTransforms.Head, Sappy.OnHeadPosition);
                    }

                    _player = value;

                    SetValid(value != null);

                    if (value != null)
                    {
                        value.PlayerMoved.Add(Sappy.OnPlayerMove);
                        PlayerTransform = value.transform;
                        CharacterTransforms = value.CharacterTransforms;
                        CharacterTransforms.RegisterPositionCallback(CharacterTransforms.Head, Sappy.OnHeadPosition);
                        OnPlayerMove();
                        OnHeadPosition(CharacterTransforms.Head.position);
                    }
                    else
                    {
                        PlayerTransform = null;
                        CharacterTransforms = null;

                        _xzPosition = null;
                        _yPosition = null;
                    }
                }
            }

            private Transform PlayerTransform { get; set; }
            private CharacterTransforms CharacterTransforms { get; set; }

            private Vector2? _xzPosition;
            private Vector2 XZPosition
            {
                get => _xzPosition ?? Vector3.zero;
                set
                {
                    if (_xzPosition.HasValue && RishUtils.MemCmp(_xzPosition.Value, value)) return;

                    _xzPosition = value;

                    SetupWorldPosition();
                }
            }

            private float? _yPosition;
            private float YPosition
            {
                get => _yPosition ?? 0;
                set
                {
                    if (_yPosition.HasValue && RishUtils.MemCmp(_yPosition.Value, value)) return;

                    _yPosition = value;

                    SetupWorldPosition();
                }
            }

            private bool _keepItCheap;
            private bool KeepItCheap
            {
                get => _keepItCheap;
                set
                {
                    if (_keepItCheap == value) return;

                    _keepItCheap = value;

                    SetupWorldPosition();
                }
            }

            void IMountingListener.ElementDidMount()
            {
                ManualUpdater.OnStruggling.Add(Sappy.SetStruggling);
            }
            void IMountingListener.ElementWillUnmount()
            {
                ManualUpdater.OnStruggling.Remove(Sappy.SetStruggling);
            }

            void IPropsListener.PropsDidChange()
            {
                Player = MainSceneController.Shared.VisibleEntityManager.Players.GetValueOrDefault(Props.entityId);
                KeepItCheap = ManualUpdater.IsStruggling;
            }
            void IPropsListener.PropsWillChange()
            {
                Player = null;
            }

            protected override Element Render() => State.valid
                ? Bubble.Create(worldPosition: State.worldPosition, message: Hyperlinks.Parse(Props.message, true), isLocalPlayer: Props.entityId == Player.LocalEntityId, noAnimation: Props.noAnimation)
                : Element.Null;

            [SapTarget]
            private void SetStruggling(bool value) => KeepItCheap = value;

            [SapTarget]
            private void OnPlayerMove() => SetXZPosition(PlayerTransform.position.sXZ());
            [SapTarget]
            private void OnHeadPosition(Vector3 value) => SetYPosition(value.y);

            private void SetXZPosition(Vector2 value) => XZPosition = value;

            private void SetYPosition(float value)
            {
                if (KeepItCheap && Mathf.Abs(YPosition - value) <= 0.5f) return;

                YPosition = value;
            }

            private void SetupWorldPosition() => SetWorldPosition(XZPosition.sX0Y() + Vector3.up * YPosition + Vector3.up * 4);
        }

        [RishValueType]
        public struct PlayerBubbleProps
        {
            public ulong entityId;
            public RishString message;
            public bool noAnimation;
        }

        [RishValueType]
        public struct PlayerBubbleState
        {
            public bool valid;
            public Vector3 worldPosition;
        }
    }
}