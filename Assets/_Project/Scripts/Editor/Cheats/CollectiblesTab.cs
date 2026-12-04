using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.Cheats
{
    public class CollectiblesTab : CheatTab
    {
        private List<CollectibleDesc> Collectibles { get; } = new List<CollectibleDesc>(256);
        private List<CollectibleDesc> FilteredCollectibles = new List<CollectibleDesc>(256);

        private EditorLayoutCachedListView<CollectibleDesc> CollectiblesList;

        private string Search = "";
        private int GenericId = 1;
        private ulong PlayerId;

        public CollectiblesTab()
        {
            CollectiblesList = new EditorLayoutCachedListView<CollectibleDesc>();
            CollectiblesList.ItemGetter = () => FilteredCollectibles;
            CollectiblesList.ItemRenderer = (collectible, i) => AddCollectible(collectible, PlayerId, i % 2 == 0);
        }

        public override void OnPlayMode(bool playMode)
        {
            if (playMode)
            {
                EditorCoroutineUtility.StartCoroutine(SetCollectibleItems(), this);
            }
            else
            {
                //Keep lists outside of play mode so ppl can look up ids without going to csv / play mode
                //Collectibles.Clear();
                //FilteredCollectibles.Clear();
            }
        }

        private IEnumerator SetCollectibleItems()
        {
            while (!CollectibleDesc.Initialized)
            {
                yield return new EditorWaitForSeconds(1f);
            }

            Collectibles.AddRange(CollectibleDesc.Enumerator);
            Collectibles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            FilteredCollectibles.AddRange(Collectibles);
        }

        protected override void RenderHeader()
        {
            // Evil button begone!
            // AddAllItems();

            var newSearch = EditorGUILayout.TextField("Search", Search);
            if (newSearch != Search)
            {
                Search = newSearch;
                var s = newSearch.ToLower();
                FilteredCollectibles.Clear();
                FilteredCollectibles.AddRange(Collectibles.Where(a => a.Name.ToLower().Contains(s)));
            }
        }

        protected override void RenderCheatArea(ulong playerId, bool isInteractable)
        {
            PlayerId = playerId;
            AddGeneric(playerId);
            CollectiblesList.IsInteractable = isInteractable;
            CollectiblesList.OnGUI();
        }

        private void AddAllItems()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Toggle All"))
            {
                foreach (var item in CollectibleDesc.Enumerator)
                {
                    Cheat(this.PlayerId, item.Id);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private void AddGeneric(ulong playerId)
        {
            EditorGUILayout.BeginHorizontal(OddStyle);

            GenericId = EditorGUILayout.IntField(GUIContent.none, GenericId);
            if (GUILayout.Button("Toggle"))
            {
                Cheat(playerId, GenericId);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void AddCollectible(CollectibleDesc collectible, ulong playerId, bool even)
        {
            EditorGUILayout.BeginHorizontal(even ? EvenStyle : OddStyle);

            EditorGUILayout.LabelField(collectible.Id.ToString(), GUILayout.Width(70));
            EditorGUILayout.LabelField(collectible.Name);
            if (GUILayout.Button("Toggle"))
            {
                Cheat(playerId, collectible.Id);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void Cheat(ulong playerId, int itemId)
        {
            CheatCommands.ToggleCollectible(playerId, itemId);
        }
    }
}