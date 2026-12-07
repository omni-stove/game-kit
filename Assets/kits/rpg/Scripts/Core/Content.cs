using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Rpg.Core
{
    // 別々の JSON から読んだ内容を 1 つにまとめ、ファイルをまたぐ参照を遊び始める前に確かめる。
    // 誤りは項目の場所を付けた ContentReferenceProblem で断り、戦闘やメニューを開いてから知らない Id で止まるのを避ける。
    public sealed class Content
    {
        public Content(
            StatSheetSpec stats,
            LevelCurveSpec levelCurve,
            IReadOnlyList<MemberSpec> members,
            IReadOnlyList<EnemySpec> enemies,
            IReadOnlyList<SkillSpec> skills,
            IReadOnlyList<RpgItemSpec> items,
            GearCatalog gear,
            IReadOnlyList<MapSpec> maps,
            IReadOnlyList<TroopSpec> troops,
            RulesSpec rules)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            LevelCurve = levelCurve ?? throw new ArgumentNullException(nameof(levelCurve));
            Members = Unique(members, m => m.Id, nameof(members));
            Enemies = Unique(enemies, e => e.Id, nameof(enemies));
            Skills = Unique(skills, s => s.Id, nameof(skills));
            Items = Unique(items, i => i.Id, nameof(items));
            Gear = gear ?? throw new ArgumentNullException(nameof(gear));
            Maps = Unique(maps, m => m.Id, nameof(maps));
            Troops = Unique(troops, t => t.Id, nameof(troops));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));

            CheckLevelCurve();
            CheckGear();
            CheckMembers();
            CheckEnemies();
            CheckTroops();
            CheckMaps();
            CheckRules();
            CheckBattle();

            ItemCatalog = BuildItemCatalog();
            GearSpec = BuildGearSpec();
            CheckDrops();
            BattleSpec = BuildBattleSpec();
        }

        public static Content Default { get; } = new Content(
            DefaultStats.Spec,
            LevelCurveSpec.Default,
            null,
            null,
            null,
            null,
            GearCatalog.Empty,
            null,
            null,
            RulesSpec.Default);

        public StatSheetSpec Stats { get; }

        public LevelCurveSpec LevelCurve { get; }

        public IReadOnlyList<MemberSpec> Members { get; }

        public IReadOnlyList<EnemySpec> Enemies { get; }

        public IReadOnlyList<SkillSpec> Skills { get; }

        public IReadOnlyList<RpgItemSpec> Items { get; }

        public GearCatalog Gear { get; }

        public IReadOnlyList<MapSpec> Maps { get; }

        public IReadOnlyList<TroopSpec> Troops { get; }

        public RulesSpec Rules { get; }

        public ItemCatalog ItemCatalog { get; }

        public GearSpec GearSpec { get; }

        // skills・items の battle、enemies の行動・落とし物・属性、members の属性、rules の battle から組んだ戦闘の決まり。
        public BattleSpec BattleSpec { get; }

        public MemberSpec FindMember(string id) => SpecLists.FindById(Members, m => m.Id, id);

        public EnemySpec FindEnemy(string id) => SpecLists.FindById(Enemies, e => e.Id, id);

        public SkillSpec FindSkill(string id) => SpecLists.FindById(Skills, s => s.Id, id);

        public RpgItemSpec FindItem(string id) => SpecLists.FindById(Items, i => i.Id, id);

        public RpgGearSpec FindGear(string id) => Gear.FindItem(id);

        public MapSpec FindMap(string id) => SpecLists.FindById(Maps, m => m.Id, id);

        public TroopSpec FindTroop(string id) => SpecLists.FindById(Troops, t => t.Id, id);

        private static System.Collections.ObjectModel.ReadOnlyCollection<T> Unique<T>(IReadOnlyList<T> list, Func<T, string> idOf, string paramName)
            where T : class
        {
            return Array.AsReadOnly(SpecLists.UniqueById(list ?? Array.Empty<T>(), idOf, paramName));
        }

        private static string At(string arrayName, int index)
        {
            return arrayName + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }

        private static ContentReferenceProblem Problem(ContentFile file, string item, string problem)
        {
            return new ContentReferenceProblem(ContentFiles.NameOf(file), item, problem);
        }

        // 知らないステータスの伸びは誰にも効かないまま読まれるので、書き誤りとして断る。
        private void CheckLevelCurve()
        {
            for (var i = 0; i < LevelCurve.Growth.Count; i++)
            {
                CheckStat(ContentFile.LevelCurve, At(LevelCurveJson.GrowthItem, i), LevelCurve.Growth[i].StatId);
            }
        }

        private void CheckGear()
        {
            for (var i = 0; i < Gear.Items.Count; i++)
            {
                var item = Gear.Items[i];
                var at = At(RpgGearJson.ItemsItem, i);
                if (!AnySlotAccepts(item.Kind))
                {
                    throw Problem(
                        ContentFile.Gear, at + "." + RpgGearJson.KindItem, "is the kind '" + item.Kind + "', which no slot accepts");
                }

                // 道具と装備は 1 つの所持品に入るので、Id が重なるとどちらを持っているのか分からなくなる。
                if (FindItem(item.Id) != null)
                {
                    throw Problem(
                        ContentFile.Gear, at + "." + ContentJsonParts.IdItem, "uses the id '" + item.Id + "', which an item in the items also uses");
                }

                for (var j = 0; j < item.Modifiers.Count; j++)
                {
                    CheckStat(ContentFile.Gear, At(at + "." + RpgGearJson.ModifiersItem, j), item.Modifiers[j].StatId);
                }
            }

            if (Items.Count + Gear.Items.Count > ItemCatalog.MaxItems)
            {
                throw Problem(
                    ContentFile.Gear,
                    RpgGearJson.ItemsItem,
                    "brings the items and gear items to " + (Items.Count + Gear.Items.Count) + ", above the limit of " + ItemCatalog.MaxItems);
            }
        }

        private void CheckMembers()
        {
            for (var i = 0; i < Members.Count; i++)
            {
                var member = Members[i];
                var at = At(MemberJson.MembersItem, i);
                if (member.Level > LevelCurve.MaxLevel)
                {
                    throw Problem(
                        ContentFile.Members, at + "." + MemberJson.LevelItem, "is " + member.Level + ", above the max level " + LevelCurve.MaxLevel + " of the level curve");
                }

                for (var j = 0; j < member.Stats.Count; j++)
                {
                    CheckStat(ContentFile.Members, At(at + "." + MemberJson.StatsItem, j), member.Stats[j].StatId);
                }

                for (var j = 0; j < member.SkillIds.Count; j++)
                {
                    CheckSkill(ContentFile.Members, At(at + "." + MemberJson.SkillIdsItem, j), member.SkillIds[j]);
                }

                for (var j = 0; j < member.Equipment.Count; j++)
                {
                    var entry = member.Equipment[j];
                    var item = At(at + "." + MemberJson.EquipmentItem, j);
                    var slot = Gear.FindSlot(entry.SlotId);
                    if (slot == null)
                    {
                        throw Problem(
                            ContentFile.Members, item + "." + ContentJsonParts.SlotIdItem, "uses the slot '" + entry.SlotId + "', which is not in the gear slots");
                    }

                    var gear = Gear.FindItem(entry.ItemId);
                    if (gear == null)
                    {
                        throw Problem(
                            ContentFile.Members, item + "." + ContentJsonParts.ItemIdItem, "uses the gear item '" + entry.ItemId + "', which is not in the gear items");
                    }

                    if (!slot.Accepts(gear.Kind))
                    {
                        throw Problem(
                            ContentFile.Members,
                            item + "." + ContentJsonParts.ItemIdItem,
                            "puts the gear item '" + gear.Id + "' of the kind '" + gear.Kind + "' in the slot '" + slot.Id + "', which does not accept it");
                    }
                }
            }
        }

        private void CheckEnemies()
        {
            for (var i = 0; i < Enemies.Count; i++)
            {
                var enemy = Enemies[i];
                var at = At(EnemyJson.EnemiesItem, i);
                for (var j = 0; j < enemy.Stats.Count; j++)
                {
                    CheckStat(ContentFile.Enemies, At(at + "." + EnemyJson.StatsItem, j), enemy.Stats[j].StatId);
                }

                for (var j = 0; j < enemy.SkillIds.Count; j++)
                {
                    CheckSkill(ContentFile.Enemies, At(at + "." + EnemyJson.SkillIdsItem, j), enemy.SkillIds[j]);
                }
            }
        }

        private void CheckTroops()
        {
            for (var i = 0; i < Troops.Count; i++)
            {
                var troop = Troops[i];
                for (var j = 0; j < troop.EnemyIds.Count; j++)
                {
                    if (FindEnemy(troop.EnemyIds[j]) == null)
                    {
                        throw Problem(
                            ContentFile.Troops,
                            At(At(TroopJson.TroopsItem, i) + "." + TroopJson.EnemyIdsItem, j),
                            "uses the enemy '" + troop.EnemyIds[j] + "', which is not in the enemies");
                    }
                }
            }
        }

        private void CheckMaps()
        {
            for (var i = 0; i < Maps.Count; i++)
            {
                var map = Maps[i];
                for (var j = 0; j < map.TroopIds.Count; j++)
                {
                    if (FindTroop(map.TroopIds[j]) == null)
                    {
                        throw Problem(
                            ContentFile.Maps,
                            At(At(MapJson.MapsItem, i) + "." + MapJson.TroopIdsItem, j),
                            "uses the troop '" + map.TroopIds[j] + "', which is not in the troops");
                    }
                }
            }
        }

        private void CheckRules()
        {
            CheckStat(ContentFile.Rules, RulesJson.HpStatIdItem, Rules.HpStatId, string.Empty);
            CheckStat(ContentFile.Rules, RulesJson.MpStatIdItem, Rules.MpStatId, string.Empty);

            var start = Rules.Start;
            var at = RulesJson.StartItem + ".";
            if (start.MapId.Length > 0 && FindMap(start.MapId) == null)
            {
                throw Problem(
                    ContentFile.Rules, at + RulesJson.MapIdItem, "uses the map '" + start.MapId + "', which is not in the maps");
            }

            for (var j = 0; j < start.Members.Count; j++)
            {
                if (FindMember(start.Members[j]) == null)
                {
                    throw Problem(
                        ContentFile.Rules, At(at + RulesJson.MembersItem, j), "uses the member '" + start.Members[j] + "', which is not in the members");
                }
            }

            for (var j = 0; j < start.Items.Count; j++)
            {
                var itemId = start.Items[j].ItemId;
                if (FindItem(itemId) == null && FindGear(itemId) == null)
                {
                    throw Problem(
                        ContentFile.Rules,
                        At(at + RulesJson.ItemsItem, j) + "." + ContentJsonParts.ItemIdItem,
                        "uses the item '" + itemId + "', which is in neither the items nor the gear items");
                }
            }
        }

        // BattleSpec を組むときに断られると、どのファイルのどの項目かが分からないので、ここで項目の場所を付けて断る。
        // 式と行動順のステータスは戦わない内容では使わないので、ここでは見ずに戦闘を始めるときの BattleSpec.Check に任せる。
        private void CheckBattle()
        {
            CheckEffect(ContentFile.Rules, BattleJson.BattleItem + "." + BattleJson.AttackItem, Rules.Battle.Attack);

            for (var i = 0; i < Skills.Count; i++)
            {
                CheckEffect(ContentFile.Skills, At(SkillJson.SkillsItem, i) + "." + BattleJson.BattleItem, Skills[i].Battle);
            }

            for (var i = 0; i < Items.Count; i++)
            {
                CheckEffect(ContentFile.Items, At(RpgItemJson.ItemsItem, i) + "." + BattleJson.BattleItem, Items[i].Battle);
            }

            for (var i = 0; i < Enemies.Count; i++)
            {
                var actions = Enemies[i].Actions;
                for (var j = 0; j < actions.Count; j++)
                {
                    var skillId = actions[j].SkillId;
                    if (actions[j].Command == BattleCommand.Skill && FindSkill(skillId)?.Battle == null)
                    {
                        throw Problem(
                            ContentFile.Enemies,
                            At(At(EnemyJson.EnemiesItem, i) + "." + BattleJson.ActionsItem, j) + "." + BattleJson.SkillIdItem,
                            "uses the skill '" + skillId + "', which is not in the skills or has no battle effect");
                    }
                }
            }
        }

        private void CheckEffect(ContentFile file, string at, BattleEffectSpec effect)
        {
            if (effect == null)
            {
                return;
            }

            if (effect.StatId.Length > 0)
            {
                CheckStat(file, at + "." + BattleJson.StatIdItem, effect.StatId, string.Empty);
            }

            if (effect.StatusId.Length > 0 && Rules.Battle.FindStatus(effect.StatusId) == null)
            {
                throw Problem(file, at + "." + BattleJson.StatusIdItem, "uses the status '" + effect.StatusId + "', which is not in the battle statuses of the rules");
            }
        }

        private void CheckDrops()
        {
            for (var i = 0; i < Enemies.Count; i++)
            {
                var drops = Enemies[i].Drops;
                if (drops == null)
                {
                    continue;
                }

                for (var j = 0; j < drops.Entries.Count; j++)
                {
                    var itemId = drops.Entries[j].ItemId;
                    if (!ItemCatalog.TryFind(itemId, out _))
                    {
                        throw Problem(
                            ContentFile.Enemies,
                            At(At(EnemyJson.EnemiesItem, i) + "." + BattleJson.DropsItem + "." + BattleJson.EntriesItem, j) + "." + ContentJsonParts.ItemIdItem,
                            "uses the item '" + itemId + "', which is in neither the items nor the gear items");
                    }
                }
            }
        }

        private BattleSpec BuildBattleSpec()
        {
            var battle = Rules.Battle;
            var skills = new List<BattleUseSpec>();
            foreach (var skill in Skills)
            {
                if (skill.Battle != null)
                {
                    skills.Add(new BattleUseSpec(skill.Id, skill.Battle));
                }
            }

            var items = new List<BattleUseSpec>();
            foreach (var item in Items)
            {
                if (item.Battle != null)
                {
                    items.Add(new BattleUseSpec(item.Id, item.Battle));
                }
            }

            var enemies = new List<BattleEnemySpec>(Enemies.Count);
            foreach (var enemy in Enemies)
            {
                enemies.Add(new BattleEnemySpec(enemy.Id, enemy.Actions, enemy.Drops, enemy.ElementRates));
            }

            var members = new List<BattleMemberSpec>(Members.Count);
            foreach (var member in Members)
            {
                members.Add(new BattleMemberSpec(member.Id, member.ElementRates));
            }

            return new BattleSpec(battle.Formula, battle.EscapeChance, battle.TurnOrder, battle.Attack, battle.Statuses, skills, items, enemies, members);
        }

        private void CheckStat(ContentFile file, string at, string statId, string suffix = null)
        {
            if (Stats.Find(statId) == null)
            {
                var item = suffix ?? "." + ContentJsonParts.StatIdItem;
                throw Problem(file, at + item, "uses the stat '" + statId + "', which is not in the stats");
            }
        }

        private void CheckSkill(ContentFile file, string at, string skillId)
        {
            if (FindSkill(skillId) == null)
            {
                throw Problem(file, at, "uses the skill '" + skillId + "', which is not in the skills");
            }
        }

        private bool AnySlotAccepts(string kind)
        {
            foreach (var slot in Gear.Slots)
            {
                if (slot.Accepts(kind))
                {
                    return true;
                }
            }

            return false;
        }

        private ItemCatalog BuildItemCatalog()
        {
            var list = new List<ItemSpec>(Items.Count + Gear.Items.Count);
            foreach (var item in Items)
            {
                list.Add(item.ToItemSpec());
            }

            foreach (var gear in Gear.Items)
            {
                list.Add(gear.ToItemSpec());
            }

            return new ItemCatalog(list, InventoryRule.Default);
        }

        private GearSpec BuildGearSpec()
        {
            var items = new List<GearItemSpec>(Gear.Items.Count);
            foreach (var gear in Gear.Items)
            {
                items.Add(gear.Gear);
            }

            return new GearSpec(GearSpec.DefaultSourcePrefix, Gear.Slots, items);
        }
    }
}
