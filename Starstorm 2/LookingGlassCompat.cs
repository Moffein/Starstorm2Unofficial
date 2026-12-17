using LookingGlass.ItemStatsNameSpace;
using RoR2;
using Starstorm2Unofficial.Cores.Equipment;
using Starstorm2Unofficial.Cores.Items;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using StatType = LookingGlass.ItemStatsNameSpace.ItemStatsDef.ValueType;
using Units = LookingGlass.ItemStatsNameSpace.ItemStatsDef.MeasurementUnits;

namespace Starstorm2Unofficial
{
    /// <summary>
    /// Adds the stat lines LookingGlass shows under item descriptions.
    /// Every method touching LookingGlass types is NoInlining so nothing loads unless LookingGlass is installed.
    /// The numbers mirror the hardcoded values in each item's hooks, so update both together.
    /// </summary>
    internal static class LookingGlassCompat
    {
        public const string GUID = "droppod.lookingglass";
        public static bool IsLookingGlassInstalled => BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(GUID);
        public static bool enabled = true;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Init()
        {
            ItemCatalog.availability.CallWhenAvailable(RegisterItemStats);
            EquipmentCatalog.availability.CallWhenAvailable(RegisterEquipmentStats);
        }

        private struct Line
        {
            public string description;
            public StatType valueType;
            public Units units;

            public Line(string description, StatType valueType, Units units)
            {
                this.description = description;
                this.valueType = valueType;
                this.units = units;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static ItemStatsDef Create(Line[] lines)
        {
            var def = new ItemStatsDef();
            foreach (var line in lines)
            {
                def.descriptions.Add(line.description);
                def.valueTypes.Add(line.valueType);
                def.measurementUnits.Add(line.units);
            }
            return def;
        }

        /// <summary>Stats that only depend on the stack count.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddItem(SS2Item item, Func<int, List<float>> values, params Line[] lines)
        {
            var def = Create(lines);
            def.calculateValuesFlat = values;
            Register(item, def);
        }

        /// <summary>Stats with a chance that LookingGlass should adjust for luck.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddChanceItem(SS2Item item, Func<float, int, List<float>> values, params Line[] lines)
        {
            var def = Create(lines);
            def.hasChance = true;
            def.calculateValuesNew = (luck, stackCount, procChance) => values(luck, stackCount);
            Register(item, def);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddEquipment(SS2Equipment equipment, Func<List<float>> values, params Line[] lines)
        {
            // Disabled equipment never runs Init, so equipDef stays null.
            if (equipment == null || !equipment.equipDef || equipment.equipDef.equipmentIndex == EquipmentIndex.None)
                return;
            var def = Create(lines);
            def.calculateValuesFlat = count => values();
            ItemDefinitions.allEquipmentDefinitions[(int)equipment.equipDef.equipmentIndex] = def;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Register(SS2Item item, ItemStatsDef def)
        {
            // Disabled items are constructed but never run Init, so itemDef stays null.
            if (item == null || !item.itemDef || item.itemDef.itemIndex == ItemIndex.None)
                return;
            ItemDefinitions.allItemDefinitions[(int)item.itemDef.itemIndex] = def;
        }

        private static float Stack(float initial, float additional, int count) => initial + additional * (count - 1);

        /// <summary>Same rerolling Util.CheckRoll does for luck (LookingGlass's own helper is internal). chance is 0..1.</summary>
        private static float ChanceWithLuck(float chance, float luck)
        {
            chance = Math.Min(chance, 1f);
            int rolls = (int)Math.Ceiling(luck);
            if (rolls > 0)
                return 1f - (float)Math.Pow(1f - chance, rolls + 1);
            if (rolls < 0)
                return (float)Math.Pow(chance, -rolls + 1);
            return chance;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterItemStats()
        {
            try
            {
                AddItem(Fork.instance, count => new List<float> { 0.05f * count },
                    new Line("Damage: ", StatType.Damage, Units.Percentage));

                AddChanceItem(MoltenCoin.instance, (luck, count) => new List<float>
                    {
                        ChanceWithLuck(0.06f, luck),
                        3.2f * count,
                    },
                    new Line("Ignite Chance: ", StatType.Damage, Units.Percentage),
                    new Line("Burn Damage: ", StatType.Damage, Units.Percentage));

                // One 100% base damage/s DoT stack per item.
                AddItem(DetritiveTrematode.instance, count => new List<float> { 1f * count },
                    new Line("Infestation Damage: ", StatType.Damage, Units.Percentage));

                AddItem(Diary.instance, count => new List<float> { 0.1f * count, 3f * count },
                    new Line("Movement Speed: ", StatType.Utility, Units.Percentage),
                    new Line("Armor: ", StatType.Armor, Units.Number));

                AddItem(CoffeeBag.instance, count => new List<float> { 0.07f * count, 0.075f * count },
                    new Line("Movement Speed: ", StatType.Utility, Units.Percentage),
                    new Line("Attack Speed: ", StatType.Damage, Units.Percentage));

                AddItem(DormantFungus.instance, count => new List<float> { 0.006f + 0.006f * count },
                    new Line("Healing per Second: ", StatType.Healing, Units.PercentHealth));

                // Charge decays over 2 + 2 * stack seconds.
                AddItem(WatchMetronome.instance, count => new List<float> { 2f + 2f * count },
                    new Line("Decay Time: ", StatType.Utility, Units.Seconds));

                AddChanceItem(StrangeCan.instance, (luck, count) => new List<float> { ChanceWithLuck((3.5f + 5f * count) * .01f, luck) },
                    new Line("Intoxicate Chance: ", StatType.Damage, Units.Percentage));

                AddItem(DroidHead.instance, count => new List<float> { 0.5f + 0.5f * count },
                    new Line("Drone Damage Bonus: ", StatType.Damage, Units.Percentage));

                AddItem(GreenChocolate.instance, count => new List<float> { 0.5f * count },
                    new Line("Max Damage Bonus: ", StatType.Damage, Units.Percentage));

                AddItem(ErraticGadget.instance, count => new List<float> { 0.5f * count },
                    new Line("Extra Hit Damage: ", StatType.Damage, Units.Percentage));

                AddItem(NkotasHeritage.instance, count => new List<float> { count - 1 },
                    new Line("Tier Rerolls: ", StatType.Utility, Units.Number));

                AddItem(RelicOfMass.instance, count => new List<float> { 1f * count, 8f * count },
                    new Line("Max Health: ", StatType.Healing, Units.Percentage),
                    new Line("Acceleration Divisor: ", StatType.Death, Units.Number));
            }
            catch (Exception e)
            {
                LogCore.LogError("Failed to register LookingGlass item stats: " + e);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterEquipmentStats()
        {
            try
            {
                AddEquipment(CloakingHeadband.instance, () => new List<float> { 10f },
                    new Line("Duration: ", StatType.Utility, Units.Seconds));

                AddEquipment(GreaterWarbanner.instance, () => new List<float> { 25f, 0.25f, 0.025f, 0.5f },
                    new Line("Radius: ", StatType.Utility, Units.Meters),
                    new Line("Crit Chance: ", StatType.Damage, Units.Percentage),
                    new Line("Healing per Second: ", StatType.Healing, Units.PercentHealth),
                    new Line("Cooldown Reduction per Second: ", StatType.Utility, Units.Seconds));
            }
            catch (Exception e)
            {
                LogCore.LogError("Failed to register LookingGlass equipment stats: " + e);
            }
        }
    }
}
