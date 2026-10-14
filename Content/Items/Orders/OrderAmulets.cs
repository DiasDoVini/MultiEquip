using MultiEquip.Common.Orders;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items.Orders
{
	/// <summary>
	/// Accessory that makes every grid item of one kind join in when an item of that kind is used.
	/// All Orders share the chain and anvil recipe base; each adds a themed ingredient
	/// (an early craftable when there's an obvious one, a gem otherwise).
	/// </summary>
	public abstract class OrderAmulet : ModItem
	{
		protected abstract OrderKind Kind { get; }

		protected abstract void AddThemedIngredient(Recipe recipe);

		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 42;
			Item.accessory = true;
			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Orange;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<OrderPlayer>().WornOrders[(int)Kind] = true;
		}

		public override void AddRecipes()
		{
			Recipe recipe = CreateRecipe()
				.AddIngredient(ItemID.Chain)
				.AddRecipeGroup(RecipeGroupID.IronBar, 5);
			AddThemedIngredient(recipe);
			recipe.AddTile(TileID.Anvils).Register();
		}
	}

	public class SwordOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Sword;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.WoodenSword);
	}

	public class SpearOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Spear;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Topaz);
	}

	public class YoyoOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Yoyo;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Cobweb, 10);
	}

	public class FlailOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Flail;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Chain);
	}

	public class BoomerangOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Boomerang;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Sapphire);
	}

	public class WhipOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Whip;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Ruby);
	}

	public class MagicOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Magic;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.FallenStar, 3);
	}

	public class BowOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Bow;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.WoodenBow);
	}

	public class GunOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Gun;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Diamond);
	}

	public class MarksmanOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Marksman;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Gel, 10);
	}

	public class SummonOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Summon;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Amber);
	}

	public class SentryOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Sentry;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.Amethyst);
	}

	public class PickaxeOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Pickaxe;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.StoneBlock, 25);
	}

	public class AxeOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Axe;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddRecipeGroup(RecipeGroupID.Wood, 25);
	}

	public class HammerOrderAmulet : OrderAmulet
	{
		protected override OrderKind Kind => OrderKind.Hammer;
		protected override void AddThemedIngredient(Recipe recipe) => recipe.AddIngredient(ItemID.WoodenHammer);
	}
}
