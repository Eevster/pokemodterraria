using Microsoft.Xna.Framework;
using Pokemod.Content.Projectiles.PokemonAttackProjs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Pokemod.Content.Pets.GastlyPet
{
	public class CastformPetProjectile : PokemonPetProjectile
	{
        public override int hitboxWidth => 24;
        public override int hitboxHeight => 30;
        public override int totalFrames => 19;
        public override int animationSpeed => 5;
        public override int moveStyle => 1;

        public override int[] idleStartEnd => [0, 7];
        public override int[] walkStartEnd => [8, 12];

        public override int[] idleFlyStartEnd => [0, 7];
        public override int[] walkFlyStartEnd => [8, 12];
        public override int[] attackFlyStartEnd => [13, 18];

    }

	public class CastformPetProjectileShiny : CastformPetProjectile{}
}
