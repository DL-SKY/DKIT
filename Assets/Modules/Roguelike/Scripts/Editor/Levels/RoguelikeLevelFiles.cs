using System.Linq;
using Modules.Roguelike.Scripts.Editor.Definitions;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json.Linq;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    public sealed class RoguelikeLevelFiles : RoguelikeDefinitionFiles<RoguelikeLevelDef>
    {
        public RoguelikeLevelFiles() : base(RoguelikeDefinitionLoader.LEVELS_PATH)
        {
        }

        public static string ToJson(RoguelikeLevelDef definition)
        {
            return Format(new JObject
            {
                [nameof(RoguelikeLevelDef.Style)] = definition.Style,
                [nameof(RoguelikeLevelDef.RoomCount)] = definition.RoomCount,
                [nameof(RoguelikeLevelDef.FinalRoomCount)] = definition.FinalRoomCount,
                [nameof(RoguelikeLevelDef.MaxRoomCopies)] = definition.MaxRoomCopies,
                [nameof(RoguelikeLevelDef.CorridorRoomChance)] = definition.CorridorRoomChance,
                [nameof(RoguelikeLevelDef.SecretRoomChance)] = definition.SecretRoomChance,
                [nameof(RoguelikeLevelDef.Rooms)] = new JArray(definition.Rooms.ToArray()),
                [nameof(RoguelikeLevelDef.EnemyCount)] = definition.EnemyCount,
                [nameof(RoguelikeLevelDef.Enemies)] = new JArray(definition.Enemies.Select(enemy => new JObject
                {
                    [nameof(RoguelikeLevelEnemyDef.Id)] = enemy.Id,
                    [nameof(RoguelikeLevelEnemyDef.Weight)] = enemy.Weight,
                })),
                [nameof(RoguelikeLevelDef.Loot)] = JObject.FromObject(definition.Loot),
            });
        }
    }
}
