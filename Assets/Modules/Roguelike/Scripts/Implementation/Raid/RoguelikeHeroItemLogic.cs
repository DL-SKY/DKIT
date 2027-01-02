using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the hero does with things in a raid: potions, scrolls, holy water, things on the floor and chests. At home potions of experience are here too, scrolls and holy water are in <see cref="RoguelikeHomeItems"/>.
    /// It changes the profile, so only state-actions may call it, except for the checks.
    /// </summary>
    public sealed class RoguelikeHeroItemLogic
    {
        private const int PERCENT = 100;

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeBackpackLogic _backpackLogic;
        private readonly RoguelikeFloorLogic _floorLogic;
        private readonly RoguelikeLootFactory _lootFactory;
        private readonly RoguelikeLevelMapCache _maps;
        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeRewardLogic _rewardLogic;
        private readonly RoguelikeQuestLogic _questLogic;

        public RoguelikeHeroItemLogic(
            RoguelikeDefinitionsManager definitions,
            RoguelikeCharacterCalculator calculator,
            RoguelikeBackpackLogic backpackLogic,
            RoguelikeFloorLogic floorLogic,
            RoguelikeLootFactory lootFactory,
            RoguelikeLevelMapCache maps,
            RoguelikeStatusLogic statusLogic,
            RoguelikeRewardLogic rewardLogic,
            RoguelikeQuestLogic questLogic)
        {
            _definitions = definitions;
            _calculator = calculator;
            _backpackLogic = backpackLogic;
            _floorLogic = floorLogic;
            _lootFactory = lootFactory;
            _maps = maps;
            _statusLogic = statusLogic;
            _rewardLogic = rewardLogic;
            _questLogic = questLogic;
        }

        /// <summary>Null for an item without a definition.</summary>
        public RoguelikeItemDef FindDefinition(string itemId)
        {
            return itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef definition) ? definition : null;
        }

        /// <summary>False for everything but a potion, for a potion that is not for this character and for one that would do nothing now.</summary>
        public bool CanDrink(RoguelikeProfile profile, string itemUid)
        {
            RoguelikeCharacterState character = profile.FindCharacter(profile.Raid.CharacterId);
            RoguelikePotionDef potion = FindPotion(character?.FindItem(itemUid));
            if (potion == null || !FindDefinition(character.FindItem(itemUid).ItemId).IsFor(character.ClassId, character.RaceId))
                return false;

            bool isHurt = profile.Raid.Hero.Health < (_calculator.Calculate(character)?.MaxHealth ?? 0);
            return (potion.Heal != null && isHurt)
                || (potion.CooldownCut > 0 && profile.Raid.Cooldowns.Count > 0)
                || (potion.Status != null && !profile.Raid.Hero.Statuses.Exists(status => status.StatusId == potion.Status))
                || IsExperienceUseful(character, potion);
        }

        /// <summary>At home a potion is drunk only for its experience, and not at the last level.</summary>
        /// <param name="character">Not in a raid.</param>
        public bool CanDrinkAtHome(RoguelikeCharacterState character, string itemUid)
        {
            RoguelikeItemState item = character?.FindItem(itemUid);
            RoguelikePotionDef potion = FindPotion(item);
            return potion != null
                && FindDefinition(item.ItemId).IsFor(character.ClassId, character.RaceId)
                && IsExperienceUseful(character, potion);
        }

        /// <summary>It takes no turn, so new levels come at once.</summary>
        public void DrinkAtHome(RoguelikeCharacterState character, string itemUid, RoguelikeRandom random)
        {
            RoguelikeItemState item = character.FindItem(itemUid);
            RoguelikePotionDef potion = FindPotion(item);
            RemoveOne(character, item);
            RoguelikeRewardLogic.AddExperience(character, potion.Experience);
            _rewardLogic.TryLevelUp(null, character, random);
        }

        public void Drink(RoguelikeTurnContext context, string itemUid)
        {
            RoguelikeItemState item = context.Character.FindItem(itemUid);
            RoguelikePotionDef potion = FindPotion(item);
            RemoveOne(context.Character, item);
            if (RoguelikeDamage.TryParse(potion.Heal, out RoguelikeDamage heal, out _))
                context.HealHero(heal.Roll(context.Random), context.Stats.MaxHealth);

            if (potion.Status != null)
                _statusLogic.ApplyToHero(context, potion.Status);

            // A new level comes at the end of the turn, as after a fight.
            if (potion.Experience > 0)
            {
                RoguelikeRewardLogic.AddExperience(context.Character, potion.Experience);
                context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.ExperienceGained, 0, potion.Experience));
            }

            if (potion.CooldownCut <= 0 || context.Raid.Cooldowns.Count == 0)
                return;

            foreach (string skillId in context.Raid.Cooldowns.Keys.ToList())
            {
                int left = context.Raid.Cooldowns[skillId] * (PERCENT - potion.CooldownCut) / PERCENT;
                if (left > 0)
                    context.Raid.Cooldowns[skillId] = left;
                else
                    context.Raid.Cooldowns.Remove(skillId);
            }

            context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.CooldownsCut, 0));
        }

        /// <summary>The item is in the backpack or worn, it has unknown properties and there is a scroll to read.</summary>
        public bool CanIdentify(RoguelikeProfile profile, string itemUid, string sourceUid = null)
        {
            RoguelikeCharacterState character = profile.FindCharacter(profile.Raid.CharacterId);
            return character != null
                && RoguelikeItemUse.Fits(RoguelikeActivationKind.Identify, character.FindItem(itemUid), _definitions)
                && FindSource(character, RoguelikeActivationKind.Identify, sourceUid) != null;
        }

        /// <summary>Spends one scroll. Everything about the item becomes known.</summary>
        public void Identify(RoguelikeTurnContext context, string itemUid, string sourceUid = null)
        {
            RemoveOne(context.Character, FindSource(context.Character, RoguelikeActivationKind.Identify, sourceUid));
            RoguelikeItemUse.Apply(RoguelikeActivationKind.Identify, context.Character.FindItem(itemUid), _definitions);
        }

        /// <summary>
        /// The item is in the backpack or worn, its curse is known and there is holy water.
        /// A hidden curse is not enough: the list of targets would give it away.
        /// </summary>
        public bool CanRemoveCurse(RoguelikeProfile profile, string itemUid, string sourceUid = null)
        {
            RoguelikeCharacterState character = profile.FindCharacter(profile.Raid.CharacterId);
            return character != null
                && RoguelikeItemUse.Fits(RoguelikeActivationKind.RemoveCurse, character.FindItem(itemUid), _definitions)
                && FindSource(character, RoguelikeActivationKind.RemoveCurse, sourceUid) != null;
        }

        /// <summary>Spends one holy water. Other properties of the item stay, known or not.</summary>
        public void RemoveCurse(RoguelikeTurnContext context, string itemUid, string sourceUid = null)
        {
            RemoveOne(context.Character, FindSource(context.Character, RoguelikeActivationKind.RemoveCurse, sourceUid));
            RoguelikeItemUse.Apply(RoguelikeActivationKind.RemoveCurse, context.Character.FindItem(itemUid), _definitions);
        }

        /// <summary>The chosen stack is a scroll of return that this character may read.</summary>
        public bool CanReturn(RoguelikeProfile profile, string itemUid)
        {
            RoguelikeCharacterState character = profile.FindCharacter(profile.Raid.CharacterId);
            RoguelikeItemState item = character?.FindItem(itemUid);
            RoguelikeItemDef definition = FindDefinition(item?.ItemId);
            return item != null
                && definition?.Activation?.Kind == RoguelikeActivationKind.Return
                && definition.IsFor(character.ClassId, character.RaceId);
        }

        /// <summary>Spends one scroll. Going home happens after the enemies answer, if the hero is still alive.</summary>
        public void ReturnHome(RoguelikeTurnContext context, string itemUid)
        {
            RemoveOne(context.Character, context.Character.FindItem(itemUid));
        }

        /// <summary>A worn item must be taken off first.</summary>
        public bool CanThrow(RoguelikeProfile profile, string itemUid)
        {
            RoguelikeCharacterState character = profile.FindCharacter(profile.Raid.CharacterId);
            return character?.FindItem(itemUid) != null && !character.IsEquipped(itemUid);
        }

        /// <summary>
        /// Throws a whole stack out of the backpack. Then the hero takes the thing under the feet, if it was waiting for a place.
        /// False when the level has no free cell: nothing changes.
        /// </summary>
        public bool TryThrow(RoguelikeProfile profile, string itemUid)
        {
            RoguelikeRaidState raid = profile.Raid;
            RoguelikeCharacterState character = profile.FindCharacter(raid.CharacterId);
            RoguelikeItemState item = character.FindItem(itemUid);
            if (!_floorLogic.TryPut(raid, _maps.Get(raid.Level), raid.Hero.Cell.ToVector(), item, out _, raid.Hero.Facing))
                return false;

            character.Items.Remove(item);
            TakeUnderFeet(raid, character);
            _questLogic.TryCompleteFind(raid, character);
            return true;
        }

        /// <summary>The end of a turn: the hero takes the thing from the own cell and opens the chest.</summary>
        /// <param name="hasMoved">The hero has come to the cell in this turn.</param>
        /// <returns>Content of the chest. Null when there is nothing to show.</returns>
        public List<RoguelikeChestItem> CollectFromCell(RoguelikeTurnContext context, bool hasMoved)
        {
            RoguelikeFloorItemState floorItem = context.Raid.FindItemAt(context.HeroCell);
            if (floorItem != null)
            {
                bool hasUnknown = RoguelikeItemProperties.HasUnknown(floorItem.Item, _definitions);
                int count = TakeUnderFeet(context.Raid, context.Character);
                if (count > 0)
                    AddEvent(context, RoguelikeTurnEventKind.ItemTaken, context.HeroCell, floorItem.Item.ItemId, count, hasUnknown);

                _questLogic.TryCompleteFind(context.Raid, context.Character);

                if (hasMoved && context.Raid.FloorItems.Contains(floorItem))
                    AddEvent(context, RoguelikeTurnEventKind.ItemLeft, context.HeroCell, floorItem.Item.ItemId, floorItem.Item.Count, hasUnknown);
            }

            RoguelikeChestState chest = hasMoved ? context.Raid.FindChestAt(context.HeroCell) : null;
            return chest == null || (chest.IsOpen && chest.Items.Count == 0) ? null : OpenChest(context, chest);
        }

        /// <summary>Things of a dead enemy, from its cell and farther.</summary>
        public void DropLoot(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            foreach (RoguelikeItemState item in _lootFactory.RollDrop(
                context.Raid, _definitions.Enemies[enemy.EnemyId], context.Stats.Stats.Luck, context.Random))
                TryDrop(context, enemy.Cell.ToVector(), item);
        }

        /// <summary>Some of the spent ammo stays near the target. Every piece has its own chance.</summary>
        public void LeaveAmmo(RoguelikeTurnContext context, string itemId, int spentCount, Vector2Int cell)
        {
            int chance = FindDefinition(itemId).AmmoLeftChance;
            if (chance == 0)
                return;

            chance += context.Stats.AmmoLeftBonus;
            int leftCount = 0;
            for (int i = 0; i < spentCount; i++)
            {
                if (context.Random.Next(PERCENT) < chance)
                    leftCount++;
            }

            if (leftCount > 0)
                TryDrop(context, cell, new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = leftCount });
        }

        /// <summary>Takes pieces from one or several stacks. The character must have enough of them.</summary>
        public static void RemoveItems(RoguelikeCharacterState character, string itemId, int count)
        {
            for (int i = 0; i < count; i++)
                RemoveOne(character, character.Items.Find(item => item.ItemId == itemId));
        }

        public static void RemoveOne(RoguelikeCharacterState character, RoguelikeItemState item)
        {
            item.Count--;
            if (item.Count > 0)
                return;

            RoguelikeEquipmentRules.TakeOff(character, item.Uid);
            character.Items.Remove(item);
        }

        private List<RoguelikeChestItem> OpenChest(RoguelikeTurnContext context, RoguelikeChestState chest)
        {
            if (!chest.IsOpen)
            {
                chest.IsOpen = true;
                chest.Items = chest.IsReward
                    ? CopyReward(context.Raid.QuestReward)
                    : _lootFactory.RollChest(context.Raid, context.Stats.Stats.Luck, context.Random);
            }

            AddEvent(context, RoguelikeTurnEventKind.ChestOpened, context.HeroCell, null, 0);
            List<RoguelikeChestItem> result = new List<RoguelikeChestItem>();
            List<RoguelikeItemState> left = new List<RoguelikeItemState>();
            foreach (RoguelikeItemState item in chest.Items)
            {
                int count = item.Count;
                int taken = Take(context.Raid, context.Character, item);
                bool isLeft = item.Count > 0 && !TryDrop(context, context.HeroCell, item);
                if (isLeft)
                    left.Add(item);

                result.Add(new RoguelikeChestItem(
                    item.ItemId, count, taken, isLeft, RoguelikeItemProperties.HasUnknown(item, _definitions)));
            }

            chest.Items = left;
            return result;
        }

        private static List<RoguelikeItemState> CopyReward(List<RoguelikeItemState> reward)
        {
            List<RoguelikeItemState> result = new List<RoguelikeItemState>();
            if (reward == null)
                return result;

            foreach (RoguelikeItemState item in reward)
            {
                if (item != null)
                    result.Add(item.Copy(RoguelikeItemState.CreateUid(), item.Count));
            }

            return result;
        }

        private bool TryDrop(RoguelikeTurnContext context, Vector2Int origin, RoguelikeItemState item)
        {
            // The stack may join another one, so its size is remembered.
            int count = item.Count;
            if (!_floorLogic.TryPut(context.Raid, context.Map, origin, item, out Vector2Int cell))
                return false;

            AddEvent(context, RoguelikeTurnEventKind.ItemDropped, cell, item.ItemId, count);
            return true;
        }

        private int TakeUnderFeet(RoguelikeRaidState raid, RoguelikeCharacterState character)
        {
            RoguelikeFloorItemState floorItem = raid.FindItemAt(raid.Hero.Cell.ToVector());
            if (floorItem == null)
                return 0;

            int count = Take(raid, character, floorItem.Item);
            if (floorItem.Item.Count <= 0)
                raid.FloorItems.Remove(floorItem);

            return count;
        }

        // Gold needs no place.
        private int Take(RoguelikeRaidState raid, RoguelikeCharacterState character, RoguelikeItemState item)
        {
            if (item.ItemId == null || !_definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition) || definition.Type != RoguelikeItemType.Gold)
                return _backpackLogic.Take(character, item);

            int count = item.Count;
            raid.Gold += count;
            item.Count = 0;
            return count;
        }

        private bool IsExperienceUseful(RoguelikeCharacterState character, RoguelikePotionDef potion)
        {
            return potion.Experience > 0 && _rewardLogic.GetNextExperience(character).HasValue;
        }

        private RoguelikePotionDef FindPotion(RoguelikeItemState item)
        {
            return item?.ItemId != null && _definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition) ? definition.Potion : null;
        }

        // The first one in the backpack. Null when there is none for this character.
        // The player has chosen the stack. Without a choice any suitable one will do.
        private RoguelikeItemState FindSource(RoguelikeCharacterState character, RoguelikeActivationKind kind, string sourceUid)
        {
            return character.Items.Find(item =>
            {
                RoguelikeItemDef definition = FindDefinition(item.ItemId);
                return (sourceUid == null || item.Uid == sourceUid)
                    && definition?.Activation?.Kind == kind
                    && definition.IsFor(character.ClassId, character.RaceId);
            });
        }

        private static void AddEvent(
            RoguelikeTurnContext context, RoguelikeTurnEventKind kind, Vector2Int cell, string itemId, int count, bool hasUnknown = false)
        {
            context.Events.Add(new RoguelikeTurnEvent(kind, 0, cell: cell, itemId: itemId, count: count, hasUnknown: hasUnknown));
        }
    }
}
