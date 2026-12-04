using System.Linq;
using System.Collections.Generic;
using BitCraft.Onboarding.New;
using SpacetimeDB;

namespace BitCraft.Spacetime
{

    public partial class PlayerState
    {
        static PlayerState()
        {
            SpacetimeService.conn.Db.PlayerState.OnDelete += (EventContext dbEvent, PlayerState deletedValue) => //DAB Note: Hide this behind a define
            {
                if (deletedValue.EntityId == Player.LocalEntityId)
                {
                    if (dbEvent.Event is Event<Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer.GetType() != typeof(Reducer.TransferPlayerDelayed))
                    {
                        Log.Error($"Local PlayerState is being deleted by {(dbEvent == null ? "subscription update" : "reducer " + reducer.ReducerEvent.Reducer.GetType())}");
                    }
                }
            };
        }

        public PlayerState(PlayerState other) : this()
        {
            SignedIn = other.SignedIn;
            TeleportLocation = other.TeleportLocation != null ? new TeleportLocation()
            {
                Location = (OffsetCoordinatesSmallMessage)other.TeleportLocation.Location.ToOffsetCoordinates(),
                LocationType = other.TeleportLocation.LocationType
            } : null;
            EntityId = other.EntityId;
        }

        public string Username => PlayerUsernameState.Get(EntityId).Username;

        public string CensoredUsername => PlayerUsernameState.Get(EntityId).CensoredUsername;

        public PlayerState Clone()
        {
            return new PlayerState(this);
        }

        public static PlayerState Get(ulong EntityId)
        {
            return SpacetimeService.conn.Db.PlayerState.EntityId.Find(EntityId);
        }

        public static PlayerState TryGet(ulong EntityId)
        {
            return SpacetimeService.conn.Db.PlayerState.EntityId.Find(EntityId);
        }

        public static bool TryGet(ulong EntityId, out PlayerState result)
        {
            result = SpacetimeService.conn.Db.PlayerState.EntityId.Find(EntityId);
            return result != null;
        }

        public FloatHexTile CoordinatesFloat => MobileEntityState.Get(EntityId).Location;
        public SmallHexTile SmallHexTileCoordinates => CoordinatesFloat.ParentSmallTile;
        public LargeHexTile LargeHexTileCoordinates => CoordinatesFloat.ParentLargeTile;


        // DAB Note: This check is only necessary until we filter player states by locations. Remove all instances of this call once we do.
        public bool IsPlayerLoadedInSurroundingChunks()
        {
            if (!MobileEntityState.TryGet(EntityId, out var _))
            {
                UnityEngine.Debug.LogWarning("TODO: PlayerState needs to be filtered by location.");
                return false;
            }
            return true;
        }

        public List<EquipmentSlot> EquipmentSlots
        {
            get => EquipmentState.ActiveEquipmentSlots(EntityId, true);
        }

        public int LevelInSkill(int skillId)
        {
            if (skillId == (int)SkillType.Any)
            {
                return ExperienceState.Get(EntityId).ExperienceStacks.Max(s => s.Level);
            }
            return ExperienceState.Get(EntityId).ExperienceStacks.FirstOrDefault(s => s.SkillId == skillId)?.Level ?? 0;
        }

        public int GetAmountHeld(ItemDesc item)
        {
            return InventoryState.QuantityOfItem_Player(EntityId, item.Id);
        }

        public InventoryState Inventory => InventoryState.GetByOwner(EntityId, 0);
        public InventoryState Toolbelt => InventoryState.GetByOwner(EntityId, 1);
        public InventoryState Wallet => InventoryState.GetByOwner(EntityId, 2);

        public int CargoId => InventoryState.GetByOwner(EntityId, 0)?.GetCargoPockets()?.First()?.Contents?.ItemId ?? 0;

        public bool Incapacitated => HealthState.GetHealth(EntityId) <= 0;

        public int Level
        {
            get
            {
                var skills = SkillDesc.Enumerator.ToList();
                SkillDesc highestSkill = null;
                var highestXp = 0;
                var highestLevel = 0;
                var exp = ExperienceState.Get(EntityId);
                for (int i = 0, n = skills.Count; i < n; i++)
                {
                    var skill = skills[i];
                    var experience = exp.ExperienceStacks.First(stack => stack.SkillId == skill.Id);
                    if (highestSkill == null || experience.Quantity > highestXp)
                    {
                        highestSkill = skill;
                        highestLevel = experience.Level;
                        highestXp = experience.Quantity;
                    }
                }

                return highestLevel;
            }
        }

        public StaminaState StaminaState
        {
            get
            {
                return StaminaState.Get(EntityId);
            }
        }

        public float Stamina
        {
            get { return StaminaState.Stamina; }
        }

        public int GetStatAsInt(CharacterStatType statType)
        {
            return (int)CharacterStatsState.Stat(EntityId, statType);
        }

        public bool CanExtract() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Extract);
        public bool CanOpenSettings() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.OptionsMenu);
        public bool CanUseInventory() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Inventory);
        public bool CanBuild() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Build);
        public bool CanCraft() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Craft);
        public bool CanUseMap() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Map);
        public bool CanTeleport() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Teleport);
        public bool CanCombat() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Combat);
        public bool CanOpenSkills() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.SkillsWindow);
        public bool CanOpenCharacter() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.CharacterWindow);
        public bool CanUseCompendium() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.CompendiumWindow);
        public bool CanToggleRpWalk() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Sprint);
        public bool CanResetCamera() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.ResetCamera);
        public bool CanEat() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Eat);
        public bool CanRead() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Read);
        public bool CanRest() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Rest);
        public bool CanChat() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Chat);
        public bool CanDoAdvancedActions() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.AdvancedActions);
        public bool CanUseTradeFinder() => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.TradeFinderWindow);

        public ExperienceStack GetBestSkill()
        {
            var exp = ExperienceState.Get(EntityId);
            return exp.GetBestSkill();
        }


        private int cargoMovementSpeedStatIndex = -1; // cache the cargo speed debuff index value
        public float CarryCargoSpeedModifier
        {
            get
            {
                var activeBuffState = ActiveBuffState.Get(EntityId);
                var carryCargoDebuff = activeBuffState.ActiveBuffs.FirstOrDefault(bs => BuffDesc.Get(bs.BuffId)?.BuffTypeId == (int)BuffCategory.CarryCargo && activeBuffState.BuffRemainingTime(bs.BuffId) != 0);

                if (carryCargoDebuff != null && carryCargoDebuff.Values.Count > 0)
                {
                    // Find the proper value for the movement speed debuff
                    if (cargoMovementSpeedStatIndex < 0)
                    {
                        var cargoDebuff = BuffDesc.Get(carryCargoDebuff.BuffId);
                        int statIndex = CharacterStatDesc.IndexOf(cargoDebuff.Stats, CharacterStatType.MovementMultiplier);
                        if (statIndex < 0)
                        {
                            UnityEngine.Debug.LogError("Cargo does not reduce movement speed.");
                            return 1f;
                        }
                        cargoMovementSpeedStatIndex = statIndex;
                    }

                    return carryCargoDebuff.Values[cargoMovementSpeedStatIndex];
                }
                return 1f;
            }
        }

        public bool HasToolLevel(ToolTypeDesc toolType, int level)
        {
            if (toolType == null)
            {
                return true;
            }
            // Get all existing tools of the right type and level
            var all = ToolDesc.Enumerator.ToList();
            all.RemoveAll((t) => ToolTypeDesc.Get(t.ToolType) != toolType || t.Level < level);

            // Check inventory (todo: toolbelt)
            foreach (var tool in all)
            {
                var itemStacks = new List<ItemStack> { new ItemStack() { ItemId = tool.ItemId, Quantity = 1 } };
                if (Toolbelt.Has(itemStacks))
                {
                    return true;
                }
            }

            // Check equipped tool
            var itemId = EquipmentSlots[(int)EquipmentSlotType.MainHand].ItemId;
            return all.Find((t) => t.ItemId == itemId) != null;
        }

        public int CollectibleInVaultCount(CollectibleDesc col)
        {
            if (col == null)
            {
                return 0;
            }
            return VaultState.Get(EntityId).GetCollectibleWithId(col.Id)?.Count ?? 0;
        }

        public bool IsStandingInEntityFootprint(ulong entityId)
        {
            if (!IsPlayerLoadedInSurroundingChunks())
            {
                UnityEngine.Debug.LogWarning("Cannot evaluate since the player is not in proximity");
                return false;
            }

            if (FootprintTileState.TryGetFootprintsOnLocation(SmallHexTileCoordinates, out var existingFootprints))
            {
                foreach (var f in existingFootprints)
                {
                    if (f.OwnerEntityId == entityId)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public Dictionary<int, int> GetAllSkills()
        {
            var exp = ExperienceState.Get(EntityId).ExperienceStacks;
            Dictionary<int, int> r = new Dictionary<int, int>(exp.Count);
            foreach (var e in exp)
            {
                r.Add(e.SkillId, e.Level);
            }
            return r;
        }
    }
}