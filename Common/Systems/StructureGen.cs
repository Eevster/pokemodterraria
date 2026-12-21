using Pokemod.Common.Configs;
using Pokemod.Content.Tiles;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.WorldBuilding;
namespace Pokemod.Common.Systems
{
    // This file is a very roughly put together modified version of Rubble World Gen https://github.com/tModLoader/tModLoader/blob/stable/ExampleMod/Common/Systems/RubbleWorldGen.cs
    // 90% of this stuff could probably be removed, but, it works, its 3:00 am, and I'm tired :(.
    public class AbandonedPokecenterJungleWorldGen : ModSystem
    {
        public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
        {
            // Add a GenPass immediately after the "Piles" pass. ExampleOreSystem explains this approach in more detail.
            int PilesIndex = tasks.FindIndex(genpass => genpass.Name.Equals("Piles"));

            if (PilesIndex != -1)
            {
                tasks.Insert(PilesIndex + 1, new AbandonedPokecenterJunglePass("Abandoned Pokemon Center", 100f));
            }
        }
    }

    public class AbandonedPokecenterJunglePass : GenPass
    {
        public AbandonedPokecenterJunglePass(string name, float loadWeight) : base(name, loadWeight)
        {
        }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            progress.Message = "Pokemon Center Placed";

            for (int k = 0; k < 1; k++) // k < 1 = 1 time spawned
            {
                bool success = false;
                int attempts = 0;

                while (!success)
                {
                    attempts++;
                    if (attempts > 1000)
                    {
                        break;
                    }
                    int x = WorldGen.genRand.Next(Main.maxTilesX / Main.maxTilesX, Main.maxTilesX);
                    int y = (int)GenVars.worldSurfaceLow - 100;
                    while ((WorldGen.SolidTile(x, y) || !WorldGen.SolidTile(x, y + 1)) && y < Main.maxTilesY - 100)
                    {
                        y++;
                    }

                    if (Main.tile[x, y + 1].TileType != TileID.JungleGrass) {
                        continue;
                    }

                    int heightOfStructure = 20; //The Height of the Structure in Tiles. The Structure point of refrence is the top left.
                    int finalY = y - heightOfStructure + 2; //its offset by 2 upwards for whatever reason, idk why.

                    
                    StructureHelper.API.Generator.GenerateStructure("Content/Structures/AbandonedPokecenterJungle", new Point16(x, finalY), ModContent.GetInstance<Pokemod>());
                    ModContent.GetInstance<Pokemod>().Logger.Info($"Pokemon Center placed at {x} {finalY}");
                    success = true;
                    

                }
            }
        }
    }
    public class ChristmasTreeBlueYellowWorldGen : ModSystem
    {
        public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
        {
            // Add a GenPass immediately after the "Piles" pass. ExampleOreSystem explains this approach in more detail.
            int PilesIndex = tasks.FindIndex(genpass => genpass.Name.Equals("Piles"));

            if (PilesIndex != -1)
            {
                tasks.Insert(PilesIndex + 1, new ChristmasTreeBlueYellowPass("Christmas Tree", 100f));
            }
        }
    }

    public class ChristmasTreeBlueYellowPass : GenPass
    {
        public ChristmasTreeBlueYellowPass(string name, float loadWeight) : base(name, loadWeight)
        {
        }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            progress.Message = "Christmas Tree Placed";

            for (int k = 0; k < 2; k++) // k < 1 = 1 time spawned
            {
                bool success = false;
                int attempts = 0;

                while (!success)
                {
                    attempts++;
                    if (attempts > 1000)
                    {
                        break;
                    }
                    int x = WorldGen.genRand.Next(Main.maxTilesX / Main.maxTilesX, Main.maxTilesX);
                    int y = (int)GenVars.worldSurfaceLow - 100;
                    while ((WorldGen.SolidTile(x, y) || !WorldGen.SolidTile(x, y + 1)) && y < Main.maxTilesY - 100)
                    {
                        y++;
                    }

                    if (Main.tile[x, y + 1].TileType != TileID.SnowBlock)
                    {
                        continue;
                    }

                    int heightOfStructure = 8; //The Height of the Structure in Tiles. The Structure point of refrence is the top left.
                    int finalY = y - heightOfStructure + 2; //its offset by 2 upwards for whatever reason, idk why.

                    var rand = new Random();
                    if (Main.xMas)
                    {
                        if (rand.Next(1, 3) == 3)
                        {
                            StructureHelper.API.Generator.GenerateStructure("Content/Structures/ChristmasTreeBlueYellow", new Point16(x, finalY), ModContent.GetInstance<Pokemod>());
                        }
                        else
                        {
                            StructureHelper.API.Generator.GenerateStructure("Content/Structures/ChristmasTreeRedGreen", new Point16(x, finalY), ModContent.GetInstance<Pokemod>());
                        }
                        ModContent.GetInstance<Pokemod>().Logger.Info($"Christmas Tree placed at {x} {finalY}");
                        success = true;
                    } else
                    {
                        success = false;
                    }

                }
            }
        }
    }
}