using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Pokemod.Common.GlobalItems
{
    public class BossBagLoot : GlobalItem
    {
        public override void ModifyItemLoot(Item item, ItemLoot itemLoot)
        {
            if (item.type == ItemID.Present)
                itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<Content.Items.Pokeballs.ChristmasballItem>(), 50, 3, 10));
        }
    }
}
