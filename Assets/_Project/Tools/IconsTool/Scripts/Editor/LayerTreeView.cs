using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityObject = UnityEngine.Object;


namespace BitCraft.IconsTool
{
    public class LayerTreeView : TreeView
    {
        public event Action<UnityEngine.Object> OnSelection;

        private Layer RootLayer { get; }

        private Texture2D LayersIcon { get; }
        private Texture2D IconsIcon { get; }

        public int RowsCount => GetRows().Count;

        public LayerTreeView(Layer rootLayer, Texture2D layersIcon, Texture2D iconsIcon, TreeViewState state) : base(state)
        {
            RootLayer = rootLayer;
            LayersIcon = layersIcon;
            IconsIcon = iconsIcon;

            Reload();
        }

        public void Deselect()
        {
            SetSelection(new int[] { }, TreeViewSelectionOptions.FireSelectionChanged);
        }

        protected override TreeViewItem BuildRoot()
        {
            return new TreeViewItem
            {
                id = 0,
                depth = -1
            };
        }

        protected override IList<TreeViewItem> BuildRows(TreeViewItem root)
        {
            var rows = GetRows() ?? new List<TreeViewItem>(200);
            rows.Clear();

            var layer = RootLayer;
            if (layer != null)
            {
                if (layer.ChildrenCount > 0)
                {
                    AddChildrenRecursive(layer, root, rows);
                }
            }

            SetupDepthsFromParentsAndChildren(root);

            return rows;
        }

        private void AddChildrenRecursive(Layer parentLayer, TreeViewItem item, ICollection<TreeViewItem> rows)
        {
            item.children = new List<TreeViewItem>(parentLayer.ChildrenCount);
            for (int i = 0, n = parentLayer.LayersCount; i < n; i++)
            {
                var childLayer = parentLayer.GetLayer(i);
                var childItem = CreateItem(childLayer);
                item.AddChild(childItem);
                rows.Add(childItem);

                if (childLayer.ChildrenCount <= 0)
                {
                    continue;
                }

                if (IsExpanded(childItem.id))
                {
                    AddChildrenRecursive(childLayer, childItem, rows);
                }
                else
                {
                    childItem.children = CreateChildListForCollapsedParent();
                }
            }

            for (int i = 0, n = parentLayer.IconsCount; i < n; i++)
            {
                var childLayer = parentLayer.GetIcon(i);
                var childItem = CreateItem(childLayer);
                item.AddChild(childItem);
                rows.Add(childItem);
            }
        }

        private TreeViewItem CreateItem(Layer layer)
        {
            var item = new TreeViewItem(layer.GetInstanceID()) { icon = LayersIcon };

            return item;
        }

        private TreeViewItem CreateItem(Icon icon)
        {
            var item = new TreeViewItem(icon.GetInstanceID()) { icon = IconsIcon };

            return item;
        }

        protected override void SelectionChanged(IList<int> selectedIds)
        {
            base.SelectionChanged(selectedIds);

            if (selectedIds.Count != 1)
            {
                OnSelection?.Invoke(null);
                return;
            }

            var obj = EditorUtility.InstanceIDToObject(selectedIds[0]);
            OnSelection?.Invoke(obj);
        }

        protected override void RowGUI(RowGUIArgs args)
        {
            var iconRect = args.rowRect;
            iconRect.x += GetContentIndent(args.item);
            iconRect.width = 16f;

            var labelRect = args.rowRect;
            labelRect.x = iconRect.xMax;
            labelRect.width -= labelRect.x;

            GUI.DrawTexture(iconRect, args.item.icon, ScaleMode.ScaleToFit);

            var obj = EditorUtility.InstanceIDToObject(args.item.id);

            GUI.Label(labelRect, obj.name);
        }
    }
}