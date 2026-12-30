using Terraria.GameContent.Bestiary;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;
using Pokemod.Common.Configs;

namespace Pokemod.Content.NPCs.PokemonNPCs
{
	public class SeelCritterNPC : PokemonWildNPC
	{
		public override int hitboxWidth => 28;
		public override int hitboxHeight => 46;

		public override int totalFrames => 20;
		public override int animationSpeed => 10;
		public override int[] idleStartEnd => [0,4];
		public override int[] walkStartEnd => [5,8];
		public override int[] jumpStartEnd => [3,3];
		public override int[] fallStartEnd => [0,0];
		public override int[] attackStartEnd => [9,9];

		public override bool canSwim => true;

		public override int[] idleSwimStartEnd => [10, 14];
		public override int[] walkSwimStartEnd => [15, 18];
		public override int[] attackSwimStartEnd => [19, 19];
		public override float catchRate => 190;

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) { 
			base.SetBestiary(database, bestiaryEntry);
			bestiaryEntry.AddTags(BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Surface);
		}
		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (ModContent.GetInstance<BetaMonsConfig>().BetaMonsToggle) {
				if (spawnInfo.Player.ZoneSnow) {
					return GetSpawnChance(spawnInfo, SpawnCondition.Overworld.Chance * 0.3f);
			}
			}

			return 0f;
		}
		
	}

	public class SeelCritterNPCShiny : SeelCritterNPC{}
}