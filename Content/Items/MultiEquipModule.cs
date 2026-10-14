using System.Collections.Generic;
using MultiEquip.Common;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items
{
	/// <summary>Accessory that unlocks the MultiEquip grid. The keybind switches it on and off.</summary>
	public class MultiEquipModule : ModItem
	{
		public override void SetStaticDefaults()
		{
			Item.ResearchUnlockCount = 1;
		}

		public override void SetDefaults()
		{
			Item.width = 48;
			Item.height = 48;
			Item.accessory = true;
			Item.value = Item.sellPrice(gold: 1);
			Item.rare = ItemRarityID.Green;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<MultiEquipPlayer>().HasModule = true;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			List<string> keys = MultiEquipSystem.ToggleKeybind?.GetAssignedKeys(InputMode.Keyboard);
			string key = keys is { Count: > 0 } ? string.Join(" / ", keys) : Language.GetTextValue("Mods.MultiEquip.Messages.Unbound");

			tooltips.Add(new TooltipLine(Mod, "ToggleKey", Language.GetTextValue("Mods.MultiEquip.Messages.ToggleHint", key)));
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Wood, 2)
				.AddIngredient(ItemID.StoneBlock, 2)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
