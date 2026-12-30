using Microsoft.Xna.Framework;
using Pokemod.Content.Projectiles.PokemonAttackProjs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Pokemod.Content.Pets.SeelPet
{
	public class SeelPetProjectile : PokemonPetProjectile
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

		public override string[] evolutions => ["Dewgong"];
		public override int levelToEvolve => 34;
		public override int levelEvolutionsNumber => 1;
	}

	public class SeelPetProjectileShiny : SeelPetProjectile{}
}
