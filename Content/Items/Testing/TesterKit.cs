using MultiEquip.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items.Testing
{
	/// <summary>
	/// Testing helper that hands out a fixed set of items on use. Never consumed; craftable from
	/// one dirt block only while testing items are enabled in the config.
	/// </summary>
	public abstract class TesterKit : ModItem
	{
		/// <summary>Vanilla item whose sprite this kit borrows.</summary>
		protected abstract int IconItem { get; }

		/// <summary>Items given once each.</summary>
		protected abstract int[] Contents { get; }

		/// <summary>Ammo or consumables the contents need, as (item, stack).</summary>
		protected virtual (int Type, int Stack)[] Supplies => System.Array.Empty<(int, int)>();

		public override string Texture => $"Terraria/Images/Item_{IconItem}";

		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item4;
			Item.consumable = false;
			Item.maxStack = 1;
			Item.value = 0;
			Item.rare = ItemRarityID.Expert;
		}

		public override bool? UseItem(Player player)
		{
			// Only the owner's client spawns them; QuickSpawnItem syncs the drops in multiplayer.
			if (player.whoAmI != Main.myPlayer)
				return true;

			var source = player.GetSource_ItemUse(Item);
			foreach (int type in Contents)
				player.QuickSpawnItem(source, type, 1);

			foreach ((int type, int stack) in Supplies)
				player.QuickSpawnItem(source, type, stack);

			return true;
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
