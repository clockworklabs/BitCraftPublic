using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using SpacetimeDB;
using UnityEngine;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.VFX.Emitters
{
    [Serializable]
    public class OnPassiveCraft : VFXSourceBehaviour
    {
        public enum PassiveCraftProgress
        {
            Disabled,
            InProgress,
            Completed,
        }

        private struct SlotState
        {
            public bool Initialized;
            public int SlotId;
            public int RecipeId;
            public PassiveCraftProgress Progress;
        }

        [SerializeField]
        private VfxReference onAppearVfx;

        [SerializeField]
        private VfxReference onDisappearVfx;

        [SerializeField, InlineButton("CreateNewRuleset", SdfIconType.Plus, "")]
        private PassiveCraftVisualRuleset visualRules;
        public PassiveCraftVisualRuleset VisualRules => visualRules;

        private List<Transform> _foundObjs = new();
        private List<SlotState> _slotStates = new();
        private VfxInstance _busyLoopInstance;
        private int _slotCount;

        private SubscriptionDictionary<VfxEvents.PassiveCraftEventKey, VfxEvents.PassiveCraftEventArgs>.SubscriptionToken _craftToken;

        public override void OnEnable()
        {
            if (SpacetimeService.conn?.IsActive ?? false)
            {
                if (EntityId == 0)
                {
                    // When in blueprint mode, this will be 0.
                    return;
                }

                var buildingState = BuildingState.Get(EntityId);
                if (buildingState == null)
                {
                    Debug.LogError($"No BuildingState! Couldn't initialize PassiveCraft VFX for building with EntityID={EntityId} at " +
                                   $"scene path: {Transform.GetFullScenePath()}");
                    return;
                }

                var buildingDesc = BuildingDesc.Get(buildingState.BuildingDescriptionId);
                if (buildingDesc == null)
                {
                    Debug.LogError($"No BuildingDesc! Couldn't initialize PassiveCraft VFX for building with " +
                                   $"EntityID={EntityId} and BuildingDescId={buildingState.BuildingDescriptionId} at " +
                                   $"scene path: {Transform.GetFullScenePath()}");
                    return;
                }

                _slotCount = buildingDesc.ConcurrentSlots();
            }

            var craftKey = new VfxEvents.PassiveCraftEventKey() { BuildingId = EntityId };
            _craftToken = VfxEvents.OnPassiveCraftEvent.Subscribe(craftKey, OnPassiveCraftEvent);

            UpdateIndicators();
        }

        public override void OnDisable()
        {
            VfxEvents.OnPassiveCraftEvent.Unsubscribe(_craftToken);

            if (_busyLoopInstance != null)
            {
                _busyLoopInstance.StopAndRelease();
                _busyLoopInstance = null;
            }
        }

        public override string GetDescription()
        {
            return "Plays VFX based on passive craft events that occur on this building. Also supports visual rules, which decide which mesh or meshes should show depending on the state of passive crafting happening here.";
        }

        private void OnPassiveCraftEvent(VfxEvents.PassiveCraftEventArgs args)
        {
            UpdateIndicators();
        }

        private void UpdateIndicators()
        {
            // Is null when we have a passive craft building in a blank scene for testing.
            if (!SpacetimeService.conn.IsActive)
            {
                return;
            }

            UpdateSlotStates();

            foreach (var rule in visualRules.rules)
            {
                EvaluateRule(rule);
            }
        }

        private void UpdateSlotStates()
        {
            _slotStates.Clear();
            // TODO: For now just pretend we have fully completed slots. We need to decide what we want to show now that passive craft buildings are shared.
            for (var j = 0; j < _slotCount; j++)
            {
                _slotStates.Add(new SlotState
                {
                    Initialized = true,
                    SlotId = j,
                    RecipeId = 0,
                    Progress = PassiveCraftProgress.Completed
                });
            }
        }

        private void EvaluateRule(PassiveCraftVisualRule rule)
        {
            if (!Find(rule.gameObjectNames, _foundObjs))
            {
                return;
            }

            int matches = _slotStates
                .Where(state => IsCorrectRecipe(rule, state.RecipeId))
                .Where(state => IsCorrectProgress(rule, state.Progress))
                .Count(state => IsCorrectSlot(rule, state.SlotId));

            switch (rule.enableMode)
            {
                case PassiveCraftVisualRule.EnableMode.Together:
                    foreach (var obj in _foundObjs)
                    {
                        SetObjectEnabled(obj.gameObject, matches > 0);
                    }
                    break;

                case PassiveCraftVisualRule.EnableMode.OneByOne:
                    for (int i = 0; i < _foundObjs.Count; i++)
                    {
                        SetObjectEnabled(_foundObjs[i].gameObject, i < matches);
                    }
                    break;
            }
        }

        private void SetObjectEnabled(GameObject obj, bool enable)
        {
            var wasEnabled = obj.activeSelf;
            if (wasEnabled && !enable)
            {
                Vfx.PlayOneShot(onDisappearVfx, obj.transform.position, GameObject);
                obj.gameObject.SetActive(false);
            }
            if (!wasEnabled && enable)
            {
                Vfx.PlayOneShot(onAppearVfx, obj.transform.position, GameObject);
                obj.gameObject.SetActive(true);
            }
        }

        private bool IsCorrectRecipe(PassiveCraftVisualRule rule, int recipeId)
        {
            return rule.anyRecipe || rule.recipes.Any(r => r.id == recipeId);
        }

        private bool IsCorrectProgress(PassiveCraftVisualRule rule, PassiveCraftProgress progress)
        {
            return rule.progressFilter switch
            {
                PassiveCraftVisualRule.ProgressFilter.Ongoing => progress == PassiveCraftProgress.InProgress,

                PassiveCraftVisualRule.ProgressFilter.Complete => progress == PassiveCraftProgress.Completed,

                PassiveCraftVisualRule.ProgressFilter.OngoingOrComplete => progress is not PassiveCraftProgress.Disabled,

                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private bool IsCorrectSlot(PassiveCraftVisualRule rule, int slot)
        {
            return rule.anySlot || rule.slot == slot;
        }

        // private SlotState GetSlotState(int slot, InventoryState inventory)
        // {
        //     var passiveCraftStates = SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(inventory.OwnerEntityId);
        //     var passiveCraftState = passiveCraftStates.FirstOrDefault(s => s.Slot == slot);
        //
        //     if (passiveCraftState != null)
        //     {
        //         return new SlotState { Progress = PassiveCraftProgress.InProgress, RecipeId = passiveCraftState.RecipeId, SlotId = slot, Initialized = true };
        //     }
        //
        //     if (inventory.GetPocketContents(slot) != null)
        //     {
        //         var state = BuildingState.Get(EntityId);
        //         var function = state.InventoryIndexToBuildingFunction(inventory.InventoryIndex);
        //         var recipe = CraftingRecipeDesc.Get(inventory.GetPocketContents(slot).ItemId,
        //             function.FunctionType);
        //
        //         var progress = inventory.GetPocketContents(slot).Quantity > 0
        //             ? PassiveCraftProgress.Completed
        //             : PassiveCraftProgress.Disabled;
        //
        //         return new SlotState { Progress = progress, RecipeId = recipe.Id, SlotId = slot, Initialized = true };
        //     }
        //
        //     return new SlotState { Progress = PassiveCraftProgress.Disabled, RecipeId = 0, SlotId = slot, Initialized = true };
        // }

        private bool Find(string[] names, List<Transform> output)
        {
            output.Clear();

            var parent = Entity as MonoBehaviour;
            if (parent == null)
            {
                Debug.LogError($"This Passive Crafting building doesn't have an IEntity parent! Path = {Transform.GetFullScenePath()}", GameObject);
                return false;
            }

            foreach (var name in names)
            {
                var t = parent.transform.DeepFind(name);
                if (t != null)
                {
                    output.Add(t);
                }
                else
                {
                    Log.Verbose($"This Passive Crafting building can't find an indicator named {name}! Path = {Transform.GetFullScenePath()}");
                }
            }

            return true;
        }

#if UNITY_EDITOR
        public void DebugTurnOn()
        {
            _slotStates = new List<SlotState>() { new SlotState() { SlotId = 0, RecipeId = 0, Progress = PassiveCraftProgress.InProgress } };

            for (int j = 0; j < visualRules.rules.Count; j++)
            {
                EvaluateRule(visualRules.rules[j]);
            }
        }

        public void DebugTurnOff()
        {
            _slotStates = new List<SlotState>();

            for (int j = 0; j < visualRules.rules.Count; j++)
            {
                EvaluateRule(visualRules.rules[j]);
            }
        }

        private void CreateNewRuleset()
        {
            const string rulesPath = "Assets/_Project/StaticAssets/ScriptableObjects/Vfx/PassiveCraftVisualRules";

            var absoluteSavePath = EditorUtility.SaveFilePanel("Create new visual ruleset", rulesPath, "NewVisualRuleset", "asset");
            if (string.IsNullOrEmpty(absoluteSavePath))
                return;

            int assetsIndex = absoluteSavePath.IndexOf("Assets/", StringComparison.Ordinal);
            var relativeSavePath = absoluteSavePath.Substring(assetsIndex);

            var so = ScriptableObject.CreateInstance<PassiveCraftVisualRuleset>();
            AssetDatabase.CreateAsset(so, relativeSavePath);
            EditorGUIUtility.PingObject(so);
            visualRules = so;
        }
#endif
    }
}