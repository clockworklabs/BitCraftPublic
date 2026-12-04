using System.Collections.Generic;
using lisandroct.Core.Utils;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class NameTags
    {
        public partial class PlayerNameTag : RishElement<PlayerNameTagProps, PlayerNameTagState>, IMountingListener, IPropsListener
        {
            private Player _player;
            private Player Player
            {
                get => _player;
                set
                {
                    if (_player != null)
                    {
                        _player.PlayerMoved.Remove(Sappy.OnPlayerMove);
                        _player.OnRenderersToggled -= Player_OnRenderersToggled;
                        CharacterTransforms.UnregisterPositionCallback(CharacterTransforms.Head, Sappy.OnHeadPosition.Callback);
                    }

                    _player = value;

                    if (value != null)
                    {
                        value.PlayerMoved.Add(Sappy.OnPlayerMove);
                        PlayerTransform = value.transform;
                        CharacterTransforms = value.CharacterTransforms;
                        value.OnRenderersToggled += Player_OnRenderersToggled;
                        CharacterTransforms.RegisterPositionCallback(CharacterTransforms.Head, Sappy.OnHeadPosition.Callback);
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

            private Vector3? _xzPosition;
            private Vector3 XZPosition
            {
                get => _xzPosition ?? Vector3.zero;
                set
                {
                    if (_xzPosition.HasValue && RishUtils.MemCmp(_xzPosition.Value, value)) return;

                    _xzPosition = value;

                    SetupWorldPosition();
                }
            }

            private Vector3? _yPosition;
            private Vector3 YPosition
            {
                get => _yPosition ?? Vector3.zero;
                set
                {
                    if (_yPosition.HasValue && RishUtils.MemCmp(_yPosition.Value, value)) return;

                    _yPosition = value;

                    SetupWorldPosition();
                }
            }

            private bool _struggling;
            private bool Struggling
            {
                get => _struggling;
                set
                {
                    if (_struggling == value) return;

                    _struggling = value;

                    KeepItCheap = value || ForceCheap;
                }
            }
            private bool _forceCheap;
            private bool ForceCheap
            {
                get => _forceCheap;
                set
                {
                    if (_forceCheap == value) return;

                    _forceCheap = value;

                    KeepItCheap = value || Struggling;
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

                    if (value)
                    {
                        _xzPosition = null;
                        _yPosition = null;
                    }

                    SetupWorldPosition();
                }
            }

            private float HeadYOffset { get; set; }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.ShowNameTags.ValueChanged += SappyState.SetShow;
                UserPrefs.NameTagsMaxDistance.ValueChanged += SappyState.SetMaxDistance;
                UserPrefs.NameTagsDepth.ValueChanged += SappyState.SetDepthPower;
                UserPrefs.CheapNameTags.ValueChanged += Sappy.SetForceCheap;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ShowNameTags.ValueChanged -= SappyState.SetShow;
                UserPrefs.NameTagsMaxDistance.ValueChanged -= SappyState.SetMaxDistance;
                UserPrefs.NameTagsDepth.ValueChanged -= SappyState.SetDepthPower;
                UserPrefs.CheapNameTags.ValueChanged -= Sappy.SetForceCheap;
            }

            void IPropsListener.PropsDidChange()
            {
                Player = MainSceneController.Shared.VisibleEntityManager.Players.GetValueOrDefault(Props.entityId);
                SetIsPlayerRendered(Player.AreRenderersEnabled);

                if (Props.entityId != Player.LocalEntityId)
                {
                    ManualUpdater.OnStruggling.Add(Sappy.SetStruggling);
                    KeepItCheap = ManualUpdater.IsStruggling;
                }
                SetForceCheap(UserPrefs.CheapNameTags.Value);
            }
            void IPropsListener.PropsWillChange()
            {
                if (Props.entityId != Player.LocalEntityId)
                {
                    ManualUpdater.OnStruggling.Remove(Sappy.SetStruggling);
                }

                Player = null;
            }

            protected override Element Render()
            {
                if (Player == null) return Element.Null;

                var isLocalPlayer = Props.entityId == Player.LocalEntityId;
                var visible = isLocalPlayer | (State.show & State.isPlayerRendered);

                if (!visible)
                {
                    return Element.Null;
                }

                return WorldSpaceElement.Create(
                    depthDistance: isLocalPlayer
                        ? null
                        : State.maxDistance,
                    depthPower: isLocalPlayer
                        ? null
                        : State.depthPower,
                    offset: State.worldPosition,
                    inScreen: new AnchoredElement
                    {
                        anchor = Anchor.Bottom,
                        element = Content.Create(entityId: Props.entityId)
                    });
            }

            [SapTarget]
            private void SetForceCheap(bool value) => ForceCheap = value;

            [SapTarget]
            private void SetStruggling(bool value) => Struggling = value;

            [SapTarget]
            private void OnPlayerMove()
            {
                //PlayerTransform is cleared when the tag's player goes away, and the tag lives on for a
                //short while afterwards still being driven each frame.
                if (PlayerTransform == null)
                {
                    return;
                }
                if (KeepItCheap)
                {
                    SetupWorldPosition();
                    return;
                }
                OnPlayerPosition(PlayerTransform.position);
            }
            private void OnPlayerPosition(Vector3 value) => SetXZPosition(value, 0.95f);

            [SapTarget]
            private void OnHeadPosition(Vector3 value)
            {
                if (PlayerTransform == null)
                {
                    return;
                }
                HeadYOffset = Mathf.Max(HeadYOffset, value.y - PlayerTransform.position.y);
                if (KeepItCheap)
                {
                    SetupWorldPosition();
                    return;
                }
                SetXZPosition(value, 0.03f);
                SetYPosition(value, 0.6f);
            }

            private void SetXZPosition(Vector3 value, float t)
            {
                var v = _xzPosition.HasValue ? Vector3.Lerp(XZPosition, value, t) : value;
                SetXZPosition(v);
            }

            private void SetXZPosition(Vector3 value) => XZPosition = value;

            private void SetYPosition(Vector3 value, float t)
            {
                var v = _yPosition.HasValue ? Vector3.Lerp(YPosition, value, t) : value;
                SetYPosition(v);
            }

            private void SetYPosition(Vector3 value) => YPosition = value;

            private void SetupWorldPosition()
            {
                //The cheap path reads the player transform directly, and it is null once the tag's player
                //has gone. Leave the tag where it was rather than throwing every frame.
                if (KeepItCheap && PlayerTransform == null)
                {
                    return;
                }

                var worldPosition = KeepItCheap
                    ? PlayerTransform.position + Vector3.up * (HeadYOffset + 2)
                    : XZPosition.sX0Z() + YPosition.s0Y0() + Vector3.up * 2;

                SetWorldPosition(worldPosition);
            }

            private void Player_OnRenderersToggled(bool isEnabled) => SetIsPlayerRendered(isEnabled);

            public partial class Content : RishElement<PlayerNameTagProps>
            {
                protected override Element Render() => VStack.Create(
                    reversed: true,
                    children: new Children
                    {
                        Props.entityId == Player.LocalEntityId
                            ? Element.Null
                            : HealthBar.Create(entityId: Props.entityId),
                        NameAndTitle.Create(entityId: Props.entityId),
                        Props.entityId == Player.LocalEntityId
                            ? VStack.Create(
                                className: new ClassName
                                {
                                    "align-items-center",
                                    "text-white",
                                    "text-drop-shadow"
                                },
                                reversed: true,
                                children: new Children
                                {
                                    XPNotifications.Create(position: XPNotifications.Position.NameTag),
                                    XPDrops.Create()
                                })
                            : Element.Null
                    });
            }
        }

        [RishValueType]
        public struct PlayerNameTagProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct PlayerNameTagState
        {
            public Vector3 worldPosition;
            public bool show;
            public bool isPlayerRendered;
            public int maxDistance;
            public int depthPower;

            [Default]
            private static PlayerNameTagState Default => new()
            {
                show = UserPrefs.ShowNameTags,
                maxDistance = UserPrefs.NameTagsMaxDistance,
                depthPower = UserPrefs.NameTagsDepth,
            };
        }
    }
}