using MultiEquip.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items
{
	/// <summary>Testing helper: maxes out life and mana as if every crystal and fruit had been eaten.</summary>
	public class TesterElixir : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.LifeforcePotion}";

		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 30;
			Item.useStyle = ItemUseStyleID.DrinkLiquid;
			Item.useTime = 17;
			Item.useAnimation = 17;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item3;
			Item.consumable = false;
			Item.maxStack = 1;
			Item.value = 0;
			Item.rare = ItemRarityID.Expert;
		}

		public override bool? UseItem(Player player)
		{
			// Vanilla derives max life/mana from these counters, so they are what gets saved.
			player.ConsumedLifeCrystals = Player.LifeCrystalMax;
			player.ConsumedLifeFruit = Player.LifeFruitMax;
			player.ConsumedManaCrystals = Player.ManaCrystalMax;

			player.statLife = player.statLifeMax2;
			player.statMana = player.statManaMax2;

			if (player.whoAmI == Main.myPlayer)
			{
				player.HealEffect(player.statLifeMax2);
				player.ManaEffect(player.statManaMax2);
			}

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
