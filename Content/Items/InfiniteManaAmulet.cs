using MultiEquip.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items
{
	/// <summary>Testing helper: accessory that makes every spell free.</summary>
	public class InfiniteManaAmulet : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.CelestialEmblem}";

		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.accessory = true;
			Item.value = 0;
			Item.rare = ItemRarityID.Expert;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<InfiniteManaPlayer>().InfiniteMana = true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.AddTestingCondition(Mod)
				.Register();
		}
	}
}
