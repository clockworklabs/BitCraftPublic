using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace.Views.WorldMap
{
    public partial class WorldMapLabels : RishElement<NoProps, WorldMapLabelsState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            GlobalWorldMapRenderer.OnEmpireMapLabelsUpdate += Dirty;
            UserPrefs.ShowEmpireTerritory.ValueChanged += ShowEmpireChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            GlobalWorldMapRenderer.OnEmpireMapLabelsUpdate -= Dirty;
            UserPrefs.ShowEmpireTerritory.ValueChanged -= ShowEmpireChanged;
        }

        private void ShowEmpireChanged(bool newValue)
        {
            SetShowEmpireLabels(newValue);
        }

        protected override Element Render()
        {
            if (!State.showEmpireLabels)
            {
                return Element.Null;
            }

            var clusterLabels = new Children();

            foreach (var clusterLabel in GlobalWorldMapRenderer.Instance.ClusterLabels)
            {
                var empireState = SpacetimeService.global.Db.EmpireState.Name.Find(clusterLabel.EmpireName);
                if (empireState == null) continue;
                clusterLabels.Add(EmpireWorldMapLabel.Create(
                    empireEntityId: empireState.EntityId,
                    hexTile: clusterLabel.Position,
                    empireName: clusterLabel.EmpireName,
                    primaryColorId: clusterLabel.PrimaryColorId,
                    secondaryColorId: clusterLabel.SecondaryColorId,
                    rotation: clusterLabel.Rotation,
                    textStrokeWidth: clusterLabel.TextStrokeWidth,
                    fontSize: clusterLabel.FontSize,
                    fontSpacing: clusterLabel.FontSpacing,
                    pathPoints: clusterLabel.CharacterPoints,
                    useTextPaths: GlobalWorldMapRenderer.Instance.UseEmpireLabelTextPaths));
            }

            return Div.Create(className: "absolute-fill", children: clusterLabels);
        }
    }

    [RishValueType]
    public struct WorldMapLabelsState
    {
        public bool showEmpireLabels;
        [Default]
        private static WorldMapLabelsState Default => new() { showEmpireLabels = UserPrefs.ShowEmpireTerritory };
    }
}