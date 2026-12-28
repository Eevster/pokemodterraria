using Terraria.GameContent.Bestiary;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;
using Pokemod.Common.Configs;

namespace Pokemod.Content.NPCs.PokemonNPCs
{
	public class CastformCritterNPC : PokemonWildNPC
	{
		public override int hitboxWidth => 24;
		public override int hitboxHeight => 30;
        public override float moveSpeed => 0.75f;
        public override int totalFrames => 19;
        public override int animationSpeed => 5;
        public override int moveStyle => 1;

        public override int[] idleStartEnd => [0, 7];
        public override int[] walkStartEnd => [8, 12];

        public override int[] idleFlyStartEnd => [0, 7];
        public override int[] walkFlyStartEnd => [8, 12];
        public override int[] attackFlyStartEnd => [13, 18];
        public override float catchRate => 45;

		public override int[][] spawnConditions =>
		[
			[(int)SpawnArea.Surface, (int)DayTimeStatus.All, (int)WeatherStatus.All]
        ];

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) { 
			bestiaryEntry.AddTags(BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface);
			base.SetBestiary(database, bestiaryEntry);
		}
		/*public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (spawnInfo.Player.ZoneForest) {
                return GetSpawnChance(spawnInfo, SpawnCondition.OverworldDay.Chance * 0.05f);
            }

			return 0f;
		}*/
	}

	public class CastformCritterNPCShiny : CastformCritterNPC { }
}