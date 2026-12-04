using System;
using System.Collections;
using System.Collections.Generic;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft.Cheats
{
    public class ItemsTab : CheatTab
    {
        private List<ItemDesc> Items = new List<ItemDesc>(1024);
        private List<ItemDesc> FilteredItems = new List<ItemDesc>(1024);

        private EditorLayoutCachedListView<ItemDesc> ItemsList;

        private string Search = "";
        private int Count = 1;
        private int GenericId = 1;
        private ulong PlayerId;

        public ItemsTab()
        {
            ItemsList = new EditorLayoutCachedListView<ItemDesc>();
            ItemsList.ItemGetter = () => FilteredItems;
            ItemsList.ItemRenderer = (item, i) => AddItem(item, PlayerId, i % 2 == 0);
        }

        public override void OnPlayMode(bool playMode)
        {
            if (playMode)
            {
                EditorCoroutineUtility.StartCoroutine(SetItems(), this);
            }
            else
            {
                //Keep lists outside of play mode so ppl can look up ids without going to csv / play mode
                //Items.Clear();
                //FilteredItems.Clear();
            }
        }

        private IEnumerator SetItems()
        {
            while (SpacetimeService.conn == null || ItemDesc.Enumerator.Count() == 0)
            {
                yield return new EditorWaitForSeconds(1f);
            }

            Items.Clear();
            FilteredItems.Clear();
            Items.AddRange(ItemDesc.Enumerator);
            Items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            FilteredItems.AddRange(Items);
        }

        protected override void RenderHeader()
        {
            var newSearch = EditorGUILayout.TextField("Search", Search);
            if (newSearch != Search)
            {
                Search = newSearch;
                var s = newSearch.ToLower();
                FilteredItems.Clear();
                FilteredItems.AddRange(Items.Where(a => a.Name.ToLower().Contains(s)));
            }
            Count = EditorGUILayout.IntField("Count", Count);
        }

        protected override void RenderCheatArea(ulong playerId, bool isInteractable)
        {
            PlayerId = playerId;
            AddGeneric(playerId);
            ItemsList.IsInteractable = isInteractable;
            ItemsList.OnGUI();
        }

        private void AddGeneric(ulong playerId)
        {
            EditorGUILayout.BeginHorizontal(OddStyle);

            GenericId = EditorGUILayout.IntField(GUIContent.none, GenericId);
            if (GUILayout.Button("Cheat"))
            {
                Cheat(playerId, GenericId);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void AddItem(ItemDesc item, ulong playerId, bool even)
        {
            EditorGUILayout.BeginHorizontal(even ? EvenStyle : OddStyle);

            EditorGUILayout.LabelField(item.Id.ToString(), GUILayout.Width(70));
            EditorGUILayout.LabelField(item.ItemListId != 0 ? $"ITEMLIST: {item.Name}" : item.Name);
            if (GUILayout.Button("Cheat"))
            {
                Cheat(playerId, item.Id);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void Cheat(ulong playerId, int itemId)
        {
            CheatCommands.GrantItem(playerId, itemId, Count);
        }
    }
}