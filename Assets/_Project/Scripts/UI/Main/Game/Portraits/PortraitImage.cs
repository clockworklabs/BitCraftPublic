using System.Linq;
using System.Threading.Tasks;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PortraitImage : RishElement<PortraitImageProps>, IMountingListener, IPropsListener<PortraitImageProps>
    {
        private ulong _entityId;
        private ulong EntityId
        {
            get => _entityId;
            set
            {
                if (value == _entityId) return;

                _entityId = value;

                if (value > 0)
                {
                    (PreviewId, Preview) = Previews.GetPortrait(value);
                }
                else
                {
                    PreviewId = -1;
                    Preview = null;
                }
            }
        }

        private int _previewId = -1;
        private int PreviewId
        {
            get => _previewId;
            set
            {
                if (_previewId == value) return;

                if (_previewId >= 0)
                {
                    Previews.DropInterestForPortrait(PreviewId);
                }
                _previewId = value;
            }
        }
        private CharacterPreview Preview { get; set; }

        void IMountingListener.ElementDidMount() { }
        void IMountingListener.ElementWillUnmount()
        {
            EntityId = 0;
        }

        void IPropsListener<PortraitImageProps>.PropsDidChange(PortraitImageProps? prev)
        {
            if (Props.entityId > 0)
            {
                EntityId = Props.entityId;
            }
            else
            {
                if (prev.HasValue && prev.Value.username == Props.username) return;
                SetEntityIdFromUsername();
            }
        }
        void IPropsListener<PortraitImageProps>.PropsWillChange() { }

        protected override Element Render() => Image.Create(attributes: Props.attributes, scaleMode: Props.scaleMode, renderTexture: Preview?.RenderTexture);

        private async void SetEntityIdFromUsername()
        {
            var username = Props.username.ToString();
            var entityId = await GetEntityIdFromUsername(username);

            if (Props.entityId > 0 || Props.username.ToString() != username) return;

            EntityId = entityId;
        }
        private static async Task<ulong> GetEntityIdFromUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return 0;

            if (BitCraft.Spacetime.PlayerLowercaseUsernameState.TryFindByUsername(username, out var localPlayerState))
            {
                return localPlayerState.EntityId;
            }

            var results = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{username.ToLowerInvariant()}'");
            return !results.Any() ? 0 : results[0].EntityId;
        }
    }

    [RishValueType]
    public struct PortraitImageProps
    {
        public ulong entityId;
        public RishString username;
        public ScaleMode? scaleMode;

        [Expand]
        public VisualAttributes attributes;
    }
}