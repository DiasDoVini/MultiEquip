using MultiEquip.Common.Orders;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items.Orders
{
	/// <summary>All fifteen Orders in one accessory slot, combined like vanilla accessories.</summary>
	public class OrderOfEverything : ModItem
	{
		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 42;
			Item.accessory = true;
			Item.value = Item.sellPrice(gold: 10);
			Item.rare = ItemRarityID.Red;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			bool[] worn = player.GetModPlayer<OrderPlayer>().WornOrders;
			for (int i = 0; i < worn.Length; i++)
				worn[i] = true;
		}

		public override void AddRecipes()
		{
			Recipe recipe = CreateRecipe();
			foreach (OrderAmulet amulet in ModContent.GetContent<OrderAmulet>())
				recipe.AddIngredient(amulet.Type);

			recipe.AddTile(TileID.TinkerersWorkbench).Register();
		}
	}
}
