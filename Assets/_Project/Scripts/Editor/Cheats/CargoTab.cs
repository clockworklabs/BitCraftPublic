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
    public class CargoTab : CheatTab
    {
        private List<CargoDesc> Cargos { get; } = new List<CargoDesc>(256);
        private List<CargoDesc> FilteredCargo = new List<CargoDesc>(256);

        private EditorLayoutCachedListView<CargoDesc> CargoList;

        private string Search = "";
        private int Count = 1;
        private int GenericId = 1;
        private ulong PlayerId;

        public CargoTab()
        {
            CargoList = new EditorLayoutCachedListView<CargoDesc>();
            CargoList.ItemGetter = () => FilteredCargo;
            CargoList.ItemRenderer = (cargo, i) => AddCargo(cargo, PlayerId, i % 2 == 0);
        }

        public override void OnPlayMode(bool playMode)
        {
            if (playMode)
            {
                EditorCoroutineUtility.StartCoroutine(SetCargos(), this);
            }
            else
            {
                //Keep lists outside of play mode so ppl can look up ids without going to csv / play mode
                //Cargos.Clear();
                //FilteredCargo.Clear();
            }
        }

        private IEnumerator SetCargos()
        {
            while (SpacetimeService.conn == null || CargoDesc.Enumerator.Count() <= 0)
            {
                yield return new EditorWaitForSeconds(1f);
            }

            Cargos.Clear();
            Cargos.AddRange(CargoDesc.Enumerator);
            Cargos.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            FilteredCargo.AddRange(Cargos);
        }

        protected override void RenderHeader()
        {
            var newSearch = EditorGUILayout.TextField("Search", Search);
            if (newSearch != Search)
            {
                Search = newSearch;
                var s = newSearch.ToLower();
                FilteredCargo.Clear();
                FilteredCargo.AddRange(Cargos.Where(a => a.Name.ToLower().Contains(s)));
            }
            Count = EditorGUILayout.IntField("Count", Count);
        }

        protected override void RenderCheatArea(ulong playerId, bool isInteractable)
        {
            PlayerId = playerId;
            AddGeneric(playerId);
            CargoList.IsInteractable = isInteractable;
            CargoList.OnGUI();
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

        private void AddCargo(CargoDesc cargo, ulong playerId, bool even)
        {
            EditorGUILayout.BeginHorizontal(even ? EvenStyle : OddStyle);

            EditorGUILayout.LabelField(cargo.Id.ToString(), GUILayout.Width(70));
            EditorGUILayout.LabelField(cargo.Name);
            if (GUILayout.Button("Cheat"))
            {
                Cheat(playerId, cargo.Id);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void Cheat(ulong playerId, int cargoId)
        {
            CheatCommands.GrantCargo(playerId, cargoId);
        }
    }
}