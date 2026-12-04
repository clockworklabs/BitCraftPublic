using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EquipmentSlot
    {
        public int ItemId => Item?.ItemId ?? 0;

        public static ReadOnlyCollection<EquipmentSlotType> AllEquipmentSlots = Enum.GetValues(typeof(EquipmentSlotType)).Cast<EquipmentSlotType>().Where(slot => slot != EquipmentSlotType.None).ToList().AsReadOnly();

        public static int GetSlotIndex(EquipmentSlotType slot) => AllEquipmentSlots.IndexOf(slot);

        public static EquipmentSlotType GetSlotType(int slotIndex) => slotIndex >= 0 && slotIndex < AllEquipmentSlots.Count ? AllEquipmentSlots[slotIndex] : EquipmentSlotType.None;

        public static EquipmentSlotType GetCharmEquipmentSlot(int skillId) => skillId switch
        {
            (int)SkillType.Forestry => EquipmentSlotType.ForestryCharm,
            (int)SkillType.Carpentry => EquipmentSlotType.CarpentryCharm,
            (int)SkillType.Masonry => EquipmentSlotType.MasonryCharm,
            (int)SkillType.Mining => EquipmentSlotType.MiningCharm,
            (int)SkillType.Smithing => EquipmentSlotType.SmithingCharm,
            (int)SkillType.Leatherworking => EquipmentSlotType.LeatherworkingCharm,
            (int)SkillType.Hunting => EquipmentSlotType.HuntingCharm,
            (int)SkillType.Tailoring => EquipmentSlotType.TailoringCharm,
            (int)SkillType.Farming => EquipmentSlotType.FarmingCharm,
            (int)SkillType.Fishing => EquipmentSlotType.FishingCharm,
            (int)SkillType.Foraging => EquipmentSlotType.ForagingCharm,
            (int)SkillType.Scholar => EquipmentSlotType.ScholarCharm,
            _ => EquipmentSlotType.None
        };

        public static EquipmentSlotType GetInstrumentEquipmentSlot(int skillId) => skillId switch
        {
            (int)SkillType.Forestry => EquipmentSlotType.ForestryInstrument,
            (int)SkillType.Carpentry => EquipmentSlotType.CarpentryInstrument,
            (int)SkillType.Masonry => EquipmentSlotType.MasonryInstrument,
            (int)SkillType.Mining => EquipmentSlotType.MiningInstrument,
            (int)SkillType.Smithing => EquipmentSlotType.SmithingInstrument,
            (int)SkillType.Leatherworking => EquipmentSlotType.LeatherworkingInstrument,
            (int)SkillType.Hunting => EquipmentSlotType.HuntingInstrument,
            (int)SkillType.Tailoring => EquipmentSlotType.TailoringInstrument,
            (int)SkillType.Farming => EquipmentSlotType.FarmingInstrument,
            (int)SkillType.Fishing => EquipmentSlotType.FishingInstrument,
            (int)SkillType.Foraging => EquipmentSlotType.ForagingInstrument,
            (int)SkillType.Scholar => EquipmentSlotType.ScholarInstrument,
            _ => EquipmentSlotType.None
        };
    }

    public static class EquipmentDescExtensions
    {
        public static string GetName(this EquipmentSlotType slot) => slot switch
        {
            EquipmentSlotType.MainHand => "Main Hand Equipment",
            EquipmentSlotType.OffHand => "Off Hand Equipment",
            EquipmentSlotType.HeadArtifact => "Heart",
            EquipmentSlotType.TorsoArtifact => "Torso Artifact",
            EquipmentSlotType.HandArtifact => "Jewelry",
            EquipmentSlotType.FeetArtifact => "Trinket",
            EquipmentSlotType.HeadClothing => "Head",
            EquipmentSlotType.TorsoClothing => "Torso",
            EquipmentSlotType.HandClothing => "Hands",
            EquipmentSlotType.BeltClothing => "Belt",
            EquipmentSlotType.LegClothing => "Legs",
            EquipmentSlotType.FeetClothing => "Feet",
            EquipmentSlotType.ForestryCharm => "Forestry Charm",
            EquipmentSlotType.ForestryInstrument => "Forestry Instrument",
            EquipmentSlotType.CarpentryCharm => "Carpentry Charm",
            EquipmentSlotType.CarpentryInstrument => "Carpentry Instrument",
            EquipmentSlotType.MasonryCharm => "Masonry Charm",
            EquipmentSlotType.MasonryInstrument => "Masonry Instrument",
            EquipmentSlotType.MiningCharm => "Mining Charm",
            EquipmentSlotType.MiningInstrument => "Mining Instrument",
            EquipmentSlotType.SmithingCharm => "Smithing Charm",
            EquipmentSlotType.SmithingInstrument => "Smithing Instrument",
            EquipmentSlotType.LeatherworkingCharm => "Leatherworking Charm",
            EquipmentSlotType.LeatherworkingInstrument => "Leatherworking Instrument",
            EquipmentSlotType.HuntingCharm => "Hunting Charm",
            EquipmentSlotType.HuntingInstrument => "Hunting Instrument",
            EquipmentSlotType.TailoringCharm => "Tailoring Charm",
            EquipmentSlotType.TailoringInstrument => "Tailoring Instrument",
            EquipmentSlotType.FarmingCharm => "Farming Charm",
            EquipmentSlotType.FarmingInstrument => "Farming Instrument",
            EquipmentSlotType.FishingCharm => "Fishing Charm",
            EquipmentSlotType.FishingInstrument => "Fishing Instrument",
            EquipmentSlotType.ForagingCharm => "Foraging Charm",
            EquipmentSlotType.ForagingInstrument => "Foraging Instrument",
            EquipmentSlotType.ScholarCharm => "Scholar Charm",
            EquipmentSlotType.ScholarInstrument => "Scholar Instrument",
            EquipmentSlotType.None => "None",
        };
    }
}