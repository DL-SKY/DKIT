using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Creates a first level character with the starting items of its class. The profile is not changed.
    /// </summary>
    public sealed class RoguelikeCharacterFactory
    {
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeCharacterFactory(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Null when a definition is missing.</summary>
        public RoguelikeCharacterState Create(string classId, string raceId)
        {
            if (!_definitions.Classes.TryGetValue(classId, out RoguelikeClassDef characterClass)
                || !_definitions.Races.TryGetValue(raceId, out RoguelikeRaceDef race))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Class '{classId}' or race '{raceId}' was not found.");
                return null;
            }

            RoguelikeCharacterState character = new RoguelikeCharacterState
            {
                Id = RoguelikeItemState.CreateUid(),
                ClassId = classId,
                RaceId = raceId,
            };

            foreach (RoguelikeStartingItemDef startingItem in characterClass.StartingItems)
            {
                if (!_definitions.Items.TryGetValue(startingItem.Id, out RoguelikeItemDef item))
                {
                    UnityEngine.Debug.LogError($"[Roguelike] Starting item '{startingItem.Id}' of '{classId}' was not found.");
                    return null;
                }

                AddItem(character, race, item, startingItem.Count);
            }

            return character;
        }

        // Without free slots, or when it is not for this character, the item stays in the backpack.
        private static void AddItem(RoguelikeCharacterState character, RoguelikeRaceDef race, RoguelikeItemDef item, int count)
        {
            RoguelikeItemState state = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = item.Id, Count = count };
            character.Items.Add(state);

            List<string> slotIds = item.IsFor(character.ClassId, character.RaceId) ? race.FindFreeSlots(item, character.Equipment.Keys) : null;
            if (slotIds == null)
                return;

            foreach (string slotId in slotIds)
                character.Equipment[slotId] = state.Uid;
        }
    }
}
