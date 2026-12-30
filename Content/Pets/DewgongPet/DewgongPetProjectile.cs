using Microsoft.Xna.Framework;
using Pokemod.Content.Projectiles.PokemonAttackProjs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Pokemod.Content.Pets.DewgongPet
{
	public class DewgongPetProjectile : PokemonPetProjectile
	{
		public override int hitboxWidth => 60;
		public override int hitboxHeight => 62;

		public override int totalFrames => 22;
		public override int animationSpeed => 9;
		public override int[] idleStartEnd => [0,4];
		public override int[] walkStartEnd => [5,8];
		public override int[] jumpStartEnd => [0,0];
		public override int[] fallStartEnd => [21,21];
		public override int[] attackStartEnd => [9,9];

		public override bool canSwim => true;

		public override int[] idleSwimStartEnd => [10, 13];
		public override int[] walkSwimStartEnd => [14, 19];
		public override int[] attackSwimStartEnd => [20, 20];
	}

	public class DewgongPetProjectileShiny : DewgongPetProjectile{}
}
