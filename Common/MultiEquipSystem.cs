using System.Collections.Generic;
using Microsoft.Xna.Framework;
using MultiEquip.Common.Ammo;
using MultiEquip.Common.Orders;
using MultiEquip.UI;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace MultiEquip.Common
{
	public class MultiEquipSystem : ModSystem
	{
		public static ModKeybind ToggleKeybind { get; private set; }

		private UserInterface gridInterface;
		private MultiEquipGridState gridState;

		public override void Load()
		{
			ToggleKeybind = KeybindLoader.RegisterKeybind(Mod, "ToggleMultiEquip", "V");

			if (Main.dedServ)
				return;

			gridState = new MultiEquipGridState();
			gridState.Activate();
			gridInterface = new UserInterface();
			gridInterface.SetState(gridState);
		}

		public override void Unload()
		{
			ToggleKeybind = null;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (ShouldShowGrid())
				gridInterface?.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int inventoryIndex = layers.FindIndex(layer => layer.Name == "Vanilla: Inventory");
			if (inventoryIndex == -1)
				return;

			layers.Insert(inventoryIndex + 1, new LegacyGameInterfaceLayer(
				"MultiEquip: Grid",
				() =>
				{
					if (ShouldShowGrid())
						gridInterface?.Draw(Main.spriteBatch, new GameTime());
					return true;
				},
				InterfaceScaleType.UI));
		}

		public override void PreSaveAndQuit()
		{
			Main.LocalPlayer.GetModPlayer<MultiEquipPlayer>().EndSwap();
		}

		/// <summary>
		/// The grid lives with the inventory. Order amulets also need it, and it stays reachable
		/// while it still holds items, so nothing gets stranded after unequipping.
		/// </summary>
		private static bool ShouldShowGrid()
		{
			if (Main.gameMenu || !Main.playerInventory)
				return false;

			Player player = Main.LocalPlayer;
			return player.GetModPlayer<MultiEquipPlayer>() is { HasModule: true } or { HasAnyItem: true }
				|| player.GetModPlayer<MultiAmmoPlayer>().HasAnyItem
				|| player.GetModPlayer<OrderPlayer>().HasAnyOrder;
		}
	}
}
