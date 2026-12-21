using Pokemod.Content.Items.Apricorns;
using Pokemod.Content.NPCs;
using Terraria.ID;
using Terraria.ModLoader;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Pokemod.Content.Items.Pokeballs
{
	public class ChristmasballItem : BallItem
	{
		protected override int BallProj => ModContent.ProjectileType<ChristmasballProj>();
		protected override int BallValue => 1000;
		protected override float CatchRate => 1f;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
			ItemID.Sets.ShimmerTransformToItem[Type] = ModContent.ItemType<UltraballItem>();
        }

        public override void AddRecipes() {
			CreateRecipe(8)
				.AddIngredient(ModContent.ItemType<RedApricorn>(), 1)
				.AddRecipeGroup(RecipeGroupID.IronBar, 1)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
    }

	public class ChristmasballProj : BallProj {
        public override bool FailureProb(float catchRate)
        {
            if (targetPokemon != null)
            {
                if (targetPokemon.GetGlobalNPC<PokemonNPCData>().variant == "Christmas") catchRate = 5f;
            }

            return RegularProb(catchRate);
        }
        public override void SetExtraPokemonEffects(ref CaughtPokemonItem pokeItem)
        {
            /*if (pokeItem.PokemonName == "Gastly" || pokeItem.PokemonName == "Haunter" || pokeItem.PokemonName == "Gengar" || pokeItem.PokemonName == "Charmander" || pokeItem.PokemonName == "Charmeleon" || pokeItem.PokemonName == "Charizard" || pokeItem.PokemonName == "Tinkatink" || pokeItem.PokemonName == "Tinkatuff" || pokeItem.PokemonName == "Tinkaton" || pokeItem.PokemonName == "Magnamite" || pokeItem.PokemonName == "Magneton" || pokeItem.PokemonName == "Caterpie" || pokeItem.PokemonName == "Metapod" || pokeItem.PokemonName == "Butterfree")
            {
                pokeItem.variant = "Christmas";
            }*/

            string[] variants = PokemonNPCData.GetPosibleVariants(pokeItem.PokemonName);

            if (variants.Contains("Christmas"))
            {
                pokeItem.variant = "Christmas";
            }
        }
    }
}
