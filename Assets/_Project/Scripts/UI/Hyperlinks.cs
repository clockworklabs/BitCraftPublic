using System.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public static partial class Hyperlinks
    {
        public static event Action<LargeHexTile, ulong> OnCoordinatesInteraction;

        private const string ParseRegex = @"(?:\[(?<label>[^\]]*)\])?\((?:(?<type>" + CoordTag + @")=(?<value>\d+,\d+)|(?<type>" + ItemTag + "|" + CargoTag + "|" + ResourceTag + "|" + BuildingTag + "|" + CollectibleTag + "|" + EnemyTag + "|" + KnowledgeTag + "|" + SkillTag + "|" + ProfessionTag + "|" + AchievementTag + "|" + ClaimTag + "|" + QuestTag + "|" + AbilityCustomTag + @")=(?<value>\d+))\)";

        public static bool HasHyperlinks(this string text) => !string.IsNullOrWhiteSpace(text) && Regex.IsMatch(text, ParseRegex);

        public static string Parse(string text, bool isInNoParseContext = false)
        {
            return text.Replace(ParseRegex, isInNoParseContext ? ParseReplaceInNoParseContext : ParseReplace);
        }

        [SapTarget]
        private static bool ParseReplace(StringBuilder builder, Match match) => ParseReplace(builder, match, false);
        [SapTarget]
        private static bool ParseReplaceInNoParseContext(StringBuilder builder, Match match) => ParseReplace(builder, match, true);
        private static bool ParseReplace(StringBuilder builder, Match match, bool isInNoParseContext)
        {
            var groups = match.Groups;
            var labelGroup = groups["label"];
            var typeGroup = groups["type"];
            var valueGroup = groups["value"];

            if (!typeGroup.Success || !valueGroup.Success) return false;

            var type = typeGroup.Value;
            var value = valueGroup.Value;

            string entityName;
            Rarity? entityRarity;
            switch (type)
            {
                case ItemTag:
                    if (!int.TryParse(value, out var itemId) || !ItemDesc.TryGet(itemId, out var item)) return false;
                    entityName = I18N.Get(item.Name);
                    entityRarity = new Rarity(item.Rarity);
                    break;
                case CargoTag:
                    if (!int.TryParse(value, out var cargoId) || !CargoDesc.TryGet(cargoId, out var cargo)) return false;
                    entityName = I18N.Get(cargo.Name);
                    entityRarity = new Rarity(cargo.Rarity);
                    break;
                case ResourceTag:
                    if (!int.TryParse(value, out var resourceId) || !ResourceDesc.TryGet(resourceId, out var resource)) return false;
                    entityName = I18N.Get(resource.Name);
                    entityRarity = new Rarity(resource.Rarity);
                    break;
                case BuildingTag:
                    if (!int.TryParse(value, out var buildingId) || !BuildingDesc.TryGet(buildingId, out var building)) return false;
                    entityName = I18N.Get(building.Name);
                    entityRarity = null;
                    break;
                case CollectibleTag:
                    if (!int.TryParse(value, out var collectibleId) || !CollectibleDesc.TryGet(collectibleId, out var collectible)) return false;
                    entityName = I18N.Get(collectible.Name);
                    entityRarity = null;
                    break;
                case EnemyTag:
                    if (!int.TryParse(value, out var enemyId) || !EnemyDesc.TryGet((EnemyType)enemyId, out var enemy)) return false;
                    entityName = I18N.Get(enemy.Name);
                    entityRarity = enemy.Rarity;
                    break;
                case KnowledgeTag:
                    if (!int.TryParse(value, out var knowledgeId) || !KnowledgeScrollDesc.TryGet(knowledgeId, out var knowledge)) return false;
                    entityName = I18N.Get(knowledge.Title);
                    entityRarity = null;
                    break;
                case SkillTag:
                    if (!int.TryParse(value, out var skillId) || !SkillDesc.TryGet(skillId, out var skill) || skill.SkillCategory != SkillCategory.Adventure) return false;
                    entityName = I18N.Get(skill.Name);
                    entityRarity = null;
                    break;
                case ProfessionTag:
                    if (!int.TryParse(value, out var professionId) || !SkillDesc.TryGet(professionId, out var profession) || profession.SkillCategory != SkillCategory.Profession) return false;
                    entityName = I18N.Get(profession.Name);
                    entityRarity = null;
                    break;
                case AchievementTag:
                    if (!int.TryParse(value, out var achievementId) || !AchievementDesc.TryGet(achievementId, out var achievement)) return false;
                    entityName = I18N.Get(achievement.Name);
                    entityRarity = null;
                    break;
                case ClaimTag:
                    if (!ulong.TryParse(value, out var claimEntityId) || !ClaimState.TryGet(claimEntityId, out var claim)) return false;
                    entityName = I18N.Get(claim.Name);
                    entityRarity = null;
                    break;
                case CoordTag:
                    var parts = value.Split(',');

                    if (!int.TryParse(parts[0], out var z) || !int.TryParse(parts[1], out var x)) return false;

                    var offsetCoords = new OffsetCoordinates(x, z, Dimensions.OVERWORLD);

                    var hexTile = LargeHexTile.FromOffsetCoordinates(offsetCoords);

                    if (!Dimensions.IsInBounds(DimensionDescriptionState.Get(Dimensions.OVERWORLD), hexTile))
                    {
                        builder.Append("[");
                        builder.Append(z);
                        builder.Append(",");
                        builder.Append(x);
                        builder.Append("] ");
                        return true;
                    }

                    if (TryGetEntityAtCoordinates(hexTile, out _, out var entityAtCoordinates))
                    {
                        if (entityAtCoordinates is ClaimState claimState)
                        {
                            if (claimState.Neutral)
                            {
                                builder.Append("[");
                                builder.Append(claimState.Name);
                                builder.Append("] ");
                            }
                            else
                            {
                                builder.Append(Parse($"(claim={claimState.EntityId}) ", isInNoParseContext));
                            }
                        }
                        else if (entityAtCoordinates is BuildingState buildingState)
                        {
                            var url = $"(build={buildingState.BuildingDescriptionId}) ";
                            var hyperlink = BuildingNicknameState.TryGet(buildingState.EntityId, out var nicknameState) ? $"[{nicknameState.CensoredNickname}]{url}" : url;
                            builder.Append(Parse(hyperlink, isInNoParseContext));
                        }
                        else if (entityAtCoordinates is ResourceState resourceState)
                        {
                            builder.Append(Parse($"(res={resourceState.ResourceId}) ", isInNoParseContext));
                        }
                    }

                    entityName = $"{z}, {x}";
                    entityRarity = null;
                    break;
                case QuestTag:
                    if (!int.TryParse(value, out var questDescId) || !QuestChainDesc.TryGet(questDescId, out var questDesc)) return false;
                    entityName = I18N.Get(questDesc.Name);
                    entityRarity = null;
                    break;
                case AbilityCustomTag:
                    if (!int.TryParse(value, out var abilityCustomId) || !AbilityCustomDesc.TryGet(abilityCustomId, out var abilityCustomDesc)) return false;
                    entityName = I18N.Get(abilityCustomDesc.AbilityName);
                    entityRarity = null;
                    break;
                default: return false;
            }
            var label = labelGroup.Success ? labelGroup.Value.Trim() : null;
            if (string.IsNullOrWhiteSpace(label))
            {
                if (string.IsNullOrWhiteSpace(entityName)) return false;
                label = $"[{entityName}]";
            }

            if (isInNoParseContext)
            {
                builder.Append("</noparse>");
            }
            builder.Append("<link=");
            builder.Append(type);
            builder.Append(":");
            builder.Append(value);
            builder.Append("><style=color-");
            builder.Append(entityRarity.HasValue ? entityRarity.ToString() : "yellow");
            builder.Append(">");
            builder.Append(label);
            builder.Append("</style></link>");
            if (isInNoParseContext)
            {
                builder.Append("<noparse>");
            }

            return true;
        }

        private const string LinkRegex = @"\b(?:(?<type>" + CoordTag + @"):(?<value>\d+,\d+)|(?<type>" + ItemTag + "|" + CargoTag + "|" + ResourceTag + "|" + BuildingTag + "|" + CollectibleTag + "|" + EnemyTag + "|" + KnowledgeTag + "|" + SkillTag + "|" + ProfessionTag + "|" + AchievementTag + "|" + ClaimTag + "|" + QuestTag + "|" + AbilityCustomTag + @"):(?<value>\d+))\b";
        public static bool ParseLinkId(string linkId, out string type, out string value)
        {
            type = null;
            value = null;

            var match = Regex.Match(linkId, LinkRegex);
            if (match.Success)
            {
                var groups = match.Groups;
                var typeGroup = groups["type"];
                var valueGroup = groups["value"];

                if (!typeGroup.Success || !valueGroup.Success) return false;

                type = typeGroup.Value;
                value = valueGroup.Value;

                return true;
            }

            return false;
        }
        public static bool ActOnLinkId(string linkId)
        {
            if (ParseLinkId(linkId, out var type, out var value))
            {
                switch (type)
                {
                    case ItemTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Items,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case CargoTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Cargo,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case ResourceTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Resources,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case BuildingTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Structures,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case CollectibleTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Collection,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case EnemyTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Creatures,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case KnowledgeTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Knowledge,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case SkillTag:
                        // TODO
                        return false;
                    case ProfessionTag:
                        UIState.Open(ModalType.Compendium,
                            new CompendiumModalProps
                            {
                                initialTab = CompendiumModal.Tab.Progression,
                                initialSelectedEntityId = int.Parse(value)
                            });
                        return true;
                    case AchievementTag:
                        // TODO
                        return false;
                    case ClaimTag:
                        var claimEntityId = ulong.Parse(value);
                        if (SpacetimeService.conn.Db.ClaimMemberState.PlayerClaim.Filter((Player.LocalEntityId, claimEntityId)).FirstOrDefault() != null)
                        {
                            UIState.Open(ModalType.Claims, new ClaimUniqueModalProps { entityId = claimEntityId });
                        }
                        else
                        {
                            UIState.Open(ModalType.ArbitraryClaim, new ArbitraryClaimUniqueModalProps { entityId = claimEntityId });
                        }
                        return true;
                    case CoordTag:
                        var parts = value.Split(',');
                        var z = int.Parse(parts[0]);
                        var x = int.Parse(parts[1]);

                        if (Dimensions.CurrentDimensionId != Dimensions.OVERWORLD)
                        {
                            UIState.ShowBannerNotification("You're in an interior", NotificationSeverity.ActionDenied);
                            return false;
                        }

                        var offsetCoords = new OffsetCoordinates(x, z, Dimensions.OVERWORLD);
                        var hexTile = LargeHexTile.FromOffsetCoordinates(offsetCoords);

                        if (!Dimensions.IsInBounds(hexTile))
                        {
                            UIState.ShowBannerNotification("Invalid coordinates", NotificationSeverity.ActionDenied);
                            return false;
                        }

                        TryGetEntityAtCoordinates(hexTile, out var entityIdAtLocation, out _);
                        OnCoordinatesInteraction?.Invoke(hexTile, entityIdAtLocation);
                        CameraController.Instance.GoToMap(hexTile.CenterTile);
                        return true;
                    case QuestTag:
                        UIState.Open(ModalType.QuestLog,
                            new QuestLogModalProps
                            {
                                externalQuestId = int.Parse(value),
                                externalNavigationTimestamp = Time.time
                            });
                        return true;
                }
            }

            return false;
        }
        public static bool ContextMenuLinkId(string linkId, Vector2 screenPosition)
        {
            if (ParseLinkId(linkId, out var type, out var value))
            {
                var valid = type != CoordTag || Dimensions.CurrentDimensionId == Dimensions.OVERWORLD;
                var canInspect = valid && type != AbilityCustomTag;

                var actions = new List<ContextualEntry>();

                if (canInspect)
                {
                    actions.Add(new ContextualEntry() { label = "Inspect", action = () => ActOnLinkId(linkId) });
                }

                if (type == CoordTag && valid)
                {
                    actions.Add(new ContextualEntry
                    {
                        label = "Track",
                        action = () =>
                        {
                            var parts = value.Split(',');
                            var z = int.Parse(parts[0]);
                            var x = int.Parse(parts[1]);
                            var hexTile = LargeHexTile.FromOffsetCoordinates(x, z, Dimensions.OVERWORLD);
                            if (TryGetEntityAtCoordinates(hexTile, out var entityIdAtLocation, out _))
                            {
                                OnCoordinatesInteraction?.Invoke(hexTile, entityIdAtLocation);
                                TrackingState.Track(entityIdAtLocation);
                            }
                            else
                            {
                                OnCoordinatesInteraction?.Invoke(hexTile, 0);
                                CoordinatesTrackingState.Track(hexTile);
                            }
                        }
                    });
                }

                actions.Add(new ContextualEntry { label = "Copy Hyperlink", action = () => CopyHyperlink(type, value) });

                UIState.ShowWorldContextMenu(screenPosition, actions, null);
            }

            return false;
        }

        [RequiresManagedContext]
        public static bool GetInfoOnLinkId(string linkId, out Element element)
        {
            element = Element.Null;
            return ParseLinkId(linkId, out var type, out var value) && GetInfoOnLinkId(type, value, out element);
        }
        [RequiresManagedContext]
        public static bool GetInfoOnLinkId(string type, string value, out Element element)
        {
            element = Element.Null;

            switch (type)
            {
                case ItemTag:
                    element = ItemInfo.Create(
                        id: int.Parse(value),
                        showHeader: true,
                        showFrame: true,
                        hideOpenInCompendium: true,
                        hideButtons: true);
                    return true;
                case CargoTag:
                    element = CargoInfo.Create(
                        id: int.Parse(value),
                        showHeader: true,
                        showFrame: true,
                        hideOpenInCompendium: true,
                        hideButtons: true);
                    return true;
                case ResourceTag:
                    element = ResourceInfo.Create(
                        id: int.Parse(value),
                        showHeader: true,
                        showFrame: true,
                        hideOpenInCompendium: true,
                        hideButtons: true);
                    return true;
                case BuildingTag:
                    element = BuildingInfo.Create(
                        id: int.Parse(value),
                        showHeader: true,
                        showFrame: false,
                        hideOpenInCompendium: true,
                        hideButtons: true);
                    return true;
                case CollectibleTag:
                    element = CollectibleInfo.Create(
                        id: int.Parse(value),
                        showHeader: true,
                        showFrame: true,
                        hideOpenInCompendium: true,
                        hideButtons: true);
                    return true;
                case AbilityCustomTag:
                    element = AbilityCustomInfo.Create(
                        id: int.Parse(value),
                        showHeader: true,
                        hideOpenInCompendium: true,
                        hideButtons: true);
                    return true;
            }

            return false;
        }

        private static string CreateHyperlink(string type, object value) => CreateHyperlink(type, value.ToString());
        private static string CreateHyperlink(string type, string value) => $"({type}={value})";

        public const string ItemTag = "item";
        public static string CreateItemHyperlink(int id) => CreateHyperlink(ItemTag, id);
        public static bool CopyItemHyperlink(int id, bool validate = true)
        {
            if (validate && !ItemDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(ItemTag, id, false);
        }

        public const string CargoTag = "cargo";
        public static string CreateCargoHyperlink(int id) => CreateHyperlink(CargoTag, id);
        public static bool CopyCargoHyperlink(int id, bool validate = true)
        {
            if (validate && !CargoDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(CargoTag, id, false);
        }

        public const string ResourceTag = "res";
        public static string CreateResourceHyperlink(int id) => CreateHyperlink(ResourceTag, id);
        public static bool CopyResourceHyperlink(int id, bool validate = true)
        {
            if (validate && !ResourceDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(ResourceTag, id, false);
        }

        public const string BuildingTag = "build";
        public static string CreateBuildingHyperlink(int id) => CreateHyperlink(BuildingTag, id);
        public static bool CopyBuildingHyperlink(int id, bool validate = true)
        {
            if (validate && !BuildingDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(BuildingTag, id, false);
        }

        public const string CollectibleTag = "coll";
        public static string CreateCollectibleHyperlink(int id) => CreateHyperlink(CollectibleTag, id);
        public static bool CopyCollectibleHyperlink(int id, bool validate = true)
        {
            if (validate && !CollectibleDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(CollectibleTag, id, false);
        }

        public const string EnemyTag = "mob";
        public static string CreateEnemyHyperlink(EnemyType type) => CreateHyperlink(EnemyTag, (int)type);
        public static bool CopyEnemyHyperlink(EnemyType type, bool validate = true)
        {
            if (validate && !EnemyDesc.TryGet(type, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(EnemyTag, (int)type, false);
        }

        public const string KnowledgeTag = "know";
        public static string CreateKnowledgeHyperlink(int id) => CreateHyperlink(KnowledgeTag, id);
        public static bool CopyKnowledgeHyperlink(int id, bool validate = true)
        {
            if (validate && !KnowledgeScrollDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(KnowledgeTag, id, false);
        }

        public const string SkillTag = "skill";
        public const string ProfessionTag = "prof";
        public static string CreateSkillHyperlink(int id) => CreateHyperlink(SkillDesc.TryGet(id, out var desc) && desc.SkillCategory == SkillCategory.Profession ? ProfessionTag : SkillTag, id);
        public static bool CopySkillHyperlink(int id, bool validate = true)
        {
            if (!SkillDesc.TryGet(id, out var desc))
            {
                if (validate)
                {
                    ShowInvalidHyperlinkNotification();
                }

                return validate;
            }

            switch (desc.SkillCategory)
            {
                case SkillCategory.Profession:
                    return CopyHyperlink(ProfessionTag, id, false);
                case SkillCategory.Adventure:
                    return CopyHyperlink(SkillTag, id, false);
                default:
                    return validate;
            }
        }

        public const string AchievementTag = "ach";
        public static string CreateAchievementHyperlink(int id) => CreateHyperlink(AchievementTag, id);
        public static bool CopyAchievementHyperlink(int id, bool validate = true)
        {
            if (validate && !AchievementDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(AchievementTag, id, false);
        }

        public const string ClaimTag = "claim";
        public static string CreateClaimHyperlink(ulong entityId) => CreateHyperlink(ClaimTag, entityId);
        public static bool CopyClaimHyperlink(ulong entityId, bool validate = true)
        {
            if (validate && SpacetimeService.conn.Db.ClaimState.EntityId.Find(entityId) == null)
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(ClaimTag, entityId, false);
        }

        public const string CoordTag = "coord";
        public static string CreateCoordHyperlink(LargeHexTile hexTile)
        {
            var offset = hexTile.ToOffsetCoordinates();
            return CreateCoordHyperlink(offset.X, offset.Z);
        }
        public static string CreateCoordHyperlink(int x, int z) => CreateHyperlink(CoordTag, $"{z},{x}");
        public static bool CopyCoordHyperlink(LargeHexTile hexTile, bool validate = true)
        {
            if (validate && hexTile.Dimension != Dimensions.OVERWORLD)
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }
            var offset = hexTile.ToOffsetCoordinates();
            return CopyCoordHyperlink(offset.X, offset.Z, validate);
        }
        public static bool CopyCoordHyperlink(int x, int z, bool validate = true) => CopyHyperlink(CoordTag, $"{z},{x}", validate);

        public const string QuestTag = "quest";
        public static string CreateQuestHyperlink(int id) => CreateHyperlink(QuestTag, id);
        public static bool CopyQuestHyperlink(int id, bool validate = true)
        {
            if (validate && !QuestChainDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(QuestTag, id, false);
        }

        public const string AbilityCustomTag = "ability";
        public static string CreateAbilityCustomHyperlink(int id) => CreateHyperlink(AbilityCustomTag, id);
        public static bool CopyAbilityCustomHyperlink(int id, bool validate = true)
        {
            if (validate && !AbilityCustomDesc.TryGet(id, out _))
            {
                ShowInvalidHyperlinkNotification();
                return false;
            }

            return CopyHyperlink(AbilityCustomTag, id, false);
        }

        public static bool CopyHyperlink(string hyperlink, bool validate = true)
        {
            const string regex = @"\((?<type>\w+)=(?<value>\d+(?:,\d+)?)\)";

            var match = Regex.Match(hyperlink, regex);

            string type, value;
            if (match.Success)
            {
                var groups = match.Groups;
                var typeGroup = groups["type"];
                var valueGroup = groups["value"];

                if (!typeGroup.Success || !valueGroup.Success)
                {
                    if (validate)
                    {
                        ShowInvalidHyperlinkNotification();
                    }

                    return false;
                }

                type = typeGroup.Value;
                value = valueGroup.Value;
            }
            else
            {
                if (validate)
                {
                    ShowInvalidHyperlinkNotification();
                }

                return false;
            }

            return CopyHyperlink(type, value, validate);
        }

        public static bool CopyHyperlink(string type, object value, bool validate = true) => CopyHyperlink(type, value.ToString(), validate);
        public static bool CopyHyperlink(string type, string value, bool validate = true)
        {
            bool valid;
            if (validate)
            {
                if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(value))
                {
                    valid = false;
                }
                else
                {
                    switch (type)
                    {
                        case "item":
                            valid = int.TryParse(value, out var itemId) && ItemDesc.TryGet(itemId, out _);
                            break;
                        case "cargo":
                            valid = int.TryParse(value, out var cargoId) && CargoDesc.TryGet(cargoId, out _);
                            break;
                        case "res":
                            valid = int.TryParse(value, out var resourceId) && ResourceDesc.TryGet(resourceId, out _);
                            break;
                        case "build":
                            valid = int.TryParse(value, out var buildingId) && BuildingDesc.TryGet(buildingId, out _);
                            break;
                        case "mob":
                            valid = int.TryParse(value, out var enemyId) && EnemyDesc.TryGet((EnemyType)enemyId, out _);
                            break;
                        case "know":
                            valid = int.TryParse(value, out var knowledgeId) && KnowledgeScrollDesc.TryGet(knowledgeId, out _);
                            break;
                        case "skill":
                        case "prof":
                            valid = int.TryParse(value, out var skillId) && SkillDesc.TryGet(skillId, out _);
                            break;
                        case "ach":
                            valid = int.TryParse(value, out var achievementId) && AchievementDesc.TryGet(achievementId, out _);
                            break;
                        case "claim":
                            valid = ulong.TryParse(value, out var claimEntityId) && SpacetimeService.conn.Db.ClaimState.EntityId.Find(claimEntityId) != null;
                            break;
                        case "coord":
                            var parts = value.Split(',');
                            valid = parts.Length == 2 && int.TryParse(parts[0], out var z) && int.TryParse(parts[1], out var x) && Dimensions.IsInBounds(DimensionDescriptionState.Get(Dimensions.OVERWORLD), LargeHexTile.FromOffsetCoordinates(x, z, Dimensions.OVERWORLD));
                            break;
                        case "ability":
                            valid = int.TryParse(value, out var abilityCustomId) && AbilityCustomDesc.TryGet(abilityCustomId, out _);
                            break;
                        default:
                            valid = false;
                            break;
                    }
                }
            }
            else
            {
                valid = true;
            }

            if (valid)
            {
                UIState.ShowBannerNotification("Hyperlink Copied", NotificationSeverity.Info);
                GUIUtility.systemCopyBuffer = $"({type}={value})";
            }
            else
            {
                ShowInvalidHyperlinkNotification();
            }

            return valid;
        }

        private static void ShowInvalidHyperlinkNotification() => UIState.ShowBannerNotification("Invalid Hyperlink", NotificationSeverity.ActionDenied);

        private static bool TryGetEntityAtCoordinates(LargeHexTile hexTile, out ulong entityId, out object entity)
        {
            if (LocationState.TryGetEntitiesOnLargeTile(hexTile, out var entities))
            {
                BuildingState buildingState = null;
                BuildingDesc buildingAtLocation = null;
                ResourceState resourceState = null;
                ResourceDesc resourceAtLocation = null;
                foreach (var (id, _) in entities)
                {
                    if (ClaimState.TryGetByOwnerBuilding(id, out var claimState))
                    {
                        entityId = id;
                        entity = claimState;
                        return true;
                    }
                    if (BuildingState.TryGet(id, out var newBuildingState) && BuildingDesc.TryGet(newBuildingState.BuildingDescriptionId, out var newBuildingAtLocation) && newBuildingAtLocation.ShowInCompendium)
                    {
                        if (buildingState == null || newBuildingAtLocation.Footprint.Count > buildingAtLocation.Footprint.Count || newBuildingAtLocation.Level > buildingAtLocation.Level)
                        {
                            buildingState = newBuildingState;
                            buildingAtLocation = newBuildingAtLocation;
                        }
                    }
                    else if (ResourceState.TryGet(id, out var newResourceState) && ResourceDesc.TryGet(newResourceState.ResourceId, out var newResourceAtLocation) && newResourceAtLocation.CompendiumEntry)
                    {
                        if (resourceState == null || newResourceAtLocation.Tier > resourceAtLocation.Tier || newResourceAtLocation.Footprint.Count > resourceAtLocation.Footprint.Count)
                        {
                            resourceState = newResourceState;
                            resourceAtLocation = newResourceAtLocation;
                        }
                    }
                }

                if (buildingState != null)
                {
                    entityId = buildingState.EntityId;
                    entity = buildingState;
                    return true;
                }
                if (resourceState != null)
                {
                    entityId = resourceState.EntityId;
                    entity = resourceState;
                    return true;
                }
            }

            entityId = 0;
            entity = null;
            return false;
        }
    }
}