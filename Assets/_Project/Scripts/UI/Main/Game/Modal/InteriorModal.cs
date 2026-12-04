using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class InteriorModal : RishElement<InteriorModalProps, InteriorModalState>, IMountingListener, IPropsListener<InteriorModalProps>
    {
        private static int Counter { get; set; }

        private bool? _isPlayerWithinProximity;

        void IMountingListener.ElementDidMount()
        {
            Player.Local.PlayerMoved.Add(Sappy.OnLocationUpdate);
            CameraController.Instance.OnMap += SetShowingMap;

            var defaultOffset = (Counter++ % 5 + 1) * 100;
            SetDefaultOffset(new Vector2(defaultOffset, defaultOffset));
        }
        void IMountingListener.ElementWillUnmount()
        {
            Player.Local.PlayerMoved.Remove(Sappy.OnLocationUpdate);
            CameraController.Instance.OnMap -= SetShowingMap;
        }

        void IPropsListener<InteriorModalProps>.PropsDidChange(InteriorModalProps? prev)
        {
            if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

            _isPlayerWithinProximity = null;
            OnLocationUpdate();
        }
        void IPropsListener<InteriorModalProps>.PropsWillChange() { }

        protected override Element Render()
        {
            if (Props.entityId <= 0) return Element.Null;

            return Modal.Create(
                name: $"{Props.title} [{Props.entityId}]",
                className: Props.title.ToLowerInvariant().Replace(' ', '-'),
                guid: Props.entityId,
                disabled: Props.disabled,
                size: Props.size,
                open: !State.showingMap,
                title: Props.title,
                subtitle: Props.subtitle,
                defaultOffset: State.defaultOffset,
                isFocusedInventory: Props.isFocusedInventory,
                content: Props.content,
                overlay: Props.overlay,
                editableTitle: Props.editableTitle,
                canEditTitle: Props.canEditTitle,
                titleMaxLength: Props.titleMaxLength,
                closeAction: Sappy.Close,
                onFocus: Sappy.OnModalFocus,
                icon: Props.icon,
                onTitleEdited: SappyProps.OnTitleEdited,
                hyperlink: Props.hyperlink,
                hexTile: Props.hexTile,
                positioningKey: Props.doNotPersistPosition
                    ? null
                    : Props.positioningKey.IsEmpty
                        ? $"{Props.entityId}"
                        : Props.positioningKey);
        }

        [SapTarget]
        private void OnModalFocus()
        {
            UIState.FocusInterior(Props.entityId);
            Props.onFocus?.Invoke();
        }

        [SapTarget]
        private void Close() => UIState.CloseInterior(Props.entityId);

        [SapTarget]
        private void OnLocationUpdate()
        {
            if (Player.Local.Deployable != null && Player.Local.Deployable.EntityId == Props.entityId)
            {
                SetPlayerIsWithinProximity(true);
                return;
            }

            if (!TryGetOtherLocation(out var otherLocation))
            {
                return;
            }

            var playerLocation = Player.Local.LocalFloatCoordinates.ParentSmallTile;

            int distance;
            int maxDistance = Props.maxDistance ?? 2;
            if (BuildingState.TryGet(Props.entityId, out var building))
            {
                if (building.Description.HasCategory(BuildingCategory.TradingPost))
                {
                    //For now only open dialog if player is < 7 tiles
                    //NOT A PARAMETER. REFERENCE: PlayerActionController.AddNpcActions
                    const int MAX_DISTANCE_TO_TALK = 7;
                    maxDistance = MAX_DISTANCE_TO_TALK;
                }
                distance = playerLocation.DistanceTo(building.Footprint(otherLocation));
            }
            else if (ProjectSiteState.TryGet(Props.entityId, out var projectSite))
            {
                distance = playerLocation.DistanceTo(projectSite.Footprint);
            }
            else
            {
                distance = playerLocation.DistanceTo(otherLocation);
            }

            SetPlayerIsWithinProximity(distance <= maxDistance);
        }

        private void SetPlayerIsWithinProximity(bool isPlayerWithinProximity)
        {
            if (_isPlayerWithinProximity.HasValue && _isPlayerWithinProximity.Value == isPlayerWithinProximity)
            {
                return;
            }

            _isPlayerWithinProximity = isPlayerWithinProximity;
            Props.onPlayerProximityChanged?.Invoke(isPlayerWithinProximity);

            if (!isPlayerWithinProximity && !Props.stayOpenWhenFar)
            {
                Close();
            }
        }

        private bool TryGetOtherLocation(out SmallHexTile otherLocation)
        {
            if (LocationState.TryGet(Props.entityId, out var locationState))
            {
                otherLocation = locationState.SmallHexTileCoordinates;
                return true;
            }

            if (MobileEntityState.TryGet(Props.entityId, out var mobileEntityState))
            {
                otherLocation = mobileEntityState.Location.ParentSmallTile;
                return true;
            }

            otherLocation = default;
            return false;
        }
    }

    [RishValueType]
    public struct InteriorModalProps
    {
        public ulong entityId;

        public bool disabled;
        public Modal.Size size;

        public RishString title;
        public RishString subtitle;
        public RishString icon;
        public bool isFocusedInventory;
        public Element content;
        public RishList<ModalOverlay> overlay;
        public RishString hyperlink;
        public LargeHexTile? hexTile;

        public bool editableTitle;
        public bool canEditTitle;
        public int? titleMaxLength;
        public bool stayOpenWhenFar;
        public int? maxDistance;

        public bool doNotPersistPosition;
        public RishString positioningKey;

        [IgnoreComparison]
        public Action onFocus;

        [IgnoreComparison]
        public Action<string> onTitleEdited;

        [IgnoreComparison]
        public Action<bool> onPlayerProximityChanged;
    }

    [RishValueType]
    public struct InteriorModalState
    {
        public bool showingMap;
        public Vector2 defaultOffset;

        [Default]
        private static InteriorModalState Default => new() { showingMap = CameraController.Instance.ShowingMap };
    }
}