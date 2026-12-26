using Pokemod.Common.Configs;
using Pokemod.Content.Items;
using Pokemod.Content.Projectiles.PokemonAttackProjs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Pokemod.Content.NPCs
{
    internal class PokemonNPCData : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public bool isPokemon = false;
        public string pokemonName = "";
        public bool shiny = false;
        public int gender = 0; 
        public int lvl;
        public int[] baseStats;
        public int[] IVs = new int[6];
        public int nature;
        public bool ultrabeast = false;
        public string variant = "";

        public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
        {
            bitWriter.WriteBit(isPokemon);
            bitWriter.WriteBit(shiny);
            bitWriter.WriteBit(ultrabeast);
            binaryWriter.Write(pokemonName);
            binaryWriter.Write(gender);
            binaryWriter.Write(lvl);
            binaryWriter.Write(nature);
            for (int i = 0; i < 6; i++)
            {
                if (i < IVs.Length) binaryWriter.Write(IVs[i]);
                else binaryWriter.Write(0);
            }
            binaryWriter.Write(variant);
        }

        // Make sure you always read exactly as much data as you sent!
        public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
        {
            isPokemon = bitReader.ReadBit();
            shiny = bitReader.ReadBit();
            ultrabeast = bitReader.ReadBit();
            pokemonName = binaryReader.ReadString();
            gender = binaryReader.ReadInt32();
            lvl = binaryReader.ReadInt32();
            nature = binaryReader.ReadInt32();
            IVs = [0, 0, 0, 0, 0, 0];
            for (int i = 0; i < IVs.Length; i++)
            {
                IVs[i] = binaryReader.ReadInt32();
            }
            variant = binaryReader.ReadString();
        }


        public void SetPokemonNPCData(string pokemonName, bool shiny = false, int gender = 0, int lvl = 5, int[] baseStats = null, int[] IVs = null, int nature = -1, bool ultrabeast = false, string variant = "")
        {
            isPokemon = true;
            this.pokemonName = pokemonName;
            this.shiny = shiny;
            this.lvl = lvl;
            this.gender = gender;
            this.baseStats = baseStats;
            this.IVs = IVs;
            if (nature < 0) nature = 10 * Main.rand.Next(5) + Main.rand.Next(5);
            this.nature = nature;
            this.ultrabeast = ultrabeast;
            this.variant = variant;
        }

        public static int[] CalcAllStats(int level, int[] stats, int[] IVs, int[] EVs, int nature)
        {
            int[] allStats = { 0, 0, 0, 0, 0, 0 };
            for (int i = 0; i < allStats.Length; i++)
            {
                allStats[i] = StatFunc(i, stats[i], IVs[i], EVs[i], level, nature);
            }

            return allStats;
        }

        public static int StatFunc(int index, int baseStat, int IV, int EV, int Level, int nature)
        {
            int done;

            if (index == 0) done = (((2 * baseStat + IV + (EV / 4)) * Level / 100) + Level + 10) * 5;
            else done = (int)((((2 * baseStat + IV + (EV / 4)) * Level / 100) + 5) * GetNatureMult(index, nature));

            return done;
        }

        public int GetWildCalcStat(int index)
        {
            return StatFunc(index, baseStats[index], IVs[index], 0, lvl, nature);
        }

        public static int[] GenerateIVs()
        {
            int[] IVs = [0, 0, 0, 0, 0, 0, 0];
            for (int i = 0; i < IVs.Length; i++)
            {
                IVs[i] = GenerateIV();
            }

            return IVs;
        }

        public static int GenerateIV()
        {
            return Main.rand.Next(32);
        }

        public static float GetNatureMult(int statIndex, int nature)
        {
            statIndex = Math.Clamp(statIndex - 1, 0, 4);
            float result = 1f;

            if (statIndex == nature / 10) result += 0.1f;
            if (statIndex == nature % 10) result -= 0.1f;

            return result;
        }

        public static string[] GetStarters()
        {
            string[] starters = { "", "", "" };

            if (ModContent.GetInstance<GameplayConfig>().RandomizedStarters)
            {
                List<string> blackList = new List<string>();
                for (int i = 0; i < starters.Length; i++)
                {
                    starters[i] = GetStarter(ref blackList);
                }
            }
            else
            {
                string[] grassStarters = { "Eevee", "Bulbasaur", "Chikorita" };
                string[] fireStarters = { "Pikachu", "Charmander", "Cyndaquil" };
                string[] waterStarters = { "Clefairy", "Squirtle", "Totodile" };

                starters[0] = grassStarters[Main.rand.Next(grassStarters.Length)];
                starters[1] = fireStarters[Main.rand.Next(fireStarters.Length)];
                starters[2] = waterStarters[Main.rand.Next(waterStarters.Length)];
            }

            for (int i = 0; i < starters.Length; i++)
            {
                if (Main.rand.NextBool(4096))
                {
                    starters[i] = starters[i] + "Shiny";
                }
            }

            return starters;
        }

        private static string GetStarter(ref List<string> blackList)
        {
            string[] pokemonNames = PokemonData.pokemonInfo.Keys.ToArray();
            bool canBeStarter = false;
            int pokemonIndex;
            string pokemonName = "";

            while (!canBeStarter)
            {
                pokemonIndex = Main.rand.Next(PokemonData.pokemonInfo.Keys.Count);
                pokemonName = pokemonNames[pokemonIndex];

                if (!blackList.Contains(pokemonName) && PokemonData.pokemonInfo[pokemonName].completed && PokemonData.pokemonInfo[pokemonName].pokemonStage == 0 && !PokemonData.pokemonInfo[pokemonName].legendary && Enumerable.Sum(PokemonData.pokemonInfo[pokemonName].pokemonStats) < 350)
                {
                    canBeStarter = true;
                    blackList.Add(pokemonName);
                }
            }

            return pokemonName;
        }

        public static string GetRandomEvolution(string pokemonName)
        {
            int stage = 0;
            if (PokemonData.pokemonInfo[pokemonName].pokemonStage < 2 || PokemonData.pokemonInfo[pokemonName].pokemonStage == 3)
            {
                if (PokemonData.pokemonInfo[pokemonName].pokemonStage < 2)
                {
                    stage = PokemonData.pokemonInfo[pokemonName].pokemonStage + 1;
                }

                var filterList = PokemonData.pokemonInfo.Where(i => i.Value.pokemonStage == stage);
                var posibleEvolutions = filterList.ToDictionary(i => i.Key, i => i.Value);
                int pokemonIndex = 0;
                bool canBeEvo = false;

                while (!canBeEvo)
                {
                    pokemonIndex = Main.rand.Next(posibleEvolutions.Keys.Count);
                    if (PokemonData.pokemonInfo[posibleEvolutions.Keys.ToArray()[pokemonIndex]].completed)
                    {
                        canBeEvo = true;
                    }
                }

                return posibleEvolutions.Keys.ToArray()[pokemonIndex];
            }

            return "";
        }

        public static int GetRandomPosibleGender(string pokemonName)
		{
			int newGender = 0;

			if (ModContent.TryFind<ModNPC>("Pokemod", pokemonName + "CritterNPC", out var npcBase))
			{
				PokemonWildNPC npc = (PokemonWildNPC)npcBase;
				if(npc is not null && npc.maleChance >= 0)
				{
					newGender = Main.rand.NextFloat(0f, 1f) < npc.maleChance ? 1 : 2;
				}
			}

			return newGender;
		}

        public static string[] GetPosibleVariants(string pokemonName)
		{
			if (ModContent.TryFind<ModNPC>("Pokemod", pokemonName + "CritterNPC", out var npcBase))
			{
				PokemonWildNPC npc = (PokemonWildNPC)npcBase;
				if(npc is not null)
				{
					return npc.variants;
				}
			}

			return null;
		}

        public static string GetTypeColor(int type)
        {
            string[] typeColors = ["ffffff", "ff7800", "79c3e8", "a004ff", "732400",
            "957465", "95bf36", "522c57", "829ea9", "ff0f0f",
            "009bff", "0db602", "f9ca0e", "ff27a0", "00f7ff",
            "3450de", "514d3e", "ff73f0"];

            type = Math.Clamp(type, 0, typeColors.Length);

            return typeColors[type];
        }

        public static string GetStatColor(int stat)
        {
            string[] statColors = ["22A52D", "FF5252", "5C75FF", "20E1FF", "FF3EFF", "9BFF21", "FF6020", "FFFA20"];

            stat = Math.Clamp(stat, 0, statColors.Length);

            return statColors[stat];
        }
    }

    internal class PokemonData
    {
        public static Dictionary<string, PokemonInfo> pokemonInfo = new(){
            //Gen 1
            {"Bulbasaur", new PokemonInfo(0001, [45, 49, 49, 65, 65, 45], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("Tackle"), new MoveLvl("VineWhip", 3), new MoveLvl("LeechSeed", 9), new MoveLvl("RazorLeaf", 12), new MoveLvl("PoisonPowder", 15), new MoveLvl("SeedBomb", 18), new MoveLvl("TakeDown", 21), new MoveLvl("GigaDrain", 27), new MoveLvl("BulletSeed", 30), new MoveLvl("DoubleEdge", 33), new MoveLvl("SolarBeam", 36)], [(int)EggGroups.Monster, (int)EggGroups.Grass], 0.7f, 6.9f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Ivysaur", new PokemonInfo(0002, [60, 62, 63, 80, 80, 60], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("Tackle", 1), new MoveLvl("VineWhip", 3), new MoveLvl("LeechSeed", 9), new MoveLvl("RazorLeaf", 12), new MoveLvl("PoisonPowder", 15), new MoveLvl("SeedBomb", 20), new MoveLvl("TakeDown", 25), new MoveLvl("GigaDrain", 35), new MoveLvl("BulletSeed", 40), new MoveLvl("DoubleEdge", 45), new MoveLvl("SolarBeam", 50)], [(int)EggGroups.Monster, (int)EggGroups.Grass], 1.0f, 13.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Venusaur", new PokemonInfo(0003, [80, 82, 83, 100, 100, 80], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("LeafStorm"), new MoveLvl("Tackle", 1), new MoveLvl("VineWhip", 1), new MoveLvl("LeechSeed", 9), new MoveLvl("RazorLeaf", 12), new MoveLvl("PoisonPowder", 15), new MoveLvl("SeedBomb", 20), new MoveLvl("TakeDown", 25), new MoveLvl("GigaDrain", 37), new MoveLvl("BulletSeed", 44), new MoveLvl("DoubleEdge", 51), new MoveLvl("SolarBeam", 58)], [(int)EggGroups.Monster, (int)EggGroups.Grass], 2.0f, 100.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Charmander", new PokemonInfo(0004,[39, 52, 43, 60, 50, 65], [(int)TypeIndex.Fire], [new MoveLvl("Tackle"), new MoveLvl("Ember", 4), new MoveLvl("Smokescreen", 8), new MoveLvl("DragonBreath", 12), new MoveLvl("Slash", 20), new MoveLvl("Flamethrower", 24), new MoveLvl("FlameWheel", 32), new MoveLvl("FireBlast", 40)], [(int)EggGroups.Monster, (int)EggGroups.Dragon], 0.6f, 8.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Charmeleon", new PokemonInfo(0005,[58, 64, 58, 80, 65, 80], [(int)TypeIndex.Fire], [new MoveLvl("Tackle", 1), new MoveLvl("Ember", 1), new MoveLvl("Smokescreen", 1), new MoveLvl("DragonBreath", 12), new MoveLvl("Slash", 24), new MoveLvl("Flamethrower", 30), new MoveLvl("FlameWheel", 42), new MoveLvl("FireBlast", 54)], [(int)EggGroups.Monster, (int)EggGroups.Dragon], 1.1f, 19.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Charizard", new PokemonInfo(0006,[78, 84, 78, 109, 85, 100], [(int)TypeIndex.Fire,(int)TypeIndex.Flying], [new MoveLvl("AirSlash"), new MoveLvl("Tackle", 1), new MoveLvl("Ember", 1), new MoveLvl("Smokescreen", 1), new MoveLvl("DragonBreath", 12), new MoveLvl("Slash", 24), new MoveLvl("Flamethrower", 30), new MoveLvl("FlameWheel", 46), new MoveLvl("FireBlast", 62)], [(int)EggGroups.Monster, (int)EggGroups.Dragon], 1.7f, 90.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Squirtle", new PokemonInfo(0007,[44, 48, 65, 50, 64, 43], [(int)TypeIndex.Water], [new MoveLvl("Tackle"), new MoveLvl("WaterGun", 3), new MoveLvl("WaterPulse", 12), new MoveLvl("Bite", 15), new MoveLvl("Harden", 18), new MoveLvl("AquaTail", 24), new MoveLvl("Waterfall", 30), new MoveLvl("HydroPump", 33), new MoveLvl("DoubleEdge", 36)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 0.5f, 9.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Wartortle", new PokemonInfo(0008, [59, 63, 80, 65, 80, 58], [(int)TypeIndex.Water], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("WaterPulse", 12), new MoveLvl("Bite", 15), new MoveLvl("Harden", 20), new MoveLvl("AquaTail", 30), new MoveLvl("Waterfall", 40), new MoveLvl("HydroPump", 45), new MoveLvl("DoubleEdge", 50)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 1.0f, 22.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Blastoise", new PokemonInfo(0009, [79, 83, 100, 85, 105, 78], [(int)TypeIndex.Water], [new MoveLvl("FlashCannon"), new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("WaterPulse", 12), new MoveLvl("Bite", 15), new MoveLvl("Harden", 20), new MoveLvl("AquaTail", 30), new MoveLvl("Waterfall", 42), new MoveLvl("HydroPump", 49), new MoveLvl("DoubleEdge", 56)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 1.6f, 85.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Caterpie", new PokemonInfo(0010, [45, 30, 35, 20, 20, 45], [(int)TypeIndex.Bug], [new MoveLvl("Tackle"), new MoveLvl("StringShot")], [(int)EggGroups.Bug], 0.3f, 2.9f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Metapod", new PokemonInfo(0011, [50, 20, 55, 25, 25, 30], [(int)TypeIndex.Bug], [new MoveLvl("Harden")], [(int)EggGroups.Bug], 0.7f, 9.9f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Butterfree", new PokemonInfo(0012, [60, 45, 50, 90, 80, 70], [(int)TypeIndex.Bug,(int)TypeIndex.Flying], [new MoveLvl("Confusion"), new MoveLvl("Gust"), new MoveLvl("Harden", 1), new MoveLvl("StringShot", 1), new MoveLvl("PoisonPowder", 12), new MoveLvl("Psybeam", 16), new MoveLvl("AirSlash", 24)], [(int)EggGroups.Bug], 1.1f, 32.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Weedle", new PokemonInfo(0013, [40, 35, 30, 20, 20, 50], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("StringShot")], [(int)EggGroups.Bug], 0.3f, 3.2f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Kakuna", new PokemonInfo(0014, [45, 25, 50, 25, 25, 35], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("Harden")], [(int)EggGroups.Bug], 0.6f, 10.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Beedrill", new PokemonInfo(0015, [65, 90, 40, 45, 80, 75], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("FuryCutter"), new MoveLvl("QuickAttack"), new MoveLvl("Harden", 1), new MoveLvl("StringShot", 1), new MoveLvl("PoisonSting", 17), new MoveLvl("PinMissile", 32), new MoveLvl("SludgeBomb", 35)], [(int)EggGroups.Bug], 1.0f, 29.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Pidgey", new PokemonInfo(0016, [40, 45, 40, 35, 35, 56], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("Tackle"), new MoveLvl("Gust", 9), new MoveLvl("QuickAttack", 13), new MoveLvl("Agility", 29), new MoveLvl("WingAttack", 33), new MoveLvl("AirSlash", 49)], [(int)EggGroups.Flying], 0.3f, 1.8f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Pidgeotto", new PokemonInfo(0017, [63, 60, 55, 50, 50, 71], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("QuickAttack", 13), new MoveLvl("Agility", 29), new MoveLvl("WingAttack", 37), new MoveLvl("AirSlash", 57)], [(int)EggGroups.Flying], 1.1f, 30.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Pidgeot", new PokemonInfo(0018, [83, 80, 75, 70, 70, 101], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("Agility", 29), new MoveLvl("WingAttack", 38), new MoveLvl("AirSlash", 62)], [(int)EggGroups.Flying], 1.5f, 39.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Rattata", new PokemonInfo(0019, [30, 56, 35, 25, 35, 72], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("QuickAttack", 4), new MoveLvl("TakeDown", 16), new MoveLvl("Bite", 22), new MoveLvl("HyperFang", 28), new MoveLvl("DoubleEdge", 31)], [(int)EggGroups.Field], 0.3f, 3.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Raticate", new PokemonInfo(0020, [55, 81, 60, 50, 70, 97], [(int)TypeIndex.Normal], [new MoveLvl("Tackle", 1), new MoveLvl("QuickAttack", 4), new MoveLvl("TakeDown", 16), new MoveLvl("Bite", 24), new MoveLvl("HyperFang", 34), new MoveLvl("DoubleEdge", 39)], [(int)EggGroups.Field], 0.7f, 18.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Spearow", new PokemonInfo(0021, [40, 60, 30, 31, 31, 70], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("Tackle", 1), new MoveLvl("Gust", 8), new MoveLvl("WingAttack", 18), new MoveLvl("TakeDown", 22), new MoveLvl("Agility", 25)], [(int)EggGroups.Flying], 0.3f, 2.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Fearow", new PokemonInfo(0022, [65, 90, 65, 61, 61, 100], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("Tackle", 1), new MoveLvl("Gust", 8), new MoveLvl("WingAttack", 18), new MoveLvl("TakeDown", 23), new MoveLvl("Agility", 27), new MoveLvl("DrillRun", 45)], [(int)EggGroups.Flying], 1.2f, 38.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Ekans", new PokemonInfo(0023, [35, 60, 44, 40, 54, 55], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("SludgeBomb", 33)], [(int)EggGroups.Field, (int)EggGroups.Dragon], 2.0f, 6.9f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Arbok", new PokemonInfo(0024, [60, 95, 69, 65, 79, 80], [(int)TypeIndex.Poison], [new MoveLvl("IceFang"), new MoveLvl("PoisonSting"), new MoveLvl("Crunch"), new MoveLvl("SludgeBomb", 39)], [(int)EggGroups.Field, (int)EggGroups.Dragon], 3.5f, 65.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Pikachu", new PokemonInfo(0025, [35, 55, 40, 50, 50, 90], [(int)TypeIndex.Electric], [new MoveLvl("Tackle"), new MoveLvl("QuickAttack", 1), new MoveLvl("ThunderShock", 1), new MoveLvl("ThunderWave", 4), new MoveLvl("DoubleTeam", 8), new MoveLvl("ElectroBall", 12), new MoveLvl("Slam", 16), new MoveLvl("Charge", 20), new MoveLvl("Agility", 24), new MoveLvl("Discharge", 28), new MoveLvl("Thunderbolt", 36), new MoveLvl("Thunder", 44)], [(int)EggGroups.Field, (int)EggGroups.Fairy], 0.4f, 6.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Raichu", new PokemonInfo(0026, [60, 90, 55, 90, 80, 110], [(int)TypeIndex.Electric], [new MoveLvl("ThunderPunch"), new MoveLvl("Charge", 1), new MoveLvl("Agility", 1), new MoveLvl("QuickAttack", 1), new MoveLvl("ThunderShock", 1), new MoveLvl("DoubleTeam", 1), new MoveLvl("ElectroBall", 1), new MoveLvl("Discharge", 1), new MoveLvl("Thunderbolt", 5)], [(int)EggGroups.Field, (int)EggGroups.Fairy], 0.8f, 30.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Sandshrew", new PokemonInfo(0027, [50, 75, 85, 20, 30, 40], [(int)TypeIndex.Ground], [new MoveLvl("Tackle", 1), new MoveLvl("PoisonSting", 6), new MoveLvl("MudSlap", 12), new MoveLvl("FuryCutter", 18), new MoveLvl("Swift", 24), new MoveLvl("Agility", 27), new MoveLvl("Slash", 30), new MoveLvl("Dig", 36), new MoveLvl("Earthquake", 42)], [(int)EggGroups.Field], 0.6f, 12.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Digibeast")},
            {"Sandslash", new PokemonInfo(0028, [75, 100, 110, 45, 55, 65], [(int)TypeIndex.Ground], [new MoveLvl("Tackle", 1), new MoveLvl("PoisonSting", 6), new MoveLvl("MudSlap", 12), new MoveLvl("FuryCutter", 18), new MoveLvl("Swift", 26), new MoveLvl("Slash", 34), new MoveLvl("Dig", 42), new MoveLvl("Earthquake", 50)], [(int)EggGroups.Field], 1.0f, 29.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Digibeast")},

            {"NidoranF", new PokemonInfo(0029, [46, 57, 40, 40, 40, 50], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting", 1), new MoveLvl("Tackle", 16), new MoveLvl("DoubleKick", 25), new MoveLvl("Bite", 30), new MoveLvl("Toxic", 40), new MoveLvl("Crunch", 50), new MoveLvl("Earthquake", 55)], [(int)EggGroups.Monster, (int)EggGroups.Field], 0.4f, 7.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"Nidorina", new PokemonInfo(0030, [70, 62, 67, 55, 55, 56], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting", 1), new MoveLvl("Tackle", 16), new MoveLvl("DoubleKick", 29), new MoveLvl("Bite", 36), new MoveLvl("Toxic", 50), new MoveLvl("Crunch", 64), new MoveLvl("Earthquake", 71)], [(int)EggGroups.NoEggs], 0.8f, 20.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"Nidoqueen", new PokemonInfo(0031, [90, 92, 87, 75, 85, 76], [(int)TypeIndex.Poison,(int)TypeIndex.Ground], [new MoveLvl("FocusPunch")], [(int)EggGroups.NoEggs], 1.3f, 60.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "RollinMan")},

            {"NidoranM", new PokemonInfo(0032, [55, 47, 52, 40, 40, 41], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("Tackle", 16), new MoveLvl("DoubleKick", 25), new MoveLvl("Bite", 30), new MoveLvl("Toxic", 40), new MoveLvl("SludgeBomb", 50), new MoveLvl("Earthquake", 55)], [(int)EggGroups.Monster, (int)EggGroups.Field], 0.5f, 9.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Nidorino", new PokemonInfo(0033, [61, 72, 57, 55, 55, 65], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("Tackle", 16), new MoveLvl("DoubleKick", 29), new MoveLvl("Bite", 36), new MoveLvl("Toxic", 50), new MoveLvl("SludgeBomb", 64), new MoveLvl("Earthquake", 71)], [(int)EggGroups.Monster, (int)EggGroups.Field], 0.9f, 19.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Nidoking", new PokemonInfo(0034, [81, 102, 77, 85, 75, 85], [(int)TypeIndex.Poison,(int)TypeIndex.Ground], [new MoveLvl("FocusPunch")], [(int)EggGroups.Monster, (int)EggGroups.Field], 1.4f, 62.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "RollinMan")},

            {"Clefairy", new PokemonInfo(0035, [70, 45, 48, 60, 65, 35], [(int)TypeIndex.Fairy], [new MoveLvl("Tackle", 1), new MoveLvl("Harden", 12), new MoveLvl("HealPulse", 24), new MoveLvl("Slam", 36), new MoveLvl("Psychic", 48)], [(int)EggGroups.Fairy], 0.6f, 7.5f, (int)StageIndex.Basic, (int)ExpTypes.Fast, artist: "Digibeast")},
            {"Clefable", new PokemonInfo(0036, [95, 70, 73, 95, 90, 60], [(int)TypeIndex.Fairy], [new MoveLvl("Tackle", 1), new MoveLvl("Harden", 12), new MoveLvl("HealPulse", 24), new MoveLvl("Slam", 36), new MoveLvl("Psychic", 48)], [(int)EggGroups.Fairy], 1.3f, 40.0f, (int)StageIndex.Stage1, (int)ExpTypes.Fast, artist: "Digibeast")},

            {"Vulpix", new PokemonInfo(0037, [38, 41, 40, 50, 65, 65], [(int)TypeIndex.Fire], [new MoveLvl("Ember"), new MoveLvl("Tackle")], [(int)EggGroups.Field], 0.6f, 9.9f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Ninetales", new PokemonInfo(0038, [73, 76, 75, 81, 100, 100], [(int)TypeIndex.Fire], [new MoveLvl("LavaPlume")], [(int)EggGroups.Field], 1.1f, 19.9f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Jigglypuff", new PokemonInfo(0039, [115, 45, 20, 45, 25, 20], [(int)TypeIndex.Normal,(int)TypeIndex.Fairy], [new MoveLvl("Tackle", 1), new MoveLvl("Harden", 12), new MoveLvl("Swift", 20), new MoveLvl("HealPulse", 28), new MoveLvl("Slam", 36), new MoveLvl("DoubleEdge", 44)], [(int)EggGroups.Fairy], 0.5f, 5.5f, (int)StageIndex.Basic, (int)ExpTypes.Fast, artist: "Digibeast")},
            {"Wigglytuff", new PokemonInfo(0040, [140, 70, 45, 85, 50, 45], [(int)TypeIndex.Normal,(int)TypeIndex.Fairy], [new MoveLvl("Tackle", 1), new MoveLvl("Harden", 12), new MoveLvl("Swift", 20), new MoveLvl("HealPulse", 28), new MoveLvl("Slam", 36), new MoveLvl("DoubleEdge", 44)], [(int)EggGroups.Fairy], 1.0f, 12.0f, (int)StageIndex.Stage1, (int)ExpTypes.Fast, artist: "Digibeast")},

            {"Zubat", new PokemonInfo(0041, [40, 45, 35, 30, 40, 55], [(int)TypeIndex.Poison,(int)TypeIndex.Flying], [new MoveLvl("ConfuseRay"), new MoveLvl("Gust", 8), new MoveLvl("MegaDrain", 16), new MoveLvl("PoisonSting", 24), new MoveLvl("Bite", 32), new MoveLvl("Toxic", 40), new MoveLvl("AirSlash", 48)], [(int)EggGroups.Flying], 0.8f, 7.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},
            {"Golbat", new PokemonInfo(0042, [75, 80, 70, 65, 75, 90], [(int)TypeIndex.Poison,(int)TypeIndex.Flying], [new MoveLvl("ConfuseRay", 1), new MoveLvl("Gust", 8), new MoveLvl("MegaDrain", 16), new MoveLvl("PoisonSting", 26), new MoveLvl("Bite", 36), new MoveLvl("Toxic", 46), new MoveLvl("AirSlash", 56)], [(int)EggGroups.Flying], 1.6f, 55.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Oddish",new PokemonInfo(0043, [45, 50, 55, 75, 65, 30], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("Absorb")], [(int)EggGroups.Grass], 0.5f, 5.4f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, completed: false)},
            {"Gloom", new PokemonInfo(0044, [60, 65, 70, 85, 75, 40], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("Toxic"),new MoveLvl("MegaDrain")], [(int)EggGroups.Grass], 0.8f, 8.6f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, completed: false)},
            {"Vileplume", new PokemonInfo(0045, [75, 80, 85, 110, 90, 50], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("GigaDrain")], [(int)EggGroups.Grass], 1.2f, 18.6f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, completed: false)},

            {"Paras", new PokemonInfo(0046, [35, 70, 55, 45, 55, 25], [(int)TypeIndex.Bug,(int)TypeIndex.Grass], [new MoveLvl("Tackle"), new MoveLvl("PoisonPowder", 6), new MoveLvl("Absorb", 11), new MoveLvl("FuryCutter", 17), new MoveLvl("Slash", 27), new MoveLvl("GigaDrain", 38), new MoveLvl("EnergyBall", 47), new MoveLvl("LeafBlade", 49)], [(int)EggGroups.Bug, (int)EggGroups.Grass], 0.3f, 5.4f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Parasect", new PokemonInfo(0047, [60, 95, 80, 60, 80, 30], [(int)TypeIndex.Bug,(int)TypeIndex.Grass], [new MoveLvl("Tackle", 1), new MoveLvl("PoisonPowder", 6), new MoveLvl("Absorb", 11), new MoveLvl("FuryCutter", 17), new MoveLvl("Slash", 29), new MoveLvl("GigaDrain", 44), new MoveLvl("EnergyBall", 47), new MoveLvl("LeafBlade", 59)], [(int)EggGroups.Bug, (int)EggGroups.Grass], 1.0f, 29.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Venonat", new PokemonInfo(0048, [60, 55, 50, 40, 55, 45], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("Confusion")], [(int)EggGroups.Bug], 1.0f, 30.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false, artist: "Gosper Curve")},
            {"Venomoth", new PokemonInfo(0049, [70, 65, 60, 90, 75, 90], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("Psychic")], [(int)EggGroups.Bug], 1.5f, 12.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false, artist: "Gosper Curve")},

            {"Diglett", new PokemonInfo(0050, [10, 55, 25, 35, 45, 95], [(int)TypeIndex.Ground], [new MoveLvl("Tackle"), new MoveLvl("MudSlap", 9), new MoveLvl("Dig", 17), new MoveLvl("RockThrow", 25), new MoveLvl("Slash", 33), new MoveLvl("Earthquake", 41)], [(int)EggGroups.Field], 0.2f, 0.8f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Dugtrio", new PokemonInfo(0051, [35, 100, 50, 50, 70, 120], [(int)TypeIndex.Ground], [new MoveLvl("Tackle", 1), new MoveLvl("MudSlap", 9), new MoveLvl("Dig", 17), new MoveLvl("RockThrow", 25), new MoveLvl("Slash", 37), new MoveLvl("Earthquake", 49)], [(int)EggGroups.Field], 0.7f, 33.3f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Meowth", new PokemonInfo(0052, [40, 45, 35, 40, 40, 90], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("QuickAttack", 8), new MoveLvl("Bite", 16), new MoveLvl("Swift", 24), new MoveLvl("Slash", 32), new MoveLvl("NightSlash", 40)], [(int)EggGroups.Field], 0.4f, 4.2f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},
            {"Persian", new PokemonInfo(0053, [65, 70, 60, 65, 65, 115], [(int)TypeIndex.Normal], [new MoveLvl("PowerGem"), new MoveLvl("Tackle", 1), new MoveLvl("QuickAttack", 8), new MoveLvl("Bite", 16), new MoveLvl("Swift", 24), new MoveLvl("Slash", 36), new MoveLvl("NightSlash", 48)], [(int)EggGroups.Field], 1.0f, 32.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Psyduck", new PokemonInfo(0054, [50, 52, 48, 65, 50, 55], [(int)TypeIndex.Water], [new MoveLvl("Tackle"), new MoveLvl("WaterGun", 3), new MoveLvl("Confusion", 6), new MoveLvl("WaterPulse", 12), new MoveLvl("PsychoCut", 18), new MoveLvl("Screech", 21), new MoveLvl("AquaTail", 24), new MoveLvl("ConfuseRay", 30), new MoveLvl("HydroPump", 36)], [(int)EggGroups.Water1, (int)EggGroups.Field], 0.8f, 19.6f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},
            {"Golduck", new PokemonInfo(0055, [80, 82, 78, 95, 80, 85], [(int)TypeIndex.Water], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("Confusion", 1), new MoveLvl("WaterPulse", 12), new MoveLvl("PsychoCut", 18), new MoveLvl("Screech", 21), new MoveLvl("AquaTail", 24), new MoveLvl("ConfuseRay", 30), new MoveLvl("HydroPump", 40)], [(int)EggGroups.Water1, (int)EggGroups.Field], 1.7f, 76.6f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Mankey", new PokemonInfo(0056, [40, 80, 35, 35, 45, 70], [(int)TypeIndex.Fighting], [new MoveLvl("Tackle"), new MoveLvl("BrickBreak", 22)], [(int)EggGroups.Field], 0.5f, 28.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Primeape", new PokemonInfo(0057, [65, 105, 60, 60, 70, 95], [(int)TypeIndex.Fighting], [new MoveLvl("DoubleKick"), new MoveLvl("BrickBreak", 22)], [(int)EggGroups.Field], 1.0f, 32.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Growlithe", new PokemonInfo(0058, [55, 70, 45, 70, 50, 60], [(int)TypeIndex.Fire], [new MoveLvl("Ember"), new MoveLvl("Crunch", 32)], [(int)EggGroups.Field], 0.7f, 19.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, completed: false)},
            {"Arcanine", new PokemonInfo(0059, [90, 110, 80, 100, 80, 95], [(int)TypeIndex.Fire], [new MoveLvl("FireBlast"), new MoveLvl("Crunch")], [(int)EggGroups.Field], 1.9f, 155.0f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, completed: false)},

            {"Poliwag", new PokemonInfo(0060, [40, 50, 40, 40, 40, 90], [(int)TypeIndex.Water], [new MoveLvl("Tackle"), new MoveLvl("WaterGun"), new MoveLvl("Hypnosis", 1), new MoveLvl("MudShot", 12), new MoveLvl("BubbleBeam", 18), new MoveLvl("Slam", 26), new MoveLvl("Earthquake", 36), new MoveLvl("HydroPump", 42), new MoveLvl("DoubleEdge", 54)], [(int)EggGroups.Water1], 0.6f, 12.4f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Poliwhirl", new PokemonInfo(0061, [65, 65, 65, 50, 50, 90], [(int)TypeIndex.Water], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("Hypnosis", 1), new MoveLvl("MudShot", 1), new MoveLvl("BubbleBeam", 1), new MoveLvl("Slam", 28), new MoveLvl("Earthquake", 40), new MoveLvl("HydroPump", 48), new MoveLvl("DoubleEdge", 66)], [(int)EggGroups.Water1], 1.0f, 20.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Poliwrath", new PokemonInfo(0062, [90, 95, 95, 70, 90, 70], [(int)TypeIndex.Water,(int)TypeIndex.Fighting], [new MoveLvl("BrickBreak"), new MoveLvl("Hypnosis", 1), new MoveLvl("MudShot", 1), new MoveLvl("BubbleBeam", 1), new MoveLvl("Slam", 1)], [(int)EggGroups.Water1], 1.3f, 54.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Abra", new PokemonInfo(0063, [25, 20, 15, 105, 55, 90], [(int)TypeIndex.Psychic], [new MoveLvl("Teleport")], [(int)EggGroups.HumanLike], 0.9f, 19.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"Kadabra", new PokemonInfo(0064, [40, 35, 30, 120, 70, 105], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion"), new MoveLvl("Teleport"), new MoveLvl("Psybeam", 24), new MoveLvl("Recover", 30), new MoveLvl("PsychoCut", 34), new MoveLvl("Psychic", 40), new MoveLvl("FutureSight", 45)], [(int)EggGroups.HumanLike], 1.3f, 56.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"Alakazam", new PokemonInfo(0065, [55, 50, 45, 135, 95, 120], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion", 1), new MoveLvl("Teleport", 1), new MoveLvl("Psybeam", 24), new MoveLvl("Recover", 30), new MoveLvl("PsychoCut", 34), new MoveLvl("Psychic", 40), new MoveLvl("FutureSight", 45)], [(int)EggGroups.HumanLike], 1.5f, 48.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "RollinMan")},

            {"Machop", new PokemonInfo(0066, [70, 80, 50, 35, 35, 35], [(int)TypeIndex.Fighting], [new MoveLvl("Tackle"), new MoveLvl("QuickAttack", 8), new MoveLvl("DoubleKick", 16), new MoveLvl("BrickBreak", 24), new MoveLvl("Earthquake", 32), new MoveLvl("DoubleEdge", 40), new MoveLvl("FocusPunch", 48)], [(int)EggGroups.HumanLike], 0.8f, 19.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Fiona")},
            {"Machoke", new PokemonInfo(0067, [80, 100, 70, 50, 60, 45], [(int)TypeIndex.Fighting], [new MoveLvl("Tackle", 1), new MoveLvl("QuickAttack", 8), new MoveLvl("DoubleKick", 16), new MoveLvl("BrickBreak", 24), new MoveLvl("Earthquake", 34), new MoveLvl("DoubleEdge", 46), new MoveLvl("FocusPunch", 58)], [(int)EggGroups.HumanLike], 1.5f, 70.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Fiona")},
            {"Machamp", new PokemonInfo(0068, [90, 130, 80, 65, 85, 55], [(int)TypeIndex.Fighting], [new MoveLvl("Harden"), new MoveLvl("Tackle", 1), new MoveLvl("QuickAttack", 8), new MoveLvl("DoubleKick", 16), new MoveLvl("BrickBreak", 24), new MoveLvl("Earthquake", 34), new MoveLvl("DoubleEdge", 46), new MoveLvl("FocusPunch", 58)], [(int)EggGroups.HumanLike], 1.6f, 130.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Fiona")},

            {"Bellsprout", new PokemonInfo(0069, [50, 75, 35, 70, 30, 40], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("VineWhip"), new MoveLvl("PoisonPowder", 12), new MoveLvl("ThunderWave", 17), new MoveLvl("Acid", 23), new MoveLvl("Crunch", 29), new MoveLvl("RazorLeaf", 39), new MoveLvl("SludgeBomb", 41), new MoveLvl("Slam", 47)], [(int)EggGroups.Grass], 0.7f, 4.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Weepinbell", new PokemonInfo(0070, [65, 90, 50, 85, 45, 55], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("VineWhip", 1), new MoveLvl("PoisonPowder", 12), new MoveLvl("ThunderWave", 17), new MoveLvl("Acid", 24), new MoveLvl("Crunch", 32), new MoveLvl("RazorLeaf", 44), new MoveLvl("SludgeBomb", 47), new MoveLvl("Slam", 54)], [(int)EggGroups.Grass], 1.0f, 6.4f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Victreebel", new PokemonInfo(0071, [80, 105, 65, 100, 70, 70], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("SludgeBomb"), new MoveLvl("PoisonSting", 1), new MoveLvl("RazorLeaf", 1), new MoveLvl("Slam", 1), new MoveLvl("LeafStorm", 32), new MoveLvl("LeafBlade", 44)], [(int)EggGroups.Grass], 1.7f, 15.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Tentacool", new PokemonInfo(0072, [40, 40, 35, 50, 100, 70], [(int)TypeIndex.Water,(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("WaterGun"), new MoveLvl("Acid", 4), new MoveLvl("Supersonic", 8), new MoveLvl("WaterPulse", 16), new MoveLvl("Screech", 20), new MoveLvl("BubbleBeam", 24), new MoveLvl("AcidArmor", 32), new MoveLvl("SludgeBomb", 40), new MoveLvl("HydroPump", 48)], [(int)EggGroups.Water3], 0.9f, 45.5f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "gotilies")},
            {"Tentacruel", new PokemonInfo(0073, [80, 70, 65, 80, 120, 100], [(int)TypeIndex.Water,(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("WaterGun"), new MoveLvl("Supersonic", 8), new MoveLvl("WaterPulse", 16), new MoveLvl("Screech", 20), new MoveLvl("BubbleBeam", 24), new MoveLvl("AcidArmor", 34), new MoveLvl("SludgeBomb", 46), new MoveLvl("HydroPump", 58)], [(int)EggGroups.Water3], 1.6f, 55.0f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, completed: false, artist: "gotilies")},

            {"Geodude", new PokemonInfo(0074, [40, 80, 100, 30, 30, 20], [(int)TypeIndex.Rock,(int)TypeIndex.Ground], [new MoveLvl("Tackle"), new MoveLvl("RockThrow", 6), new MoveLvl("Harden", 12), new MoveLvl("RockSlide", 18), new MoveLvl("SelfDestruct", 22), new MoveLvl("Dig", 26), new MoveLvl("Earthquake", 30), new MoveLvl("Explosion", 34), new MoveLvl("DoubleEdge", 38), new MoveLvl("StoneEdge", 42)], [(int)EggGroups.Mineral], 0.4f, 20.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"Graveler", new PokemonInfo(0075, [55, 95, 115, 45, 45, 35], [(int)TypeIndex.Rock,(int)TypeIndex.Ground], [new MoveLvl("Tackle", 1), new MoveLvl("RockThrow", 6), new MoveLvl("Harden", 12), new MoveLvl("RockSlide", 18), new MoveLvl("SelfDestruct", 24), new MoveLvl("Dig", 30), new MoveLvl("Earthquake", 36), new MoveLvl("Explosion", 42), new MoveLvl("DoubleEdge", 48), new MoveLvl("StoneEdge", 54)], [(int)EggGroups.Mineral], 1.0f, 105.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"Golem", new PokemonInfo(0076, [80, 120, 130, 55, 65, 45], [(int)TypeIndex.Rock,(int)TypeIndex.Ground], [new MoveLvl("Tackle", 1), new MoveLvl("RockThrow", 6), new MoveLvl("Harden", 12), new MoveLvl("RockSlide", 18), new MoveLvl("SelfDestruct", 24), new MoveLvl("Dig", 30), new MoveLvl("Earthquake", 36), new MoveLvl("Explosion", 42), new MoveLvl("DoubleEdge", 48), new MoveLvl("StoneEdge", 54)], [(int)EggGroups.Mineral], 1.4f, 300.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "RollinMan")},

            {"Ponyta", new PokemonInfo(0077, [50, 85, 55, 65, 65, 90], [(int)TypeIndex.Fire], [new MoveLvl("Ember")], [(int)EggGroups.Field], 1.0f, 30.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Rapidash", new PokemonInfo(0078, [65, 100, 70, 80, 80, 105], [(int)TypeIndex.Fire], [new MoveLvl("FlameWheel")], [(int)EggGroups.Field], 1.7f, 95.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Slowpoke", new PokemonInfo(0079, [90, 65, 65, 40, 40, 15], [(int)TypeIndex.Water,(int)TypeIndex.Psychic], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 6), new MoveLvl("Confusion", 12), new MoveLvl("WaterPulse", 18), new MoveLvl("TakeDown", 21), new MoveLvl("Amnesia", 27), new MoveLvl("Waterfall", 30), new MoveLvl("Psychic", 36), new MoveLvl("HydroPump", 42), new MoveLvl("HealPulse", 45)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 1.2f, 36.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Kerpi")},
            {"Slowbro", new PokemonInfo(0080, [95, 75, 110, 100, 80, 30], [(int)TypeIndex.Water,(int)TypeIndex.Psychic], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("Confusion", 12), new MoveLvl("WaterPulse", 18), new MoveLvl("TakeDown", 21), new MoveLvl("Amnesia", 27), new MoveLvl("Waterfall", 30), new MoveLvl("Psychic", 36), new MoveLvl("HydroPump", 46), new MoveLvl("HealPulse", 51)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 1.6f, 78.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            {"Magnemite", new PokemonInfo(0081, [25, 35, 70, 95, 55, 45], [(int)TypeIndex.Electric,(int)TypeIndex.Steel], [new MoveLvl("Tackle"), new MoveLvl("ThunderShock", 1), new MoveLvl("Supersonic", 4), new MoveLvl("ThunderWave", 8), new MoveLvl("ElectroBall", 12), new MoveLvl("SonicBoom", 15), new MoveLvl("Swift", 20), new MoveLvl("Screech", 24), new MoveLvl("FlashCannon", 28), new MoveLvl("Discharge", 36), new MoveLvl("Thunder", 44)], [(int)EggGroups.Mineral], 0.3f, 6.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Magneton", new PokemonInfo(0082, [50, 60, 95, 120, 70, 70], [(int)TypeIndex.Electric,(int)TypeIndex.Steel], [new MoveLvl("Thunderbolt"), new MoveLvl("Tackle", 1), new MoveLvl("ThunderShock", 1), new MoveLvl("Supersonic", 1), new MoveLvl("ThunderWave", 1), new MoveLvl("ElectroBall", 12), new MoveLvl("SonicBoom", 15), new MoveLvl("Swift", 20), new MoveLvl("Screech", 24), new MoveLvl("FlashCannon", 28), new MoveLvl("Discharge", 40), new MoveLvl("Thunder", 52)], [(int)EggGroups.Mineral], 1.0f, 60.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Farfetchd", new PokemonInfo(0083, [52, 90, 55, 58, 62, 60], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("Swift")], [(int)EggGroups.Flying, (int)EggGroups.Field], 0.8f, 15.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},

            {"Doduo", new PokemonInfo(0084, [35, 85, 45, 35, 35, 75], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("QuickAttack")], [(int)EggGroups.Flying], 1.4f, 39.2f, (int)StageIndex.Basic, completed: false)},
            {"Dodrio", new PokemonInfo(0085, [60, 110, 70, 60, 60, 110], [(int)TypeIndex.Normal,(int)TypeIndex.Flying], [new MoveLvl("WingAttack")], [(int)EggGroups.Flying], 1.8f, 85.2f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Seel", new PokemonInfo(0086, [65, 45, 55, 45, 70, 45], [(int)TypeIndex.Water], [new MoveLvl("WaterGun"), new MoveLvl("IceShard", 16), new MoveLvl("IceBeam", 47)], [(int)EggGroups.Water1, (int)EggGroups.Field], 1.1f, 90.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Dewgong", new PokemonInfo(0087, [90, 70, 80, 70, 95, 70], [(int)TypeIndex.Water,(int)TypeIndex.Ice], [new MoveLvl("IceFang"), new MoveLvl("IceShard", 16), new MoveLvl("IceBeam", 55)], [(int)EggGroups.Water1, (int)EggGroups.Field], 1.7f, 120.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Grimer", new PokemonInfo(0088, [80, 80, 50, 40, 50, 25], [(int)TypeIndex.Poison], [new MoveLvl("Tackle", 1), new MoveLvl("PoisonPowder", 1), new MoveLvl("Harden", 4), new MoveLvl("MudSlap", 7), new MoveLvl("Sludge", 15), new MoveLvl("MudShot", 18), new MoveLvl("DoubleTeam", 21), new MoveLvl("Toxic", 26), new MoveLvl("SludgeBomb", 29), new MoveLvl("Acid", 32), new MoveLvl("Screech", 37), new MoveLvl("AcidArmor", 43)], [(int)EggGroups.Amorphous], 0.9f, 30.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Kerpi")},
            {"Muk", new PokemonInfo(0089, [105, 105, 75, 65, 100, 50], [(int)TypeIndex.Poison], [new MoveLvl("Tackle", 1), new MoveLvl("PoisonPowder", 1), new MoveLvl("Harden", 1), new MoveLvl("MudSlap", 1), new MoveLvl("Sludge", 15), new MoveLvl("MudShot", 18), new MoveLvl("DoubleTeam", 21), new MoveLvl("Toxic", 26), new MoveLvl("SludgeBomb", 29), new MoveLvl("Acid", 32), new MoveLvl("Screech", 37), new MoveLvl("AcidArmor", 46)], [(int)EggGroups.Amorphous], 1.2f, 30.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            {"Shellder", new PokemonInfo(0090, [30, 65, 100, 45, 25, 40], [(int)TypeIndex.Water], [new MoveLvl("Tackle"), new MoveLvl("IceShard", 8), new MoveLvl("WaterGun", 12), new MoveLvl("Harden", 18), new MoveLvl("Supersonic", 20), new MoveLvl("BubbleBeam", 24), new MoveLvl("Slash", 32), new MoveLvl("IceBeam", 40), new MoveLvl("HydroPump", 48)], [(int)EggGroups.Water3], 0.3f, 4.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "Fiona")},
            {"Cloyster", new PokemonInfo(0091, [50, 95, 180, 85, 45, 70], [(int)TypeIndex.Water,(int)TypeIndex.Ice], [new MoveLvl("IceFang"), new MoveLvl("Tackle", 1), new MoveLvl("Supersonic", 1), new MoveLvl("IceShard", 8), new MoveLvl("WaterGun", 12), new MoveLvl("Harden", 18), new MoveLvl("BubbleBeam", 24), new MoveLvl("Slash", 32), new MoveLvl("IceBeam", 40), new MoveLvl("HydroPump", 48)], [(int)EggGroups.Water3], 1.5f, 132.5f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, artist: "Fiona")},

            {"Gastly", new PokemonInfo(0092, [30, 35, 30, 100, 35, 80], [(int)TypeIndex.Ghost,(int)TypeIndex.Poison], [new MoveLvl("ConfuseRay"), new MoveLvl("Hypnosis", 4), new MoveLvl("Confusion", 12), new MoveLvl("Hex", 20), new MoveLvl("NightShade", 28), new MoveLvl("Crunch", 34), new MoveLvl("ShadowBall", 40)], [(int)EggGroups.Amorphous], 1.3f, 0.1f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Haunter", new PokemonInfo(0093, [45, 50, 45, 115, 55, 95], [(int)TypeIndex.Ghost,(int)TypeIndex.Poison], [new MoveLvl("Toxic"), new MoveLvl("Hypnosis", 1), new MoveLvl("ConfuseRay", 1), new MoveLvl("Confusion", 12), new MoveLvl("Hex", 20), new MoveLvl("NightShade", 32), new MoveLvl("Crunch", 40), new MoveLvl("ShadowBall", 48)], [(int)EggGroups.Amorphous], 1.6f, 0.1f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Gengar", new PokemonInfo(0094, [60, 65, 60, 130, 75, 110], [(int)TypeIndex.Ghost,(int)TypeIndex.Poison], [new MoveLvl("Toxic", 1), new MoveLvl("Hypnosis", 1), new MoveLvl("ConfuseRay", 1), new MoveLvl("Confusion", 12), new MoveLvl("Hex", 20), new MoveLvl("NightShade", 32), new MoveLvl("Crunch", 40), new MoveLvl("ShadowBall", 48)], [(int)EggGroups.Amorphous], 1.5f, 40.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "RollinMan")},

            {"Onix", new PokemonInfo(0095, [35, 45, 160, 30, 45, 70], [(int)TypeIndex.Rock,(int)TypeIndex.Ground], [new MoveLvl("Tackle"), new MoveLvl("Harden"), new MoveLvl("RockThrow", 8), new MoveLvl("DragonBreath", 12), new MoveLvl("RockSlide", 20), new MoveLvl("Screech", 24), new MoveLvl("MudShot", 28), new MoveLvl("Slam", 36), new MoveLvl("Dig", 40), new MoveLvl("StoneEdge", 48), new MoveLvl("DoubleEdge", 56)], [(int)EggGroups.Mineral], 8.8f, 210.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Drowzee", new PokemonInfo(0096, [60, 48, 45, 43, 90, 42], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion")], [(int)EggGroups.HumanLike], 1.0f, 32.4f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Hypno", new PokemonInfo(0097, [85, 73, 70, 73, 115, 67], [(int)TypeIndex.Psychic], [new MoveLvl("Psybeam"), new MoveLvl("Psychic")], [(int)EggGroups.HumanLike], 1.6f, 75.6f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Krabby", new PokemonInfo(0098, [30, 105, 90, 25, 25, 50], [(int)TypeIndex.Water], [new MoveLvl("WaterGun"), new MoveLvl("Harden", 4), new MoveLvl("MudShot", 12), new MoveLvl("BubbleBeam", 20), new MoveLvl("Slash", 28), new MoveLvl("Slam", 36), new MoveLvl("Waterfall", 44)], [(int)EggGroups.Water3], 0.4f, 6.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},
            {"Kingler", new PokemonInfo(0099, [55, 130, 115, 50, 50, 75], [(int)TypeIndex.Water], [new MoveLvl("WaterGun"), new MoveLvl("Harden", 4), new MoveLvl("MudShot", 12), new MoveLvl("BubbleBeam", 20), new MoveLvl("Slash", 28), new MoveLvl("Slam", 38), new MoveLvl("Waterfall", 48)], [(int)EggGroups.Water3], 1.3f, 60.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Voltorb", new PokemonInfo(0100, [40, 30, 50, 55, 55, 100], [(int)TypeIndex.Electric], [new MoveLvl("Tackle"), new MoveLvl("Charge", 1), new MoveLvl("ThunderShock", 4), new MoveLvl("SonicBoom", 6), new MoveLvl("RockThrow", 11), new MoveLvl("Screech", 13), new MoveLvl("Swift", 16), new MoveLvl("ElectroBall", 22), new MoveLvl("SelfDestruct", 28), new MoveLvl("Thunderbolt", 32), new MoveLvl("Discharge", 37), new MoveLvl("Explosion", 41)], [(int)EggGroups.Mineral], 0.5f, 10.4f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Electrode", new PokemonInfo(0101, [60, 50, 70, 80, 80, 150], [(int)TypeIndex.Electric], [new MoveLvl("Tackle", 1), new MoveLvl("Charge", 1), new MoveLvl("ThunderShock", 1), new MoveLvl("SonicBoom", 6), new MoveLvl("RockThrow", 11), new MoveLvl("Screech", 13), new MoveLvl("Swift", 16), new MoveLvl("ElectroBall", 22), new MoveLvl("SelfDestruct", 28), new MoveLvl("Thunderbolt", 34), new MoveLvl("Discharge", 41), new MoveLvl("Explosion", 47)], [(int)EggGroups.Mineral], 1.2f, 66.6f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Exeggcute", new PokemonInfo(0102, [60, 40, 80, 60, 45, 40], [(int)TypeIndex.Grass,(int)TypeIndex.Psychic], [new MoveLvl("Absorb"), new MoveLvl("Confusion", 6), new MoveLvl("LeechSeed", 9), new MoveLvl("MegaDrain", 14), new MoveLvl("HealPulse", 22), new MoveLvl("BulletSeed", 30), new MoveLvl("GigaDrain", 38), new MoveLvl("Psychic", 46), new MoveLvl("SolarBeam", 52)], [(int)EggGroups.Grass], 0.4f, 2.5f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "Fiona")},
            {"Exeggutor", new PokemonInfo(0103, [95, 95, 85, 125, 75, 55], [(int)TypeIndex.Grass,(int)TypeIndex.Psychic], [new MoveLvl("MagicalLeaf"), new MoveLvl("Absorb", 1), new MoveLvl("LeechSeed", 1), new MoveLvl("Confusion", 6), new MoveLvl("MegaDrain", 14), new MoveLvl("HealPulse", 22), new MoveLvl("BulletSeed", 30), new MoveLvl("SeedBomb", 34), new MoveLvl("GigaDrain", 38), new MoveLvl("Psychic", 46), new MoveLvl("SolarBeam", 52)], [(int)EggGroups.Grass], 2.0f, 120.0f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, artist: "Fiona")},

            {"Cubone", new PokemonInfo(0104, [50, 50, 95, 40, 50, 35], [(int)TypeIndex.Ground], [new MoveLvl("MudSlap"), new MoveLvl("Tackle", 8), new MoveLvl("Slam", 16), new MoveLvl("Dig", 24), new MoveLvl("BoneRush", 29), new MoveLvl("Slash", 32), new MoveLvl("Bonemerang", 40), new MoveLvl("DoubleEdge", 44), new MoveLvl("Earthquake", 48)], [(int)EggGroups.Monster], 0.4f, 6.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},
            {"Marowak", new PokemonInfo(0105, [60, 80, 110, 50, 80, 45], [(int)TypeIndex.Ground], [new MoveLvl("MudSlap", 1), new MoveLvl("Tackle", 8), new MoveLvl("Slam", 16), new MoveLvl("Dig", 24), new MoveLvl("BoneRush", 31), new MoveLvl("Slash", 34), new MoveLvl("Bonemerang", 40), new MoveLvl("DoubleEdge", 44), new MoveLvl("Earthquake", 54)], [(int)EggGroups.Monster], 1.0f, 45.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Hitmonlee", new PokemonInfo(0106, [50, 120, 53, 35, 110, 87], [(int)TypeIndex.Fighting], [new MoveLvl("DoubleKick")], [(int)EggGroups.HumanLike], 1.5f, 49.8f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Hitmonchan", new PokemonInfo(0107, [50, 105, 79, 35, 110, 76], [(int)TypeIndex.Fighting], [new MoveLvl("DoubleKick"), new MoveLvl("FirePunch", 24), new MoveLvl("IcePunch", 24), new MoveLvl("ThunderPunch", 24)], [(int)EggGroups.HumanLike], 1.4f, 50.2f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},

            {"Lickitung", new PokemonInfo(0108, [90, 55, 75, 60, 75, 30], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("Supersonic", 12), new MoveLvl("TakeDown", 30), new MoveLvl("Screech", 42), new MoveLvl("Slam", 48)], [(int)EggGroups.Monster], 1.2f, 65.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},

            {"Koffing", new PokemonInfo(0109, [40, 65, 95, 60, 45, 35], [(int)TypeIndex.Poison], [new MoveLvl("Tackle"), new MoveLvl("PoisonPowder"), new MoveLvl("Smokescreen", 8), new MoveLvl("Crunch", 16), new MoveLvl("Sludge", 20), new MoveLvl("SelfDestruct", 24), new MoveLvl("SludgeBomb", 32), new MoveLvl("Toxic", 36), new MoveLvl("Explosion", 44)], [(int)EggGroups.Amorphous], 0.6f, 1.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Weezing", new PokemonInfo(0110, [65, 90, 120, 85, 70, 60], [(int)TypeIndex.Poison], [new MoveLvl("DoubleKick"), new MoveLvl("Tackle", 1), new MoveLvl("PoisonPowder", 1), new MoveLvl("Smokescreen", 8), new MoveLvl("Crunch", 16), new MoveLvl("Sludge", 20), new MoveLvl("SelfDestruct", 24), new MoveLvl("SludgeBomb", 32), new MoveLvl("Toxic", 38), new MoveLvl("Explosion", 50)], [(int)EggGroups.Amorphous], 1.2f, 9.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Rhyhorn", new PokemonInfo(0111, [80, 85, 95, 30, 30, 25], [(int)TypeIndex.Ground,(int)TypeIndex.Rock], [new MoveLvl("Tackle"), new MoveLvl("RockSlide", 25), new MoveLvl("DrillRun", 35), new MoveLvl("TakeDown", 40), new MoveLvl("Earthquake", 45), new MoveLvl("StoneEdge", 50)], [(int)EggGroups.Monster, (int)EggGroups.Field], 1.0f, 115.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "Dusk")},
            {"Rhydon", new PokemonInfo(0112, [105, 130, 120, 45, 45, 40], [(int)TypeIndex.Ground,(int)TypeIndex.Rock], [new MoveLvl("RockThrow"), new MoveLvl("RockSlide", 25), new MoveLvl("DrillRun", 35), new MoveLvl("TakeDown", 40), new MoveLvl("Earthquake", 47), new MoveLvl("StoneEdge", 54)], [(int)EggGroups.Monster, (int)EggGroups.Field], 1.9f, 120.0f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, artist: "Dusk")},

            {"Chansey", new PokemonInfo(0113, [250, 5, 5, 35, 105, 50], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("Swift"), new MoveLvl("Harden", 8), new MoveLvl("DoubleKick", 16), new MoveLvl("TakeDown", 24), new MoveLvl("HealPulse", 32), new MoveLvl("DoubleEdge", 40)], [(int)EggGroups.Fairy], 1.1f, 34.6f, (int)StageIndex.Basic, (int)ExpTypes.Fast, artist: "JACSMITH")},

            {"Tangela", new PokemonInfo(0114, [65, 55, 115, 100, 40, 60], [(int)TypeIndex.Grass], [new MoveLvl("VineWhip"), new MoveLvl("MegaDrain", 8) , new MoveLvl("PoisonPowder", 16), new MoveLvl("AncientPower", 24), new MoveLvl("GigaDrain", 32), new MoveLvl("Slam", 40), new MoveLvl("LeafStorm", 48)], [(int)EggGroups.Grass], 1.0f, 35.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Kangaskhan", new PokemonInfo(0115, [105, 95, 80, 40, 80, 90], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("Crunch", 36)], [(int)EggGroups.Monster], 2.2f, 80.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},

            {"Horsea", new PokemonInfo(0116, [30, 40, 70, 70, 25, 60], [(int)TypeIndex.Water], [new MoveLvl("Bubble")], [(int)EggGroups.Water1, (int)EggGroups.Dragon], 0.4f, 8.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Seadra", new PokemonInfo(0117, [55, 65, 95, 95, 45, 85], [(int)TypeIndex.Water], [new MoveLvl("HydroPump"), new MoveLvl("DragonBreath")], [(int)EggGroups.Water1, (int)EggGroups.Dragon], 1.2f, 25.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Goldeen", new PokemonInfo(0118, [45, 67, 60, 35, 50, 63], [(int)TypeIndex.Water], [new MoveLvl("BubbleBeam")], [(int)EggGroups.Water2], 0.6f, 15.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Seaking", new PokemonInfo(0119, [80, 92, 65, 65, 80, 68], [(int)TypeIndex.Water], [new MoveLvl("WaterPulse")], [(int)EggGroups.Water2], 1.3f, 39.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, completed: false)},

            {"Staryu", new PokemonInfo(0120, [30, 45, 55, 70, 55, 85], [(int)TypeIndex.Water], [new MoveLvl("Tackle"), new MoveLvl("Harden"), new MoveLvl("WaterGun", 4), new MoveLvl("ConfuseRay", 8), new MoveLvl("RapidSpin", 12), new MoveLvl("Swift", 20), new MoveLvl("Psybeam", 24), new MoveLvl("PowerGem", 36), new MoveLvl("Psychic", 40), new MoveLvl("Recover", 48), new MoveLvl("CosmicPower", 52), new MoveLvl("HydroPump", 56)], [(int)EggGroups.Water3], 0.8f, 34.5f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "JACSMITH")},
            {"Starmie", new PokemonInfo(0121, [60, 75, 85, 100, 85, 115], [(int)TypeIndex.Water,(int)TypeIndex.Psychic], [new MoveLvl("Psybeam")], [(int)EggGroups.Water3], 1.1f, 80.0f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, artist: "JACSMITH")},

            {"MrMime", new PokemonInfo(0122, [40, 45, 65, 100, 120, 90], [(int)TypeIndex.Psychic,(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("Confusion", 8), new MoveLvl("DoubleKick", 16), new MoveLvl("MagicalLeaf", 24), new MoveLvl("Psybeam", 32), new MoveLvl("Psychic", 40), new MoveLvl("HyperBeam", 50)], [(int)EggGroups.HumanLike], 1.3f, 54.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},
            {"Scyther", new PokemonInfo(0123, [70, 110, 80, 55, 80, 105], [(int)TypeIndex.Bug,(int)TypeIndex.Flying], [new MoveLvl("FuryCutter")], [(int)EggGroups.Bug], 1.5f, 56.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Jynx", new PokemonInfo(0124, [65, 50, 35, 115, 95, 95], [(int)TypeIndex.Ice,(int)TypeIndex.Psychic], [new MoveLvl("IceFang"), new MoveLvl("IcePunch", 28), new MoveLvl("Slam", 40), new MoveLvl("Blizzard", 58)], [(int)EggGroups.HumanLike], 1.4f, 40.6f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Electabuzz", new PokemonInfo(0125, [65, 83, 57, 95, 85, 105], [(int)TypeIndex.Electric], [new MoveLvl("Thunder"), new MoveLvl("ThunderShock", 1), new MoveLvl("Charge", 1), new MoveLvl("ShockWave", 16), new MoveLvl("Screech", 24), new MoveLvl("ThunderPunch", 28)], [(int)EggGroups.HumanLike], 1.1f, 30.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Magmar", new PokemonInfo(0126, [65, 95, 57, 100, 85, 93], [(int)TypeIndex.Fire], [new MoveLvl("FlameWheel"), new MoveLvl("FirePunch", 28)], [(int)EggGroups.HumanLike], 1.3f, 44.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},
            {"Pinsir", new PokemonInfo(0127, [65, 125, 100, 55, 70, 85], [(int)TypeIndex.Bug], [new MoveLvl("FuryCutter")], [(int)EggGroups.Bug], 1.5f, 55.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, completed: false)},
            {"Tauros", new PokemonInfo(0128, [75, 100, 95, 40, 70, 110], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("DoubleEdge")], [(int)EggGroups.Field], 1.4f, 88.4f, (int)StageIndex.Basic, (int)ExpTypes.Slow, completed: false)},

            {"Magikarp", new PokemonInfo(0129, [20, 10, 55, 15, 20, 80], [(int)TypeIndex.Water], [new MoveLvl("Splash"), new MoveLvl("Tackle", 15)], [(int)EggGroups.Water2, (int)EggGroups.Dragon], 0.9f, 10.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "RollinMan")},
            {"Gyarados", new PokemonInfo(0130, [95, 125, 79, 60, 100, 81], [(int)TypeIndex.Water,(int)TypeIndex.Flying], [new MoveLvl("Bite"), new MoveLvl("IceFang", 8), new MoveLvl("WaterPulse", 12), new MoveLvl("Waterfall", 18), new MoveLvl("Crunch", 24), new MoveLvl("AquaTail", 32), new MoveLvl("HydroPump", 42), new MoveLvl("DoubleEdge", 48), new MoveLvl("HyperBeam", 52)], [(int)EggGroups.Water2, (int)EggGroups.Dragon], 6.5f, 235.0f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, artist: "RollinMan")},

            {"Lapras", new PokemonInfo(0131, [130, 85, 80, 85, 95, 60], [(int)TypeIndex.Water,(int)TypeIndex.Ice], [new MoveLvl("WaterGun"), new MoveLvl("Harden", 12), new MoveLvl("IceShard", 20), new MoveLvl("ConfuseRay", 25), new MoveLvl("WaterPulse", 30), new MoveLvl("IceFang", 35), new MoveLvl("Slam", 40), new MoveLvl("IceBeam", 45), new MoveLvl("Waterfall", 50), new MoveLvl("HydroPump", 55), new MoveLvl("Blizzard", 60)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 2.5f, 220.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "Fiona")},
            {"Ditto", new PokemonInfo(0132, [48, 48, 48, 48, 48, 48], [(int)TypeIndex.Normal], [new MoveLvl("Swift")], [(int)EggGroups.Ditto], 0.3f, 4.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, completed: false)},

            {"Eevee", new PokemonInfo(0133, [55, 55, 50, 45, 65, 55], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("QuickAttack", 10), new MoveLvl("Swift", 20), new MoveLvl("Bite", 25), new MoveLvl("TakeDown", 40), new MoveLvl("DoubleEdge", 50)], [(int)EggGroups.Field], 0.3f, 6.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Vaporeon", new PokemonInfo(0134, [130, 65, 60, 110, 95, 65], [(int)TypeIndex.Water], [new MoveLvl("WaterGun"), new MoveLvl("Tackle", 1), new MoveLvl("Swift", 1), new MoveLvl("Bite", 1), new MoveLvl("TakeDown", 1), new MoveLvl("QuickAttack", 10), new MoveLvl("IceFang", 20), new MoveLvl("WaterPulse", 25), new MoveLvl("AuroraBeam", 30), new MoveLvl("AquaRing", 35), new MoveLvl("Waterfall", 40), new MoveLvl("AcidArmor", 45), new MoveLvl("HydroPump", 50)], [(int)EggGroups.Field], 1.0f, 29.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Jolteon", new PokemonInfo(0135, [65, 65, 60, 110, 95, 130], [(int)TypeIndex.Electric], [new MoveLvl("ThunderShock"), new MoveLvl("Tackle", 1), new MoveLvl("Swift", 1), new MoveLvl("Bite", 1), new MoveLvl("TakeDown", 1), new MoveLvl("DoubleEdge", 1), new MoveLvl("QuickAttack", 10), new MoveLvl("ThunderWave", 20), new MoveLvl("DoubleKick", 25), new MoveLvl("Thunderbolt", 30), new MoveLvl("PinMissile", 35), new MoveLvl("Discharge", 40), new MoveLvl("Agility", 45), new MoveLvl("Thunder", 50)], [(int)EggGroups.Field], 0.8f, 24.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Flareon", new PokemonInfo(0136, [65, 130, 60, 95, 110, 65], [(int)TypeIndex.Fire], [new MoveLvl("Ember"), new MoveLvl("Tackle", 1), new MoveLvl("Swift", 1), new MoveLvl("TakeDown", 1), new MoveLvl("QuickAttack", 10), new MoveLvl("Smokescreen", 20), new MoveLvl("Bite", 25), new MoveLvl("FlameWheel", 30), new MoveLvl("LavaPlume", 40), new MoveLvl("Overheat", 50)], [(int)EggGroups.Field], 0.9f, 25.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Porygon", new PokemonInfo(0137, [65, 60, 70, 85, 75, 40], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("ThunderWave", 8), new MoveLvl("ThunderShock", 15), new MoveLvl("Psybeam", 20), new MoveLvl("Agility", 30), new MoveLvl("Recover", 35), new MoveLvl("Discharge",40), new MoveLvl("DoubleEdge", 50), new MoveLvl("Thunder", 56)], [(int)EggGroups.Mineral], 0.8f, 36.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Fiona")},

            {"Omanyte", new PokemonInfo(0138, [35, 40, 100, 90, 55, 35], [(int)TypeIndex.Rock,(int)TypeIndex.Water], [new MoveLvl("WaterGun"), new MoveLvl("MudShot", 25), new MoveLvl("AncientPower", 30), new MoveLvl("RockSlide", 46), new MoveLvl("HydroPump", 60)], [(int)EggGroups.Water1, (int)EggGroups.Water3], 0.4f, 7.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "RollinMan")},
            {"Omastar", new PokemonInfo(0139, [70, 60, 125, 115, 70, 55], [(int)TypeIndex.Rock,(int)TypeIndex.Water], [new MoveLvl("Crunch"), new MoveLvl("WaterGun", 1), new MoveLvl("MudShot", 25), new MoveLvl("AncientPower", 30), new MoveLvl("RockSlide", 50), new MoveLvl("HydroPump", 70)], [(int)EggGroups.Water1, (int)EggGroups.Water3], 1.0f, 35.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "RollinMan")},

            {"Kabuto", new PokemonInfo(0140, [30, 80, 90, 55, 45, 55], [(int)TypeIndex.Rock,(int)TypeIndex.Water], [new MoveLvl("Harden"), new MoveLvl("Tackle", 5), new MoveLvl("WaterGun", 15), new MoveLvl("MudShot", 25), new MoveLvl("AncientPower", 30), new MoveLvl("GigaDrain", 45), new MoveLvl("Waterfall", 50)], [(int)EggGroups.Water1, (int)EggGroups.Water3], 0.5f, 11.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "RollinMan")},
            {"Kabutops", new PokemonInfo(0141, [60, 115, 105, 65, 70, 80], [(int)TypeIndex.Rock,(int)TypeIndex.Water], [new MoveLvl("Slash"), new MoveLvl("Harden", 1), new MoveLvl("Tackle", 5), new MoveLvl("WaterGun", 15), new MoveLvl("MudShot", 25), new MoveLvl("AncientPower", 30), new MoveLvl("GigaDrain", 49), new MoveLvl("Waterfall", 56)], [(int)EggGroups.Water1, (int)EggGroups.Water3], 1.3f, 40.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "RollinMan")},

            {"Aerodactyl", new PokemonInfo(0142, [80, 105, 65, 60, 75, 130], [(int)TypeIndex.Rock,(int)TypeIndex.Flying], [new MoveLvl("AncientPower"), new MoveLvl("Bite"), new MoveLvl("WingAttack", 10), new MoveLvl("RockSlide", 24), new MoveLvl("Crunch", 30), new MoveLvl("TakeDown", 40), new MoveLvl("Agility", 50), new MoveLvl("HyperBeam", 55)], [(int)EggGroups.Flying], 1.8f, 59.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "RollinMan")},
            
            {"Snorlax", new PokemonInfo(0143, [160, 110, 65, 65, 110, 30], [(int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("Crunch", 24), new MoveLvl("Slam", 34), new MoveLvl("DoubleEdge", 44)], [(int)EggGroups.Monster], 2.1f, 460.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, completed: false)},

            {"Articuno", new PokemonInfo(0144, [90, 85, 100, 95, 125, 85], [(int)TypeIndex.Ice,(int)TypeIndex.Flying], [new MoveLvl("Blizzard"), new MoveLvl("IceBeam")], [(int)EggGroups.NoEggs], 1.7f, 55.4f, (int)StageIndex.Basic, (int)ExpTypes.Slow, legendary: true, completed: false)},
            {"Zapdos", new PokemonInfo(0145, [90, 90, 85, 125, 90, 100], [(int)TypeIndex.Electric,(int)TypeIndex.Flying], [new MoveLvl("Thunder"), new MoveLvl("Thunderbolt")], [(int)EggGroups.NoEggs], 1.6f, 52.6f, (int)StageIndex.Basic, (int)ExpTypes.Slow, legendary: true, completed: false)},
            {"Moltres", new PokemonInfo(0146, [90, 100, 90, 125, 85, 90], [(int)TypeIndex.Fire,(int)TypeIndex.Flying], [new MoveLvl("LavaPlume"), new MoveLvl("Flamethrower")], [(int)EggGroups.NoEggs], 2.0f, 60.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, legendary: true, completed: false)},

            {"Dratini", new PokemonInfo(0147, [41, 64, 45, 50, 50, 50], [(int)TypeIndex.Dragon], [new MoveLvl("Tackle"), new MoveLvl("ThunderWave", 5), new MoveLvl("Gust", 10), new MoveLvl("DragonTail", 15), new MoveLvl("Agility", 20), new MoveLvl("Slam", 25), new MoveLvl("AquaTail", 31), new MoveLvl("WaterPulse", 35), new MoveLvl("DragonRush", 45), new MoveLvl("HyperBeam", 55)], [(int)EggGroups.Water1, (int)EggGroups.Dragon], 1.8f, 3.3f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "JACSMITH")},
            {"Dragonair", new PokemonInfo(0148, [61, 84, 65, 70, 70, 70], [(int)TypeIndex.Dragon], [new MoveLvl("Tackle", 1), new MoveLvl("ThunderWave", 5), new MoveLvl("Gust", 10), new MoveLvl("DragonTail", 15), new MoveLvl("Agility", 20), new MoveLvl("Slam", 25), new MoveLvl("AquaTail", 33), new MoveLvl("WaterPulse", 36), new MoveLvl("DragonRush", 48), new MoveLvl("HyperBeam", 60)], [(int)EggGroups.Water1, (int)EggGroups.Dragon], 4.0f, 16.5f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, artist: "JACSMITH")},
            {"Dragonite", new PokemonInfo(0149, [91, 134, 95, 100, 100, 80], [(int)TypeIndex.Dragon,(int)TypeIndex.Flying], [new MoveLvl("Hurricane"), new MoveLvl("Tackle", 1), new MoveLvl("FirePunch", 1), new MoveLvl("ThunderPunch", 1), new MoveLvl("ThunderWave", 5), new MoveLvl("Gust", 10), new MoveLvl("DragonTail", 15), new MoveLvl("Agility", 20), new MoveLvl("Slam", 25), new MoveLvl("AquaTail", 33), new MoveLvl("WaterPulse", 36), new MoveLvl("DragonRush", 48), new MoveLvl("ExtremeSpeed", 50), new MoveLvl("HyperBeam", 64)], [(int)EggGroups.Water1, (int)EggGroups.Dragon], 2.2f, 210.0f, (int)StageIndex.Stage2, (int)ExpTypes.Slow, artist: "JACSMITH")},

            {"Mewtwo", new PokemonInfo(0150, [106, 110, 90, 154, 90, 130], [(int)TypeIndex.Psychic], [new MoveLvl("Teleport", 1), new MoveLvl("Confusion", 1), new MoveLvl("Swift", 8), new MoveLvl("AncientPower", 16), new MoveLvl("PsychoCut", 24), new MoveLvl("CosmicPower", 32), new MoveLvl("ShadowBall", 40), new MoveLvl("Psychic", 48), new MoveLvl("Recover", 56)], [(int)EggGroups.NoEggs], 2.0f, 122.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, legendary: true, completed: false, artist: "Kerpi")},
            {"Mew", new PokemonInfo(0151, [100, 100, 100, 100, 100, 100], [(int)TypeIndex.Psychic], [new MoveLvl("Psychic")], [(int)EggGroups.NoEggs], 0.4f, 4.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, legendary: true, completed: false)},
            
            //Gen 2
            {"Chikorita", new PokemonInfo(0152, [45, 49, 65, 49, 65, 45], [(int)TypeIndex.Grass], [new MoveLvl("Tackle"), new MoveLvl("RazorLeaf", 6), new MoveLvl("PoisonPowder", 9), new MoveLvl("AquaRing", 17), new MoveLvl("MagicalLeaf", 20), new MoveLvl("LeechSeed", 23), new MoveLvl("Slam", 31), new MoveLvl("HealPulse", 39), new MoveLvl("GigaDrain", 42), new MoveLvl("SolarBeam", 45)], [(int)EggGroups.Monster, (int)EggGroups.Grass], 0.9f, 6.4f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Bayleef", new PokemonInfo(0153, [60, 62, 80, 63, 80, 60], [(int)TypeIndex.Grass], [new MoveLvl("Tackle", 1), new MoveLvl("RazorLeaf", 6), new MoveLvl("PoisonPowder", 9), new MoveLvl("AquaRing", 18), new MoveLvl("MagicalLeaf", 22), new MoveLvl("LeechSeed", 26), new MoveLvl("Slam", 36), new MoveLvl("HealPulse", 46), new MoveLvl("GigaDrain", 50), new MoveLvl("SolarBeam", 54)], [(int)EggGroups.Monster, (int)EggGroups.Grass], 1.2f, 15.8f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Meganium", new PokemonInfo(0154, [80, 82, 100, 83, 100, 80], [(int)TypeIndex.Grass], [new MoveLvl("LeafStorm"), new MoveLvl("Tackle", 1), new MoveLvl("RazorLeaf", 6), new MoveLvl("PoisonPowder", 9), new MoveLvl("AquaRing", 18), new MoveLvl("MagicalLeaf", 22), new MoveLvl("LeechSeed", 26), new MoveLvl("Slam", 40), new MoveLvl("HealPulse", 54), new MoveLvl("GigaDrain", 60), new MoveLvl("SolarBeam", 66), new MoveLvl("LeafBlade", 70)], [(int)EggGroups.Monster, (int)EggGroups.Grass], 1.8f, 100.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Cyndaquil", new PokemonInfo(0155, [39, 52, 43, 60, 50, 65], [(int)TypeIndex.Fire], [new MoveLvl("Tackle"), new MoveLvl("Smokescreen", 6), new MoveLvl("Ember", 10), new MoveLvl("FlameWheel", 19), new MoveLvl("FlameCharge", 28), new MoveLvl("Swift", 31), new MoveLvl("LavaPlume", 37), new MoveLvl("Flamethrower", 40), new MoveLvl("Overheat", 46), new MoveLvl("DoubleEdge", 55)], [(int)EggGroups.Field], 0.5f, 7.9f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Quilava", new PokemonInfo(0156, [58, 64, 58, 80, 65, 80], [(int)TypeIndex.Fire], [new MoveLvl("Tackle", 1), new MoveLvl("Smokescreen", 6), new MoveLvl("Ember", 10), new MoveLvl("FlameWheel", 20), new MoveLvl("Swift", 31), new MoveLvl("FlameCharge", 35), new MoveLvl("LavaPlume", 42), new MoveLvl("Flamethrower", 46), new MoveLvl("Overheat", 53), new MoveLvl("DoubleEdge", 64)], [(int)EggGroups.Field], 0.9f, 19.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Typhlosion", new PokemonInfo(0157, [78, 84, 78, 109, 85, 100], [(int)TypeIndex.Fire], [new MoveLvl("Tackle", 1), new MoveLvl("Smokescreen", 6), new MoveLvl("Ember", 10), new MoveLvl("FlameWheel", 20), new MoveLvl("Swift", 31), new MoveLvl("FlameCharge", 35), new MoveLvl("LavaPlume", 43), new MoveLvl("Flamethrower", 48), new MoveLvl("Overheat", 56), new MoveLvl("DoubleEdge", 69), new MoveLvl("FireBlast", 74)], [(int)EggGroups.Field], 1.7f, 79.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Totodile", new PokemonInfo(0158, [50, 65, 64, 44, 48, 43], [(int)TypeIndex.Water], [new MoveLvl("Tackle"), new MoveLvl("WaterGun", 6), new MoveLvl("Bite", 9), new MoveLvl("MudShot", 13), new MoveLvl("IceFang", 19), new MoveLvl("Crunch", 27), new MoveLvl("Slash", 34), new MoveLvl("Screech", 36), new MoveLvl("AquaTail", 41), new MoveLvl("Waterfall", 43), new MoveLvl("FocusPunch", 45), new MoveLvl("HydroPump", 50)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 0.6f, 9.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Croconaw", new PokemonInfo(0159, [65, 80, 80, 59, 63, 58], [(int)TypeIndex.Water], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 6), new MoveLvl("Bite", 13), new MoveLvl("MudShot", 15), new MoveLvl("IceFang", 21), new MoveLvl("Crunch", 30), new MoveLvl("Screech", 37), new MoveLvl("Slash", 39), new MoveLvl("AquaTail", 47), new MoveLvl("Waterfall", 48), new MoveLvl("FocusPunch", 50), new MoveLvl("HydroPump", 55)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 1.1f, 25.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"Feraligatr", new PokemonInfo(0160, [85, 105, 100, 79, 83, 78], [(int)TypeIndex.Water], [new MoveLvl("Tackle", 1), new MoveLvl("Agility", 1), new MoveLvl("WaterGun", 6), new MoveLvl("Bite", 13), new MoveLvl("MudShot", 15), new MoveLvl("IceFang", 21), new MoveLvl("Crunch", 32), new MoveLvl("Screech", 44), new MoveLvl("Slash", 45), new MoveLvl("Waterfall", 58), new MoveLvl("AquaTail", 59), new MoveLvl("FocusPunch", 65), new MoveLvl("HydroPump", 70)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 2.3f, 88.8f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},

            {"Sentret", new PokemonInfo(0161, [35, 46, 34, 35, 45, 20], [(int)TypeIndex.Normal], [new MoveLvl("QuickAttack"), new MoveLvl("Slam", 25), new MoveLvl("Amnesia", 36), new MoveLvl("DoubleEdge", 42)], [(int)EggGroups.Field], 0.8f, 6.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Kerpi")},
            {"Furret", new PokemonInfo(0162, [85, 76, 64, 45, 55, 90], [(int)TypeIndex.Normal], [new MoveLvl("QuickAttack"), new MoveLvl("Slam", 25), new MoveLvl("Amnesia", 36), new MoveLvl("DoubleEdge", 42)], [(int)EggGroups.Field], 0.8f, 6.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            {"Pichu", new PokemonInfo(0172, [20, 40, 15, 35, 35, 60], [(int)TypeIndex.Electric], [new MoveLvl("Tackle"), new MoveLvl("ThunderShock", 1), new MoveLvl("Thunderbolt", 12)], [(int)EggGroups.NoEggs], 0.3f, 2.0f, (int)StageIndex.Baby, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Cleffa", new PokemonInfo(0173, [50, 25, 28, 45, 55, 15], [(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("Harden", 8)], [(int)EggGroups.NoEggs], 0.3f, 3.0f, (int)StageIndex.Baby, (int)ExpTypes.Fast, artist: "Digibeast")},
            
            {"Igglybuff", new PokemonInfo(0174, [90, 30, 15, 40, 20, 15], [(int)TypeIndex.Normal,(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("Harden", 8)], [(int)EggGroups.NoEggs], 0.3f, 1.0f, (int)StageIndex.Baby, (int)ExpTypes.Fast, artist: "Digibeast")},

            {"Mareep", new PokemonInfo(0179, [55, 40, 40, 65, 45, 35], [(int)TypeIndex.Electric], [new MoveLvl("Tackle", 1), new MoveLvl("ThunderWave", 4), new MoveLvl("ThunderShock", 8), new MoveLvl("Charge", 15), new MoveLvl("TakeDown", 18), new MoveLvl("ElectroBall", 22), new MoveLvl("ConfuseRay", 25), new MoveLvl("PowerGem", 29), new MoveLvl("Discharge", 32), new MoveLvl("CottonGuard", 36), new MoveLvl("Thunder", 46)], [(int)EggGroups.Monster, (int)EggGroups.Field], 0.6f, 7.8f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Flaaffy", new PokemonInfo(0180, [70, 55, 55, 80, 60, 45], [(int)TypeIndex.Electric], [new MoveLvl("Tackle", 1), new MoveLvl("ThunderWave", 6), new MoveLvl("ThunderShock", 9), new MoveLvl("Charge", 16), new MoveLvl("TakeDown", 20), new MoveLvl("ElectroBall", 25), new MoveLvl("ConfuseRay", 29), new MoveLvl("PowerGem", 34), new MoveLvl("Discharge", 38), new MoveLvl("CottonGuard", 43), new MoveLvl("Thunder", 56)], [(int)EggGroups.Monster, (int)EggGroups.Field], 0.8f, 13.3f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Ampharos", new PokemonInfo(0181, [90, 75, 75, 115, 90, 55], [(int)TypeIndex.Electric], [new MoveLvl("ThunderPunch"), new MoveLvl("Tackle", 1), new MoveLvl("FirePunch", 1), new MoveLvl("ThunderShock", 1), new MoveLvl("ThunderWave", 1), new MoveLvl("Charge", 16), new MoveLvl("TakeDown", 20), new MoveLvl("ElectroBall", 25), new MoveLvl("ConfuseRay", 29), new MoveLvl("PowerGem", 35), new MoveLvl("Discharge", 40), new MoveLvl("CottonGuard", 46), new MoveLvl("Thunder", 62)], [(int)EggGroups.Monster, (int)EggGroups.Field], 1.4f, 61.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Kerpi")},

            {"Marill", new PokemonInfo(0183, [70, 20, 50, 20, 50, 40], [(int)TypeIndex.Water,(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("WaterGun", 1), new MoveLvl("BubbleBeam", 6), new MoveLvl("Slam", 12), new MoveLvl("AquaTail", 19), new MoveLvl("AquaRing", 24), new MoveLvl("HydroPump", 30), new MoveLvl("DoubleEdge", 33)], [(int)EggGroups.Fairy,(int)EggGroups.Water1], 0.4f, 8.5f, (int)StageIndex.Basic, (int)ExpTypes.Fast, artist: "JACSMITH")},
            {"Azumarill", new PokemonInfo(0184, [100, 50, 80, 60, 80, 50], [(int)TypeIndex.Water,(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("WaterGun", 1), new MoveLvl("BubbleBeam", 6), new MoveLvl("Slam", 12), new MoveLvl("AquaTail", 21), new MoveLvl("AquaRing", 30), new MoveLvl("HydroPump", 40), new MoveLvl("DoubleEdge", 45)], [(int)EggGroups.Fairy,(int)EggGroups.Water1], 0.8f, 28.5f, (int)StageIndex.Stage1, (int)ExpTypes.Fast, artist: "JACSMITH")},

            {"Sudowoodo", new PokemonInfo(0185, [70, 100, 115, 30, 65, 30], [(int)TypeIndex.Rock], [new MoveLvl("Tackle"), new MoveLvl("DoubleKick", 9), new MoveLvl("RockThrow", 14), new MoveLvl("RockSlide", 20), new MoveLvl("BrickBreak", 36), new MoveLvl("DoubleEdge", 44), new MoveLvl("StoneEdge", 48)], [(int)EggGroups.Mineral], 1.2f, 38.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            
            {"Hoppip", new PokemonInfo(0187, [35, 35, 40, 35, 55, 50], [(int)TypeIndex.Grass, (int)TypeIndex.Flying], [new MoveLvl("Tackle"), new MoveLvl("RazorLeaf", 6), new MoveLvl("PoisonPowder", 9), new MoveLvl("AquaRing", 17), new MoveLvl("MagicalLeaf", 20), new MoveLvl("LeechSeed", 23), new MoveLvl("Slam", 31), new MoveLvl("HealPulse", 39), new MoveLvl("SolarBeam", 45)], [(int)EggGroups.Fairy, (int)EggGroups.Grass], 0.4f, 0.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Skiploom", new PokemonInfo(0188, [55, 45, 50, 45, 65, 80], [(int)TypeIndex.Grass, (int)TypeIndex.Flying], [new MoveLvl("Tackle", 1), new MoveLvl("RazorLeaf", 6), new MoveLvl("PoisonPowder", 9), new MoveLvl("AquaRing", 18), new MoveLvl("MagicalLeaf", 22), new MoveLvl("LeechSeed", 26), new MoveLvl("Slam", 36), new MoveLvl("HealPulse", 46), new MoveLvl("SolarBeam", 54)], [(int)EggGroups.Fairy, (int)EggGroups.Grass], 0.6f, 1.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Jumpluff", new PokemonInfo(0189, [75, 55, 70, 55, 85, 110], [(int)TypeIndex.Grass, (int)TypeIndex.Flying], [new MoveLvl("LeafStorm"), new MoveLvl("Tackle", 1), new MoveLvl("RazorLeaf", 6), new MoveLvl("PoisonPowder", 9), new MoveLvl("AquaRing", 18), new MoveLvl("MagicalLeaf", 22), new MoveLvl("LeechSeed", 26), new MoveLvl("Slam", 40), new MoveLvl("HealPulse", 54), new MoveLvl("SolarBeam", 66), new MoveLvl("LeafBlade", 70)], [(int)EggGroups.Fairy, (int)EggGroups.Grass], 0.8f, 3.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Kerpi")},

            {"Wooper", new PokemonInfo(0194, [55, 45, 45, 25, 25, 15], [(int)TypeIndex.Water, (int)TypeIndex.Ground], [new MoveLvl("WaterGun", 1), new MoveLvl("MudShot", 8), new MoveLvl("TakeDown", 16), new MoveLvl("AquaTail", 24), new MoveLvl("Waterfall", 28), new MoveLvl("Amnesia", 32), new MoveLvl("Toxic", 36), new MoveLvl("Earthquake", 40)], [(int)EggGroups.Water1, (int)EggGroups.Field], 0.4f, 8.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Kerpi")},
            {"Quagsire", new PokemonInfo(0195, [95, 85, 85, 65, 65, 35], [(int)TypeIndex.Water, (int)TypeIndex.Ground], [new MoveLvl("WaterGun", 1), new MoveLvl("MudShot", 1), new MoveLvl("TakeDown", 16), new MoveLvl("AquaTail", 28), new MoveLvl("Waterfall", 34), new MoveLvl("Amnesia", 40), new MoveLvl("Toxic", 46), new MoveLvl("Earthquake", 52)], [(int)EggGroups.Water1, (int)EggGroups.Field], 1.4f, 75.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            {"Espeon", new PokemonInfo(0196, [65, 65, 60, 130, 95, 110], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion"), new MoveLvl("Tackle", 1), new MoveLvl("Bite", 1), new MoveLvl("TakeDown", 1), new MoveLvl("QuickAttack", 10), new MoveLvl("Swift", 20), new MoveLvl("Psybeam", 25), new MoveLvl("Psychic", 40), new MoveLvl("FutureSight", 50)], [(int)EggGroups.Field], 1.0f, 29.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Umbreon", new PokemonInfo(0197, [95, 65, 110, 60, 130, 65], [(int)TypeIndex.Dark], [new MoveLvl("Crunch"), new MoveLvl("Tackle", 1), new MoveLvl("Bite", 1), new MoveLvl("Swift", 1), new MoveLvl("TakeDown", 1), new MoveLvl("QuickAttack", 10), new MoveLvl("ConfuseRay", 20), new MoveLvl("Toxic", 25), new MoveLvl("Screech", 45)], [(int)EggGroups.Field], 1.0f, 29.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"Slowking", new PokemonInfo(0199, [85, 75, 80, 100, 110, 30], [(int)TypeIndex.Water, (int)TypeIndex.Psychic], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("PowerGem", 1), new MoveLvl("Confusion", 12), new MoveLvl("WaterPulse", 18), new MoveLvl("TakeDown", 21), new MoveLvl("Amnesia", 27), new MoveLvl("Waterfall", 30), new MoveLvl("Psychic", 36), new MoveLvl("HealPulse", 45)], [(int)EggGroups.Monster, (int)EggGroups.Water1], 2.0f, 79.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            {"Unown", new PokemonInfo(0201, [48, 72, 48, 72, 48, 48], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion", 1)], [(int)EggGroups.NoEggs], 0.5f, 5.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            
            {"Delibird", new PokemonInfo(0225, [45, 55, 45, 65, 45, 75], [(int)TypeIndex.Ice,(int)TypeIndex.Flying], [new MoveLvl("Tackle"), new MoveLvl("IceShard", 8), new MoveLvl("IceFang", 32), new MoveLvl("Blizzard", 50)], [(int)EggGroups.Field], 0.9f, 16.0f, (int)StageIndex.Basic, (int)ExpTypes.Fast, artist: "Kerpi")},
            //Gen 3
            {"Shroomish", new PokemonInfo(0285, [60, 40, 60, 40, 60, 35], [(int)TypeIndex.Grass], [new MoveLvl("Absorb", 1), new MoveLvl("Tackle", 1), new MoveLvl("LeechSeed", 8), new MoveLvl("MegaDrain", 12), new MoveLvl("TakeDown", 15), new MoveLvl("PoisonPowder", 19), new MoveLvl("GigaDrain", 26), new MoveLvl("Toxic", 33), new MoveLvl("SeedBomb", 36)], [(int)EggGroups.Grass], 0.4f, 4.5f, (int)StageIndex.Basic, (int)ExpTypes.Fluctuating, artist: "Kerpi")},
            {"Breloom", new PokemonInfo(0286, [60, 130, 80, 60, 60, 70], [(int)TypeIndex.Grass, (int)TypeIndex.Fighting], [new MoveLvl("DoubleKick"), new MoveLvl("PoisonPowder", 1), new MoveLvl("Toxic", 1), new MoveLvl("Absorb", 1), new MoveLvl("Tackle", 1), new MoveLvl("LeechSeed", 1), new MoveLvl("MegaDrain", 12), new MoveLvl("TakeDown", 15), new MoveLvl("BrickBreak", 39), new MoveLvl("SeedBomb", 44), new MoveLvl("FocusPunch", 55)], [(int)EggGroups.Grass, (int)EggGroups.Fairy], 1.2f, 39.2f, (int)StageIndex.Stage1, (int)ExpTypes.Fluctuating, artist: "Kerpi")},

            {"Azurill", new PokemonInfo(0298, [50, 20, 40, 20, 40, 20], [(int)TypeIndex.Normal,(int)TypeIndex.Fairy], [new MoveLvl("Tackle", 1), new MoveLvl("WaterGun", 1), new MoveLvl("Splash", 1), new MoveLvl("BubbleBeam", 6), new MoveLvl("Slam", 12)], [(int)EggGroups.NoEggs], 0.2f, 2.0f, (int)StageIndex.Baby, (int)ExpTypes.Fast, artist: "JACSMITH")},
            
            {"Mawile", new PokemonInfo(0303, [50, 85, 85, 55, 55, 50], [(int)TypeIndex.Steel,(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("Bite", 12), new MoveLvl("Harden", 20), new MoveLvl("Crunch", 28), new MoveLvl("FlashCannon", 36), new MoveLvl("DoubleEdge", 44)], [(int)EggGroups.HumanLike], 0.6f, 11.5f, (int)StageIndex.Basic, (int)ExpTypes.Fast, artist: "Fiona")},
            
            {"Castform", new PokemonInfo(0351, [70, 70, 70, 70, 70, 70], [(int)TypeIndex.Normal], [new MoveLvl("Tackle", 1), new MoveLvl("Ember", 10), new MoveLvl("WaterGun", 10), new MoveLvl("IceShard", 6)/*Should be PowderSnow once added*/, new MoveLvl("Blizzard", 35), new MoveLvl("FireBlast", 35), new MoveLvl("HydroPump", 35), new MoveLvl("Hurricane", 45)], [(int)EggGroups.NoEggs], 0.2f, 2.0f, (int)StageIndex.Baby, (int)ExpTypes.Fast, artist: "Kerpi")},
            //Gen 4
            {"Cranidos", new PokemonInfo(0408, [67, 125, 40, 30, 30, 58], [(int)TypeIndex.Rock], [new MoveLvl("Tackle"), new MoveLvl("Harden", 8), new MoveLvl("TakeDown", 15), new MoveLvl("Bite", 16), new MoveLvl("Slam", 22), new MoveLvl("AncientPower", 28), new MoveLvl("PsychoCut", 35), new MoveLvl("DoubleEdge", 40), new MoveLvl("Screech", 42), new MoveLvl("StoneEdge", 45)], [(int)EggGroups.Monster], 0.9f, 31.5f, (int)StageIndex.Basic, (int)ExpTypes.Erratic, artist: "Digibeast")},
            {"Rampardos", new PokemonInfo(0409, [97, 165, 60, 65, 50, 58], [(int)TypeIndex.Rock], [new MoveLvl("Crunch"), new MoveLvl("Tackle", 1), new MoveLvl("Harden", 8), new MoveLvl("TakeDown", 15), new MoveLvl("Bite", 16), new MoveLvl("Slam", 22), new MoveLvl("AncientPower", 28), new MoveLvl("PsychoCut", 38), new MoveLvl("DoubleEdge", 46), new MoveLvl("Screech", 51), new MoveLvl("StoneEdge", 54)], [(int)EggGroups.Monster], 1.6f, 102.5f, (int)StageIndex.Stage1, (int)ExpTypes.Erratic, artist: "Digibeast")},

            {"Combee", new PokemonInfo(0415, [30, 30, 42, 30, 42, 70], [(int)TypeIndex.Bug, (int)TypeIndex.Flying], [new MoveLvl("Gust", 1)], [(int)EggGroups.Bug], 0.3f, 5.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Gosper Curve")},
            {"Vespiquen", new PokemonInfo(0416, [70, 80, 102, 80, 102, 40], [(int)TypeIndex.Bug, (int)TypeIndex.Flying], [new MoveLvl("Slash"), new MoveLvl("Gust", 1), new MoveLvl("PoisonSting", 1), new MoveLvl("ConfuseRay", 1), new MoveLvl("FuryCutter", 4), new MoveLvl("PinMissile", 16), new MoveLvl("AirSlash", 28), new MoveLvl("PowerGem", 32), new MoveLvl("Toxic", 36)], [(int)EggGroups.Bug], 1.2f, 38.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Gosper Curve")},

            {"MimeJr", new PokemonInfo(0439, [20, 25, 45, 70, 90, 60], [(int)TypeIndex.Psychic, (int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("ConfuseRay", 1), new MoveLvl("Confusion", 8)], [(int)EggGroups.NoEggs], 0.6f, 13.0f, (int)StageIndex.Baby, (int)ExpTypes.MediumFast, artist: "Fiona")},
            
            {"Magnezone", new PokemonInfo(0462, [70, 70, 115, 130, 90, 60], [(int)TypeIndex.Electric,(int)TypeIndex.Steel], [new MoveLvl("Thunderbolt"), new MoveLvl("Tackle", 1), new MoveLvl("ConfuseRay", 1), new MoveLvl("ThunderWave", 1), new MoveLvl("ElectroBall", 12), new MoveLvl("Swift", 20), new MoveLvl("Screech", 24), new MoveLvl("FlashCannon", 28), new MoveLvl("Discharge", 40), new MoveLvl("Thunder", 52)], [(int)EggGroups.Mineral], 1.2f, 180.0f, (int)StageIndex.Stage2, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Lickilicky", new PokemonInfo(0463, [110, 85, 95, 80, 95, 50], [(int)TypeIndex.Normal], [new MoveLvl("Tackle", 1), new MoveLvl("Supersonic", 1), new MoveLvl("DoubleEdge", 25)], [(int)EggGroups.Monster], 1.7f, 140.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            {"Rotom", new PokemonInfo(0479, [50, 50, 77, 95, 77, 91], [(int)TypeIndex.Electric,(int)TypeIndex.Ghost], [new MoveLvl("DoubleTeam", 1), new MoveLvl("ThunderShock", 5), new MoveLvl("ConfuseRay", 10), new MoveLvl("Charge", 15), new MoveLvl("ElectroBall", 20), new MoveLvl("ThunderWave", 25), new MoveLvl("ShockWave", 30), new MoveLvl("Hex", 35), new MoveLvl("Swift", 40), new MoveLvl("Thunderbolt", 45), new MoveLvl("Discharge", 50)], [(int)EggGroups.Amorphous], 0.3f, 0.3f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            //Gen 5
            {"Venipede", new PokemonInfo(0543, [30, 45, 59, 30, 39, 57], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("PoisonSting", 1), new MoveLvl("Screech", 16), new MoveLvl("PinMissile", 20), new MoveLvl("TakeDown", 24), new MoveLvl("Toxic", 36), new MoveLvl("DoubleEdge", 52)], [(int)EggGroups.Bug], 0.4f, 5.3f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Whirlipede", new PokemonInfo(0544, [40, 55, 99, 40, 79, 47], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("PoisonSting", 1), new MoveLvl("Screech", 16), new MoveLvl("PinMissile", 20), new MoveLvl("TakeDown", 24), new MoveLvl("Toxic", 36), new MoveLvl("DoubleEdge", 52)], [(int)EggGroups.Bug], 1.2f, 58.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Scolipede", new PokemonInfo(0545, [60, 100, 89, 55, 69, 112], [(int)TypeIndex.Bug,(int)TypeIndex.Poison], [new MoveLvl("PoisonSting", 1), new MoveLvl("Screech", 16), new MoveLvl("PinMissile", 20), new MoveLvl("TakeDown", 24), new MoveLvl("Toxic", 36), new MoveLvl("DoubleEdge", 52)], [(int)EggGroups.Bug], 2.5f, 200.5f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            
            {"Solosis", new PokemonInfo(0577, [45, 30, 40, 105, 50, 20], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion", 1), new MoveLvl("AquaRing", 4), new MoveLvl("Psybeam", 12), new MoveLvl("PsychoCut", 20), new MoveLvl("Swift", 24), new MoveLvl("Psychic", 36), new MoveLvl("FutureSight", 44)], [(int)EggGroups.Monster], 0.3f, 1.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Duosion", new PokemonInfo(0578, [65, 40, 50, 125, 60, 30], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion", 1), new MoveLvl("AquaRing", 4), new MoveLvl("Psybeam", 12), new MoveLvl("PsychoCut", 20), new MoveLvl("Swift", 24), new MoveLvl("Psychic", 40), new MoveLvl("FutureSight", 52)], [(int)EggGroups.Monster], 0.6f, 8.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Reuniclus", new PokemonInfo(0579, [110, 65, 75, 125, 85, 30], [(int)TypeIndex.Psychic], [new MoveLvl("Confusion", 1), new MoveLvl("AquaRing", 4), new MoveLvl("Psybeam", 12), new MoveLvl("PsychoCut", 20), new MoveLvl("Swift", 24), new MoveLvl("Psychic", 40), new MoveLvl("FutureSight", 56)], [(int)EggGroups.Monster], 1.0f, 21.1f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Kerpi")},

            {"Joltik", new PokemonInfo(0595, [50, 47, 50, 57, 50, 65], [(int)TypeIndex.Bug,(int)TypeIndex.Electric], [new MoveLvl("FuryCutter"), new MoveLvl("StringShot", 8), new MoveLvl("ThunderWave", 16), new MoveLvl("ElectroBall", 20), new MoveLvl("Agility", 24), new MoveLvl("Crunch", 26), new MoveLvl("Slash", 32), new MoveLvl("Discharge", 37), new MoveLvl("Screech", 40), new MoveLvl("PinMissile", 44)], [(int)EggGroups.Bug], 0.1f, 0.6f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"Galvantula", new PokemonInfo(0596, [70, 77, 60, 97, 60, 108], [(int)TypeIndex.Bug,(int)TypeIndex.Electric], [new MoveLvl("FuryCutter", 1), new MoveLvl("StringShot", 8), new MoveLvl("ThunderWave", 16), new MoveLvl("ElectroBall", 20), new MoveLvl("Agility", 24), new MoveLvl("Crunch", 26), new MoveLvl("Slash", 32), new MoveLvl("Discharge", 39), new MoveLvl("Screech", 44), new MoveLvl("PinMissile", 50)], [(int)EggGroups.Bug], 0.8f, 14.3f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            
            {"Litwick", new PokemonInfo(0607, [50, 30, 55, 65, 50, 20], [(int)TypeIndex.Ghost,(int)TypeIndex.Fire], [new MoveLvl("Smokescreen", 1), new MoveLvl("Ember", 4), new MoveLvl("ConfuseRay", 12), new MoveLvl("AcidArmor", 16), new MoveLvl("Hex", 20), new MoveLvl("Flamethrower", 28), new MoveLvl("ShadowBall", 32), new MoveLvl("NightShade", 36), new MoveLvl("FlameWheel", 38), new MoveLvl("Overheat", 52)], [(int)EggGroups.Amorphous], 0.3f, 3.1f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Lampent", new PokemonInfo(0608, [60, 40, 60, 95, 60, 55], [(int)TypeIndex.Ghost,(int)TypeIndex.Fire], [new MoveLvl("Ember", 1), new MoveLvl("Smokescreen", 1), new MoveLvl("ConfuseRay", 12), new MoveLvl("AcidArmor", 16), new MoveLvl("Hex", 20), new MoveLvl("Flamethrower", 28), new MoveLvl("ShadowBall", 32), new MoveLvl("NightShade", 36), new MoveLvl("FlameWheel", 38), new MoveLvl("Overheat", 52)], [(int)EggGroups.Amorphous], 0.6f, 13.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"Chandelure", new PokemonInfo(0609, [60, 55, 90, 145, 90, 80], [(int)TypeIndex.Ghost,(int)TypeIndex.Fire], [new MoveLvl("Ember", 1), new MoveLvl("Smokescreen", 1), new MoveLvl("ConfuseRay", 12), new MoveLvl("AcidArmor", 16), new MoveLvl("Hex", 20), new MoveLvl("Flamethrower", 28), new MoveLvl("ShadowBall", 32), new MoveLvl("NightShade", 36), new MoveLvl("FlameWheel", 38), new MoveLvl("Overheat", 52)], [(int)EggGroups.Amorphous], 1.0f, 34.3f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Kerpi")},

            //Gen 7
            {"Zeraora", new PokemonInfo(0807, [88, 112, 75, 102, 80, 143], [(int)TypeIndex.Electric], [new MoveLvl("Thunderbolt")], [(int)EggGroups.NoEggs], 1.5f, 44.5f, (int)StageIndex.Basic, (int)ExpTypes.Slow, legendary: true, completed: false)},
            
            //Gen 9
            {"Tinkatink", new PokemonInfo(0957, [50, 45, 45, 35, 64, 58], [(int)TypeIndex.Fairy], [new MoveLvl("Tackle"), new MoveLvl("RockThrow", 10), new MoveLvl("Screech", 20), new MoveLvl("FlashCannon", 31)], [(int)EggGroups.Fairy], 0.4f, 8.9f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Dusk")},
            {"Tinkatuff", new PokemonInfo(0958, [65, 55, 55, 45, 82, 78], [(int)TypeIndex.Fairy,(int)TypeIndex.Steel], [new MoveLvl("Tackle"), new MoveLvl("RockThrow", 10), new MoveLvl("Screech", 20), new MoveLvl("FlashCannon", 31)], [(int)EggGroups.Fairy], 0.7f, 59.1f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Dusk")},
            {"Tinkaton", new PokemonInfo(0959, [85, 75, 77, 70, 105, 94], [(int)TypeIndex.Fairy,(int)TypeIndex.Steel], [new MoveLvl("Tackle"), new MoveLvl("RockThrow", 10), new MoveLvl("Screech", 20), new MoveLvl("FlashCannon", 31)], [(int)EggGroups.Fairy], 0.7f, 112.8f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Dusk")},
            {"Orthworm", new PokemonInfo(0968, [70, 85, 145, 60, 55, 65], [(int)TypeIndex.Steel], [new MoveLvl("Tackle", 1), new MoveLvl("Harden", 1), new MoveLvl("MudSlap", 7), new MoveLvl("TakeDown", 26), new MoveLvl("Dig", 30), new MoveLvl("Earthquake", 47)], [(int)EggGroups.Field], 2.5f, 310.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, completed: false, artist: "JACSMITH")},
            {"Clodsire", new PokemonInfo(0980, [130, 75, 60, 45, 100, 20], [(int)TypeIndex.Poison, (int)TypeIndex.Ground], [new MoveLvl("WaterGun", 1), new MoveLvl("PoisonSting", 1), new MoveLvl("MudShot", 8), new MoveLvl("PoisonTail", 12), new MoveLvl("Slam", 16), new MoveLvl("Toxic", 40), new MoveLvl("Earthquake", 48)], [(int)EggGroups.Water1, (int)EggGroups.Field], 1.8f, 223.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            //Megas
            {"VenusaurMega", new PokemonInfo(0003, [80, 100, 123, 122, 120, 80], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("Earthquake")], [(int)EggGroups.NoEggs], 2.4f, 155.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"CharizardMegaX", new PokemonInfo(0006, [78, 130, 111, 130, 85, 100], [(int)TypeIndex.Fire,(int)TypeIndex.Dragon], [new MoveLvl("DragonRush")], [(int)EggGroups.NoEggs], 1.7f, 110.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"CharizardMegaY", new PokemonInfo(0006, [78, 104, 78, 159, 115, 100], [(int)TypeIndex.Fire,(int)TypeIndex.Flying], [new MoveLvl("SolarBeam")], [(int)EggGroups.NoEggs], 1.7f, 100.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"BlastoiseMega", new PokemonInfo(0009, [79, 103, 120, 135, 115, 78], [(int)TypeIndex.Water], [new MoveLvl("FocusPunch")], [(int)EggGroups.NoEggs], 1.6f, 101.1f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"AlakazamMega", new PokemonInfo(0065, [55, 50, 65, 175, 95, 150], [(int)TypeIndex.Psychic], [new MoveLvl("ShadowBall")], [(int)EggGroups.NoEggs], 1.2f, 48.0f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "RollinMan")},
            {"VictreebelMega", new PokemonInfo(0071, [80, 125, 85, 135, 95, 70], [(int)TypeIndex.Grass,(int)TypeIndex.Poison], [new MoveLvl("SludgeBomb")], [(int)EggGroups.NoEggs], 4.5f, 125.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"SlowbroMega", new PokemonInfo(0080, [95, 75, 180, 130, 80, 30], [(int)TypeIndex.Water,(int)TypeIndex.Psychic], [new MoveLvl("FutureSight")], [(int)EggGroups.Monster, (int)EggGroups.Water1], 1.6f, 78.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Kerpi")},
            {"GengarMega", new PokemonInfo(0094, [60, 65, 80, 170, 95, 130], [(int)TypeIndex.Ghost,(int)TypeIndex.Poison], [new MoveLvl("Psychic")], [(int)EggGroups.NoEggs], 1.4f, 40.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "JACSMITH")},
            {"GyaradosMega", new PokemonInfo(0130, [95, 155, 109, 70, 130, 81], [(int)TypeIndex.Water,(int)TypeIndex.Dark], [new MoveLvl("DragonRush")], [(int)EggGroups.NoEggs], 6.5f, 305.0f, (int)StageIndex.Mega, (int)ExpTypes.Slow, artist: "RollinMan")},
            {"DragoniteMega", new PokemonInfo(0149, [91, 124, 115, 145, 125, 100], [(int)TypeIndex.Dragon,(int)TypeIndex.Flying], [new MoveLvl("AirSlash")], [(int)EggGroups.NoEggs], 2.2f, 290.0f, (int)StageIndex.Mega, (int)ExpTypes.Slow, artist: "JACSMITH")},
            {"AmpharosMega", new PokemonInfo(0181, [90, 95, 105, 165, 110, 45], [(int)TypeIndex.Electric, (int)TypeIndex.Dragon], [new MoveLvl("Discharge")], [(int)EggGroups.NoEggs], 1.4f, 61.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"ScolipedeMega", new PokemonInfo(0545, [60, 140, 149, 75, 99, 62], [(int)TypeIndex.Bug, (int)TypeIndex.Poison], [new MoveLvl("SludgeBomb")], [(int)EggGroups.NoEggs], 3.2f, 230.5f, (int)StageIndex.Mega, (int)ExpTypes.MediumSlow, artist: "Kerpi")},

            //Alolan Regional Forms
            {"AlolanRattata", new PokemonInfo(0019, [30, 56, 35, 25, 35, 72], [(int)TypeIndex.Dark, (int)TypeIndex.Normal], [new MoveLvl("Tackle"), new MoveLvl("Bite", 4), new MoveLvl("QuickAttack", 10), new MoveLvl("HyperFang", 16), new MoveLvl("Crunch", 22), new MoveLvl("IcePunch", 24), new MoveLvl("DoubleEdge", 31)], [(int)EggGroups.Field], 0.3f, 3.8f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"AlolanRaticate", new PokemonInfo(0020, [75, 71, 70, 40, 80, 77], [(int)TypeIndex.Dark, (int)TypeIndex.Normal], [new MoveLvl("Tackle", 1), new MoveLvl("QuickAttack", 4), new MoveLvl("Bite", 10), new MoveLvl("HyperFang", 16), new MoveLvl("Crunch", 24), new MoveLvl("DoubleEdge", 39)], [(int)EggGroups.Field], 0.7f, 25.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            {"AlolanSandshrew", new PokemonInfo(0027, [50, 75, 90, 10, 35, 40], [(int)TypeIndex.Ice, (int)TypeIndex.Steel], [new MoveLvl("Tackle", 1), new MoveLvl("Harden", 6), new MoveLvl("IceShard", 12), new MoveLvl("FuryCutter", 18), new MoveLvl("Swift", 24), new MoveLvl("Slash", 30), new MoveLvl("FlashCannon", 36), new MoveLvl("Blizzard", 42)], [(int)EggGroups.Field], 0.7f, 40.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Digibeast")},
            {"AlolanSandslash", new PokemonInfo(0028, [75, 100, 120, 25, 65, 65], [(int)TypeIndex.Ice, (int)TypeIndex.Steel], [new MoveLvl("IceFang"), new MoveLvl("Tackle", 1), new MoveLvl("Harden", 6), new MoveLvl("IceShard", 12), new MoveLvl("FuryCutter", 18), new MoveLvl("Swift", 24), new MoveLvl("Slash", 30), new MoveLvl("FlashCannon", 36), new MoveLvl("Blizzard", 42)], [(int)EggGroups.Field], 1.2f, 55.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "Digibeast")},

            {"AlolanDiglett", new PokemonInfo(0050, [10, 55, 30, 35, 45, 90], [(int)TypeIndex.Ground,(int)TypeIndex.Steel], [new MoveLvl("Tackle"), new MoveLvl("MudSlap", 12), new MoveLvl("Dig", 32), new MoveLvl("Earthquake", 40)], [(int)EggGroups.Field], 0.2f, 0.8f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"AlolanDugtrio", new PokemonInfo(0051, [35, 100, 60, 50, 70, 110], [(int)TypeIndex.Ground,(int)TypeIndex.Steel], [new MoveLvl("Tackle", 1), new MoveLvl("MudSlap", 9), new MoveLvl("Dig", 17), new MoveLvl("RockThrow", 25), new MoveLvl("Slash", 37), new MoveLvl("Earthquake", 49)], [(int)EggGroups.Field], 0.7f, 33.3f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},

            //Hisuian Regional Forms
            {"HisuianVoltorb", new PokemonInfo(0100, [40, 30, 50, 55, 55, 100], [(int)TypeIndex.Electric,(int)TypeIndex.Grass], [new MoveLvl("Tackle", 1), new MoveLvl("Charge", 1), new MoveLvl("ThunderShock", 4), new MoveLvl("BulletSeed", 9), new MoveLvl("RockThrow", 11), new MoveLvl("Screech", 13), new MoveLvl("Swift", 16), new MoveLvl("ElectroBall", 22), new MoveLvl("SelfDestruct", 26), new MoveLvl("EnergyBall", 29), new MoveLvl("SeedBomb", 34), new MoveLvl("Discharge", 34), new MoveLvl("Explosion", 41), new MoveLvl("RapidSpin", 46), new MoveLvl("LeafStorm", 50)], [(int)EggGroups.Mineral], 0.5f, 13.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            {"HisuianElectrode", new PokemonInfo(0101, [60, 50, 70, 80, 80, 150], [(int)TypeIndex.Electric,(int)TypeIndex.Grass], [new MoveLvl("SolarBeam"), new MoveLvl("Tackle", 1), new MoveLvl("Charge", 1), new MoveLvl("ThunderShock", 4), new MoveLvl("BulletSeed", 9), new MoveLvl("RockThrow", 11), new MoveLvl("Screech", 13), new MoveLvl("Swift", 16), new MoveLvl("ElectroBall", 22), new MoveLvl("SelfDestruct", 26), new MoveLvl("EnergyBall", 29), new MoveLvl("SeedBomb", 34), new MoveLvl("Discharge", 34), new MoveLvl("Explosion", 41), new MoveLvl("RapidSpin", 46), new MoveLvl("LeafStorm", 50)], [(int)EggGroups.Mineral], 1.2f, 71.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "JACSMITH")},
            
            //Paldean Regional Forms
            {"PaldeanWooper", new PokemonInfo(0194, [55, 45, 45, 25, 25, 15], [(int)TypeIndex.Poison, (int)TypeIndex.Ground], [new MoveLvl("WaterGun", 1), new MoveLvl("MudShot", 8), new MoveLvl("TakeDown", 16), new MoveLvl("AquaTail", 24), new MoveLvl("Waterfall", 28), new MoveLvl("Amnesia", 32), new MoveLvl("Toxic", 36), new MoveLvl("Earthquake", 40)], [(int)EggGroups.Water1, (int)EggGroups.Field], 0.4f, 11.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "Kerpi")},

            //Terrarian Regional Forms
            {"TerrarianOmanyte", new PokemonInfo(0138, [35, 40, 100, 90, 55, 35], [(int)TypeIndex.Water,(int)TypeIndex.Psychic], [new MoveLvl("ConfuseRay"), new MoveLvl("WaterPulse", 10), new MoveLvl("Psybeam", 20), new MoveLvl("AncientPower", 30), new MoveLvl("BubbleBeam", 45), new MoveLvl("Psychic", 50), new MoveLvl("HydroPump", 55)], [(int)EggGroups.Water1, (int)EggGroups.Water3], 0.4f, 7.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "RollinMan")},
            {"TerrarianOmastar", new PokemonInfo(0139, [70, 60, 125, 115, 70, 55], [(int)TypeIndex.Water,(int)TypeIndex.Psychic], [new MoveLvl("IceBeam"), new MoveLvl("ConfuseRay", 1), new MoveLvl("WaterPulse", 10), new MoveLvl("Psybeam", 20), new MoveLvl("AncientPower", 30), new MoveLvl("BubbleBeam", 50), new MoveLvl("Psychic", 60), new MoveLvl("HydroPump", 70)], [(int)EggGroups.Water1, (int)EggGroups.Water3], 1.0f, 35.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "RollinMan")},
            {"TerrarianKabuto", new PokemonInfo(0140, [30, 85, 50, 50, 50, 90], [(int)TypeIndex.Rock,(int)TypeIndex.Ghost], [new MoveLvl("Harden"), new MoveLvl("Tackle", 5), new MoveLvl("ConfuseRay", 15), new MoveLvl("NightSlash", 25), new MoveLvl("AncientPower", 30), new MoveLvl("RockSlide", 42), new MoveLvl("FuryCutter", 47), new MoveLvl("ExtremeSpeed", 52)], [(int)EggGroups.Amorphous], 0.5f, 1.5f, (int)StageIndex.Basic, (int)ExpTypes.MediumFast, artist: "RollinMan")},
            {"TerrarianKabutops", new PokemonInfo(0141, [60, 110, 65, 65, 70, 125], [(int)TypeIndex.Rock,(int)TypeIndex.Ghost], [new MoveLvl("Hex"), new MoveLvl("Harden", 1), new MoveLvl("Tackle", 5), new MoveLvl("ConfuseRay", 15), new MoveLvl("NightSlash", 25), new MoveLvl("AncientPower", 30), new MoveLvl("RockSlide", 45), new MoveLvl("FuryCutter", 50), new MoveLvl("ExtremeSpeed", 60)],  [(int)EggGroups.Amorphous], 1.3f, 4.5f, (int)StageIndex.Stage1, (int)ExpTypes.MediumFast, artist: "RollinMan")},
            {"TerrarianAerodactyl", new PokemonInfo(0142, [80, 90, 65, 95, 75, 110], [(int)TypeIndex.Dark,(int)TypeIndex.Flying], [new MoveLvl("NightSlash"), new MoveLvl("Gust"), new MoveLvl("AncientPower", 10), new MoveLvl("Crunch", 20), new MoveLvl("DragonBreath", 30), new MoveLvl("NightShade", 40), new MoveLvl("Flamethrower", 50), new MoveLvl("AirSlash", 60), new MoveLvl("HyperBeam", 70)], [(int)EggGroups.Flying], 1.8f, 59.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, artist: "RollinMan")},
            {"TerrarianMewtwo", new PokemonInfo(0150, [106, 110, 100, 140, 94, 130], [(int)TypeIndex.Psychic, (int)TypeIndex.Fire], [new MoveLvl("Teleport", 1), new MoveLvl("FlameWheel", 1), new MoveLvl("Confusion", 8), new MoveLvl("AncientPower", 16), new MoveLvl("LavaPlume", 24), new MoveLvl("CosmicPower", 32), new MoveLvl("ShadowBall", 40), new MoveLvl("Psychic", 48), new MoveLvl("Overheat", 56)], [(int)EggGroups.NoEggs], 2.0f, 122.0f, (int)StageIndex.Basic, (int)ExpTypes.Slow, legendary: true, completed: false, artist: "Kerpi")},
            {"TerrarianShroomish", new PokemonInfo(0285, [60, 40, 60, 40, 60, 35], [(int)TypeIndex.Grass], [new MoveLvl("Absorb", 1), new MoveLvl("Confusion", 8), new MoveLvl("LeechSeed", 8), new MoveLvl("Toxic", 15), new MoveLvl("SeedBomb", 24), new MoveLvl("PsychoCut", 38), new MoveLvl("Psychic", 48)], [(int)EggGroups.Grass], 0.4f, 4.5f, (int)StageIndex.Basic, (int)ExpTypes.Fluctuating, artist: "Kerpi")},
            {"TerrarianBreloom", new PokemonInfo(0286, [60, 130, 80, 60, 60, 70], [(int)TypeIndex.Grass, (int)TypeIndex.Psychic], [new MoveLvl("Absorb", 1), new MoveLvl("Confusion", 8), new MoveLvl("LeechSeed", 8), new MoveLvl("Toxic", 15), new MoveLvl("SeedBomb", 24), new MoveLvl("PsychoCut", 38), new MoveLvl("Psychic", 48)], [(int)EggGroups.Grass], 1.2f, 39.2f, (int)StageIndex.Basic, (int)ExpTypes.Fluctuating, artist: "Kerpi")},
            {"TerrarianSolosis", new PokemonInfo(0577, [45, 30, 40, 105, 50, 20], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("PinMissile", 15), new MoveLvl("Toxic", 18)], [(int)EggGroups.Monster], 0.3f, 1.0f, (int)StageIndex.Basic, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"TerrarianDuosion", new PokemonInfo(0578, [65, 40, 50, 125, 60, 30], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("PinMissile", 15), new MoveLvl("Toxic", 18), new MoveLvl("Acid", 35)], [(int)EggGroups.Monster], 0.6f, 8.0f, (int)StageIndex.Stage1, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
            {"TerrarianReuniclus", new PokemonInfo(0579, [110, 65, 75, 125, 85, 30], [(int)TypeIndex.Poison], [new MoveLvl("PoisonSting"), new MoveLvl("PinMissile", 15), new MoveLvl("Toxic", 18), new MoveLvl("Acid", 35), new MoveLvl("SludgeBomb", 50)], [(int)EggGroups.Monster], 1.0f, 21.1f, (int)StageIndex.Stage2, (int)ExpTypes.MediumSlow, artist: "Kerpi")},
        };

        public static int maxID = 0980;

        public static Dictionary<string, PokemonInfo> pokemonToAddInfo = new()
        {
            {"Bagon", new PokemonInfo(0371, [45, 75, 60, 40, 30, 50], [(int)TypeIndex.Dragon], [new MoveLvl("Tackle"), new MoveLvl("ThunderWave", 5), new MoveLvl("Gust", 10), new MoveLvl("DragonTail", 15), new MoveLvl("Slam", 25), new MoveLvl("AquaTail", 31), new MoveLvl("WaterPulse", 35), new MoveLvl("DragonRush", 45), new MoveLvl("HyperBeam", 55)], [(int)EggGroups.Dragon], 0.6f, 42.1f, (int)StageIndex.Basic, (int)ExpTypes.Slow, completed: false, artist: "gotilies")},
            {"Shelgon", new PokemonInfo(0372, [65, 95, 100, 60, 50, 50], [(int)TypeIndex.Dragon], [new MoveLvl("Tackle", 1), new MoveLvl("ThunderWave", 5), new MoveLvl("Gust", 10), new MoveLvl("DragonTail", 15), new MoveLvl("Slam", 25), new MoveLvl("AquaTail", 33), new MoveLvl("WaterPulse", 36), new MoveLvl("DragonRush", 48), new MoveLvl("HyperBeam", 60)], [(int)EggGroups.Dragon], 1.1f, 110.5f, (int)StageIndex.Stage1, (int)ExpTypes.Slow, completed: false, artist: "gotilies")},
            {"Salamence", new PokemonInfo(0373, [95, 135, 80, 110, 80, 100], [(int)TypeIndex.Dragon,(int)TypeIndex.Flying], [new MoveLvl("Hurricane"), new MoveLvl("Tackle", 1), new MoveLvl("ThunderWave", 5), new MoveLvl("Gust", 10), new MoveLvl("DragonTail", 15), new MoveLvl("Slam", 25), new MoveLvl("AquaTail", 33), new MoveLvl("WaterPulse", 36), new MoveLvl("DragonRush", 48), new MoveLvl("ExtremeSpeed", 50), new MoveLvl("HyperBeam", 64)], [(int)EggGroups.Dragon], 1.5f, 102.6f, (int)StageIndex.Stage2, (int)ExpTypes.Slow, completed: false)},
        };

        public static List<string> GetAllForms(string original)
        {
            List<string> forms = pokemonInfo.Keys.ToList().FindAll(x => pokemonInfo[x].pokemonID == pokemonInfo[original].pokemonID);

            return forms;
        }

        public static string GetOriginalForm(string formName)
        {
            return pokemonInfo.Keys.ToList().Find(x => pokemonInfo[x].pokemonID == pokemonInfo[formName].pokemonID);
        }

        public static int GetMaxPokemonIndex()
        {
            return pokemonInfo.Values.ToList().FindIndex(x => x.pokemonID == maxID);
        }

        public static string GetPokemonByID(int ID)
        {
            int index = pokemonInfo.Values.ToList().FindIndex(x => x.pokemonID == ID);

            if (index < 0) return "";

            return pokemonInfo.Keys.ToList()[index];
        }

        public static int GetHappinessLevel(int happiness)
        {
            int happinessLevel = 6;

            if(happiness >= 255)
            {
                happinessLevel = 0;
            }
            else if(happiness >= 220)
            {
                happinessLevel = 1;
            }
            else if(happiness >= 150)
            {
                happinessLevel = 2;
            }
            else if(happiness >= 100)
            {
                happinessLevel = 3;
            }
            else if(happiness >= 50)
            {
                happinessLevel = 4;
            }
            else if(happiness > 0)
            {
                happinessLevel = 5;
            }

            return happinessLevel;
        }

        public static string[][] PokemonNatures = [
            ["Hardy", "Lonely", "Adamant", "Naughty", "Brave"],
            ["Bold", "Docile", "Impish", "Lax", "Relaxed"],
            ["Modest", "Mild", "Bashful", "Rash", "Quiet"],
            ["Calm", "Gentle", "Careful", "Quirky", "Sassy"],
            ["Timid", "Hasty", "Jolly", "Naive", "Serious"],
        ];

        public static Dictionary<string, PokemonAttackInfo> pokemonAttacks = new(){
            {"Absorb", new PokemonAttackInfo(20,56,50,600f,false,true,(int)TypeIndex.Grass, true)},
            {"Acid", new PokemonAttackInfo(40,45,50,600f,false,false,(int)TypeIndex.Poison, true)},
            {"AcidArmor", new PokemonAttackInfo(0,45,60,800f,false,true,(int)TypeIndex.Poison, true)},
            {"Agility", new PokemonAttackInfo(0,60,60,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"AirSlash", new PokemonAttackInfo(75,54,76,800f,true,true,(int)TypeIndex.Flying, true)},
            {"Amnesia", new PokemonAttackInfo(0,60,60,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"AncientPower", new PokemonAttackInfo(60,45,60,600f,true,false,(int)TypeIndex.Rock, true)},
            {"AquaRing", new PokemonAttackInfo(0,90,60,100f,true,false,(int)TypeIndex.Water, true)},
            {"AquaTail", new PokemonAttackInfo(90,20,60,400f,false,false,(int)TypeIndex.Water, contact: true)},
            {"AuroraBeam", new PokemonAttackInfo(65,40,40,800f,false,false,(int)TypeIndex.Ice, true)},
            {"Bite", new PokemonAttackInfo(60,30,60,200f,true,false,(int)TypeIndex.Dark, contact: true)},
            {"Blizzard", new PokemonAttackInfo(110,120,90,250f,false,true,(int)TypeIndex.Ice, true)},
            {"Bonemerang", new PokemonAttackInfo(50,30,60,800f,true,false,(int)TypeIndex.Ground)},
            {"BoneRush", new PokemonAttackInfo(30,30,50,350f,false,false,(int)TypeIndex.Ground)},
            {"BrickBreak", new PokemonAttackInfo(75,30,60,200f,true,false,(int)TypeIndex.Fighting, contact: true)},
            {"Bubble", new PokemonAttackInfo(20,10,50,600f,false,false,(int)TypeIndex.Water, true)},
            {"BubbleBeam", new PokemonAttackInfo(65,30,60,800f,false,false,(int)TypeIndex.Water, true)},
            {"BulletSeed", new PokemonAttackInfo(25,30,50,800f,false,false,(int)TypeIndex.Grass)},
            {"Charge", new PokemonAttackInfo(0,60,45,800f,false,true,(int)TypeIndex.Electric, true)},
            {"ConfuseRay", new PokemonAttackInfo(0,30,60,800f,true,true,(int)TypeIndex.Ghost, true)},
            {"Confusion", new PokemonAttackInfo(50,56,60,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"CosmicPower", new PokemonAttackInfo(0,45,60,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"CottonGuard", new PokemonAttackInfo(0,45,60,800f,false,true,(int)TypeIndex.Grass, true)},
            {"Crunch", new PokemonAttackInfo(80,30,60,200f,true,false,(int)TypeIndex.Dark, contact: true)},
            {"Dig", new PokemonAttackInfo(80,90,60,800f,false,true,(int)TypeIndex.Ground, contact: true)},
            {"Discharge", new PokemonAttackInfo(80,60,60,200f,true,false,(int)TypeIndex.Electric, true)},
            {"DoubleEdge", new PokemonAttackInfo(120,40,60,400f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"DoubleTeam", new PokemonAttackInfo(0,60,60,800f,false,true,(int)TypeIndex.Normal, true)},
            {"DoubleKick", new PokemonAttackInfo(30,30,60,200f,false,false,(int)TypeIndex.Fighting, contact: true)},
            {"DragonBreath", new PokemonAttackInfo(60,90,60,800f,false,false,(int)TypeIndex.Dragon, true)},
            {"DragonRush", new PokemonAttackInfo(100,60,60,600f,false,false,(int)TypeIndex.Dragon)},
            {"DragonTail", new PokemonAttackInfo(60,20,70,400f,false,false,(int)TypeIndex.Dragon, contact: true)},
            {"DrillRun", new PokemonAttackInfo(80,30,70,400f,false,false,(int)TypeIndex.Ground, contact: true)},
            {"Earthquake", new PokemonAttackInfo(100,50,60,500f,false,true,(int)TypeIndex.Ground)},
            {"ElectroBall", new PokemonAttackInfo(40,30,50,800f,true,false,(int)TypeIndex.Electric)},
            {"Ember", new PokemonAttackInfo(40,30,40,800f,false,false,(int)TypeIndex.Fire, true)},
            {"EnergyBall", new PokemonAttackInfo(90,40,50,800f,true,false,(int)TypeIndex.Grass, true)},
            {"Explosion", new PokemonAttackInfo(250,32,60,250f,false,false,(int)TypeIndex.Normal)},
            {"ExtremeSpeed", new PokemonAttackInfo(80,30,20,600f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"FireBlast", new PokemonAttackInfo(110,40,60,800f,true,true,(int)TypeIndex.Fire, true)},
            {"FirePunch", new PokemonAttackInfo(75,20,60,400f,false,false,(int)TypeIndex.Fire, contact: true)},
            {"FlameCharge", new PokemonAttackInfo(50,30,60,400f,false,false,(int)TypeIndex.Fire, contact: true)},
            {"Flamethrower", new PokemonAttackInfo(90,40,80,300f,true,false,(int)TypeIndex.Fire, true)},
            {"FlameWheel", new PokemonAttackInfo(60,60,60,400f,false,false,(int)TypeIndex.Fire, contact: true)},
            {"FlashCannon", new PokemonAttackInfo(80,40,60,800f,false,true,(int)TypeIndex.Steel, true)},
            {"FocusPunch", new PokemonAttackInfo(150,90,60,600f,false,false,(int)TypeIndex.Fighting, contact: true)},
            {"FuryCutter", new PokemonAttackInfo(40,42,40,250f,false,false,(int)TypeIndex.Bug, contact: true)},
            {"FutureSight", new PokemonAttackInfo(120,60,60,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"GigaDrain", new PokemonAttackInfo(75,56,60,800f,false,true,(int)TypeIndex.Grass, true)},
            {"Gust", new PokemonAttackInfo(40,30,40,800f,false,false,(int)TypeIndex.Flying, true)},
            {"Harden", new PokemonAttackInfo(0,60,60,64f,false,false,(int)TypeIndex.Normal)},
            {"HealPulse", new PokemonAttackInfo(0,30,60,200f,true,false,(int)TypeIndex.Normal, true, true)},
            {"Hex", new PokemonAttackInfo(65,30,60,800f,true,true,(int)TypeIndex.Ghost, true)},
            {"Hurricane", new PokemonAttackInfo(110,60,60,800f,false,true,(int)TypeIndex.Flying, true)},
            {"HydroPump", new PokemonAttackInfo(110,42,60,800f,false,true,(int)TypeIndex.Water, true)},
            {"HyperBeam", new PokemonAttackInfo(150,35,150,800f,false,true,(int)TypeIndex.Normal, true)},
            {"HyperFang", new PokemonAttackInfo(80,42,60,400f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"Hypnosis", new PokemonAttackInfo(0,40,80,800f,false,false,(int)TypeIndex.Psychic, true)},
            {"IceBeam", new PokemonAttackInfo(90,40,60,800f,false,false,(int)TypeIndex.Ice, true)},
            {"IceFang", new PokemonAttackInfo(65,30,60,200f,false,false,(int)TypeIndex.Ice, contact: true)},
            {"IcePunch", new PokemonAttackInfo(75,20,60,400f,false,false,(int)TypeIndex.Ice, contact: true)},
            {"IceShard", new PokemonAttackInfo(40,30,40,800f,false,false,(int)TypeIndex.Ice)},
            {"LavaPlume", new PokemonAttackInfo(80,20,60,800f,true,true,(int)TypeIndex.Fire, true)},
            {"LeafBlade", new PokemonAttackInfo(90,40,60,500f,false,false,(int)TypeIndex.Grass, contact: true)},
            {"LeafStorm", new PokemonAttackInfo(130,40,60,800f,false,false,(int)TypeIndex.Grass, true)},
            {"LeechSeed", new PokemonAttackInfo(0,50,80,800f,false,false,(int)TypeIndex.Grass)},
            {"MagicalLeaf", new PokemonAttackInfo(60,60,60,500f,false,true,(int)TypeIndex.Grass, true)},
            {"MegaDrain", new PokemonAttackInfo(40,56,60,600f,false,true,(int)TypeIndex.Grass, true)},
            {"MudShot", new PokemonAttackInfo(55,45,60,800f,false,false,(int)TypeIndex.Ground, true)},
            {"MudSlap", new PokemonAttackInfo(20,45,60,500f,false,false,(int)TypeIndex.Ground, true)},
            {"NightShade", new PokemonAttackInfo(0,30,40,800f,true,true,(int)TypeIndex.Ghost, true)},
            {"NightSlash", new PokemonAttackInfo(70,20,50,400f,false,false,(int)TypeIndex.Dark, contact: true)},
            {"Overheat", new PokemonAttackInfo(130,60,60,400f,false,true,(int)TypeIndex.Fire, true)},
            {"PinMissile", new PokemonAttackInfo(25,30,60,800f,false,false,(int)TypeIndex.Bug)},
            {"PoisonPowder", new PokemonAttackInfo(0,20,60,800f,true,false,(int)TypeIndex.Poison, true)},
            {"PoisonSting", new PokemonAttackInfo(15,45,60,800f,false,false,(int)TypeIndex.Poison)},
            {"PoisonTail", new PokemonAttackInfo(50,20,60,400f,false,false,(int)TypeIndex.Poison, contact: true)},
            {"PowerGem", new PokemonAttackInfo(80,60,60,500f,false,false,(int)TypeIndex.Rock)},
            {"Psybeam", new PokemonAttackInfo(65,60,40,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"Psychic", new PokemonAttackInfo(90,45,60,800f,false,true,(int)TypeIndex.Psychic, true)},
            {"PsychoCut", new PokemonAttackInfo(70,50,60,500f,true,true,(int)TypeIndex.Psychic)},
            {"QuickAttack", new PokemonAttackInfo(40,30,20,400f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"RapidSpin", new PokemonAttackInfo(50,60,30,200f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"RazorLeaf", new PokemonAttackInfo(55,45,30,800f,false,false,(int)TypeIndex.Grass)},
            {"Recover", new PokemonAttackInfo(0,90,60,800f,false,false,(int)TypeIndex.Normal)},
            {"RockSlide", new PokemonAttackInfo(75,45,60,500f,false,true,(int)TypeIndex.Rock)},
            {"RockThrow", new PokemonAttackInfo(50,30,60,700f,false,false,(int)TypeIndex.Rock)},
            {"Screech", new PokemonAttackInfo(0,30,60,800f,false,false,(int)TypeIndex.Normal, true)},
            {"SeedBomb", new PokemonAttackInfo(80,45,60,500f,false,false,(int)TypeIndex.Grass)},
            {"SelfDestruct", new PokemonAttackInfo(200,32,60,100f,false,false,(int)TypeIndex.Normal)},
            {"ShadowBall", new PokemonAttackInfo(80,30,60,800f,false,true,(int)TypeIndex.Ghost, true)},
            {"ShockWave", new PokemonAttackInfo(60,56,60,600f,false,true,(int)TypeIndex.Electric, true)},
            {"Slam", new PokemonAttackInfo(80,30,60,300f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"Slash", new PokemonAttackInfo(70,20,50,350f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"Sludge", new PokemonAttackInfo(65,45,60,500f,false,false,(int)TypeIndex.Poison, true)},
            {"SludgeBomb", new PokemonAttackInfo(90,45,60,800f,false,false,(int)TypeIndex.Poison, true)},
            {"Smokescreen", new PokemonAttackInfo(0,60,60,600f,true,false,(int)TypeIndex.Normal, true)},
            {"SolarBeam", new PokemonAttackInfo(120,60,120,800f,false,true,(int)TypeIndex.Grass, true)},
            {"SonicBoom", new PokemonAttackInfo(40,30,60,800f,true,false,(int)TypeIndex.Normal, true)},
            {"Splash", new PokemonAttackInfo(0,30,60,800f,false,false,(int)TypeIndex.Water)},
            {"StoneEdge", new PokemonAttackInfo(100,45,90,800f,false,false,(int)TypeIndex.Rock)},
            {"StringShot", new PokemonAttackInfo(0,60,60,800f,false,false,(int)TypeIndex.Bug)},
            {"Supersonic", new PokemonAttackInfo(0,40,80,800f,false,false,(int)TypeIndex.Normal, true)},
            {"Swift", new PokemonAttackInfo(60,45,60,500f,true,true,(int)TypeIndex.Normal, true)},
            {"Tackle", new PokemonAttackInfo(40,30,30,200f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"TakeDown", new PokemonAttackInfo(90,30,40,200f,false,false,(int)TypeIndex.Normal, contact: true)},
            {"Teleport", new PokemonAttackInfo(0,20,60,200f,false,false,(int)TypeIndex.Psychic)},
            {"Thunder", new PokemonAttackInfo(110,30,60,800f,false,false,(int)TypeIndex.Electric, true)},
            {"Thunderbolt", new PokemonAttackInfo(90,30,60,800f,true,false,(int)TypeIndex.Electric, true)},
            {"ThunderPunch", new PokemonAttackInfo(75,20,60,400f,false,false,(int)TypeIndex.Electric, contact: true)},
            {"ThunderShock", new PokemonAttackInfo(40,30,50,600f,true,false,(int)TypeIndex.Electric, true)},
            {"ThunderWave", new PokemonAttackInfo(0,40,80,800f,false,false,(int)TypeIndex.Electric, true)},
            {"Toxic", new PokemonAttackInfo(0,36,60,800f,false,true,(int)TypeIndex.Poison, true)},
            {"VineWhip", new PokemonAttackInfo(45,80,20,140f,true,false,(int)TypeIndex.Grass, contact: true)},
            {"Waterfall", new PokemonAttackInfo(80,42,60,600f,false,true,(int)TypeIndex.Water, contact: true)},
            {"WaterGun", new PokemonAttackInfo(40,30,40,600f,false,false,(int)TypeIndex.Water, true)},
            {"WaterPulse", new PokemonAttackInfo(60,40,60,800f,false,true,(int)TypeIndex.Water, true)},
            {"WingAttack", new PokemonAttackInfo(60,40,60,500f,false,false,(int)TypeIndex.Flying, contact: true)},
        };

        public static string SetMoveTooltip(CaughtPokemonItem pokemon, string moveName)
        {
            int moveType = PokemonData.pokemonAttacks[moveName].attackType;
            int moveSpeed = (int)(6000f / Math.Clamp(PokemonData.pokemonAttacks[moveName].cooldown + PokemonData.pokemonAttacks[moveName].attackDuration, 1, 1200));

            //Type, Special, Power, Speed, Range, (Effect? Maybe relevant descriptions could be added to Pokemon Data)
            string moveToolTip = "[c/" + PokemonNPCData.GetTypeColor(moveType) + ":" + Language.GetTextValue("Mods.Pokemod.PokemonTypes." + (TypeIndex)moveType) + "]\n"
                + (PokemonData.pokemonAttacks[moveName].isSpecial ? "Special" : "Physical") + "\n"
                + Language.GetText("Mods.Pokemod.MoveLearnUI.MovePower").WithFormatArgs(PokemonData.pokemonAttacks[moveName].attackPower).ToString() + "\n"
                + Language.GetText("Mods.Pokemod.MoveLearnUI.MoveSpeed").WithFormatArgs(moveSpeed).ToString() + "\n"
                + Language.GetText("Mods.Pokemod.MoveLearnUI.MoveRange").WithFormatArgs((int)(PokemonData.pokemonAttacks[moveName].distanceToAttack / 16)).ToString() + "\n";
            return moveToolTip;
        }
    }

    public enum TypeIndex
    {
        Normal, Fighting, Flying, Poison, Ground,
        Rock, Bug, Ghost, Steel, Fire,
        Water, Grass, Electric, Psychic, Ice,
        Dragon, Dark, Fairy
    }

    public enum StatName
    {
        HP, Atk, Def, SpAtk, SpDef, Speed
    }

    public enum StatusConditions
    {
        None, Burn, Freeze, Paralysis, Poison, BadlyPoisoned, Sleep
    }

    public enum StageIndex
    {
        Basic,
        Stage1,
        Stage2,
        Baby,
        Mega
    }

    public enum ExpTypes
    {
        Slow,
        MediumSlow,
        MediumFast,
        Fast,
        Erratic,
        Fluctuating
    }

    public enum GenderIndex
    {
        Unknown,
        Male,
        Female
    }

    public enum EggGroups
    {
        GenderUnknown,
        Mineral,
        Amorphous,
        Grass,
        Water3,
        Water2,
        Water1,
        Bug,
        Dragon,
        Flying,
        Field,
        HumanLike,
        Fairy,
        Monster,
        Ditto,
        NoEggs
    }

    internal class MoveLvl
    {
        public string moveName;
        public int levelToLearn;

        public MoveLvl(string moveName)
        {
            this.moveName = moveName;
            this.levelToLearn = 0;
        }

        public MoveLvl(string moveName, int levelToLearn)
        {
            this.moveName = moveName;
            this.levelToLearn = levelToLearn;
        }
    }

    internal class PokemonInfo
    {
        public int pokemonID;
        public int[] pokemonStats;
        public int[] pokemonTypes;
        public MoveLvl[] movePool;
        public int pokemonStage;
        public int expType;
        public int[] eggGroups;
        public float height;
        public float weight;

        public bool legendary;

        public bool completed;

        public string artist;

        public PokemonInfo(int pokemonID, int[] pokemonStats, int[] pokemonTypes, MoveLvl[] movePool, int[] eggGroups, float height, float weight, int pokemonStage = 0, int expType = 0, bool legendary = false, bool completed = true, string artist = "")
        {
            this.pokemonID = pokemonID;
            this.pokemonStats = pokemonStats;
            this.pokemonTypes = [(pokemonTypes.Length <= 0 ? -1 : pokemonTypes[0]), (pokemonTypes.Length <= 1 ? -1 : pokemonTypes[1])];
            this.movePool = (movePool.Length > 0) ? movePool : [new MoveLvl("Swift", 0)];
            this.eggGroups = eggGroups;
            this.height = height;
            this.weight = weight;
            this.pokemonStage = pokemonStage;
            this.expType = expType;
            this.legendary = legendary;
            this.completed = completed;
            this.artist = artist;
        }

        public bool HasType(TypeIndex type)
        {
            foreach (int pokemonType in pokemonTypes)
            {
                if (pokemonType == (int)type) return true;
            }

            return false;
        }
    }

    internal class PokemonAttackInfo
    {
        public int attackPower;
        public int attackDuration;
        public int cooldown;
        public float distanceToAttack;
        public bool canMove;
        public bool canPassThroughWalls;

        public int attackType;
        public bool isSpecial;
        public bool shouldTargetAllies;
        public bool contact;

        public PokemonAttackInfo(int attackPower, int attackDuration, int cooldown, float distanceToAttack, bool canMove, bool canPassThroughWalls, int attackType, bool isSpecial = false, bool shouldTargetAllies = false, bool contact = false)
        {
            if (attackPower < 10) attackPower = 10;
            this.attackPower = attackPower;
            this.attackDuration = attackDuration;
            this.cooldown = cooldown;
            this.distanceToAttack = distanceToAttack;
            this.canMove = canMove;
            this.canPassThroughWalls = canPassThroughWalls;
            this.attackType = attackType;
            this.isSpecial = isSpecial;
            this.shouldTargetAllies = shouldTargetAllies;
            this.contact = contact;
        }
    }

    public enum SpawnArea
    {
        Surface = 0, Underground = 1, Caverns = 2,
        Desert = 3, UndergroundDesert = 4,
        Snow = 5, UndergroundSnow = 6,
        TheCorruption = 7, UndergroundCorruption = 8, CorruptDesert = 9, CorruptUndergroundDesert = 10, CorruptIce = 11,
        TheCrimson = 12, UndergroundCrimson = 13, CrimsonDesert = 14, CrimsonUndergroundDesert = 15, CrimsonIce = 16,
        TheHallow = 17, UndergroundHallow = 18, HallowDesert = 19, HallowUndergroundDesert = 20, HallowIce = 21,
        Jungle = 22, UndergroundJungle = 23,
        SurfaceMushroom = 24, UndergroundMushroom = 25,
        Sky = 26,
        Beach = 27, UndergroundBeach = 61,
        Ocean = 28,
        Marble = 29,
        Granite = 30,
        TheTemple = 31,
        TheDungeon = 32,
        TheUnderworld = 33,
        SpiderNest = 34,
        Graveyard = 35,
        Meteor = 44,
        SolarPillar = 56,
        VortexPillar = 57,
        NebulaPillar = 58,
        StardustPillar = 59
    }
    
    public enum DayTimeStatus {All = 0, Day = 36, Night = 37, BloodMoon = 38, Eclipse = 39}
    public enum WeatherStatus {All = 0, Clear = 36, Raining = 40, Windy = 41, Snowing = 42, SandStorm = 43}
}