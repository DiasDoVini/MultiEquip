using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using MultiEquip.Content.Items;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace MultiEquip.Common
{
	/// <summary>
	/// Holds the 12 mapped items and drives their use.
	///
	/// Using a mapped item works by lending it to the selected hotbar slot for the duration of
	/// the use, so vanilla handles animation, mana, ammo, channeling and multiplayer drawing.
	/// Per frame, in tModLoader's call order:
	///   ProcessTriggers  - silence vanilla Ctrl/Shift actions while those rows are in use
	///   SetControls      - turn the held combo into a use-item press
	///   PreItemCheck     - lend the mapped item to the hotbar slot
	///   PostItemCheck    - give it back once the use is over and the button released
	/// </summary>
	public class MultiEquipPlayer : ModPlayer
	{
		public Item[] Slots;

		/// <summary>True while the MultiEquip Module is worn. Reset every frame, set by the accessory.</summary>
		public bool HasModule;

		/// <summary>Player-controlled switch, flipped by the toggle keybind.</summary>
		public bool Enabled = true;

		/// <summary>Panel position in UI coordinates; negative means "use the default spot".</summary>
		public Vector2 PanelPosition = new(-1f, -1f);

		/// <summary>Whether the MultiEquip window is shown with the inventory. Toggled by its buttons.</summary>
		public bool WindowOpen = true;

		/// <summary>Combo being pressed this frame and turned into item use, or -1.</summary>
		public int HeldCombo { get; private set; } = -1;

		/// <summary>Combo whose item is currently lent to the hotbar, or -1.</summary>
		public int SwapCombo { get; private set; } = -1;

		public bool Active => HasModule && Enabled;

		public bool Swapping => SwapCombo >= 0;

		public bool HasAnyItem => Slots.Any(item => !item.IsAir);

		private int swapHotbarSlot = -1;
		private Item swappedOut;

		public override void Initialize()
		{
			Slots = new Item[EquipCombo.Count];
			for (int i = 0; i < Slots.Length; i++)
				Slots[i] = new Item();
		}

		public override void ResetEffects()
		{
			HasModule = false;
		}

		// New characters start with the module. Skipped on mediumcore respawn: the dropped one
		// is still lying where the player died.
		public override IEnumerable<Item> AddStartingItems(bool mediumCoreDeath)
		{
			if (mediumCoreDeath)
				return Enumerable.Empty<Item>();

			return new[] { new Item(ModContent.ItemType<MultiEquipModule>()) };
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (MultiEquipSystem.ToggleKeybind.JustPressed)
				Toggle();

			if (!CanDriveInput())
				return;

			// Ctrl is vanilla Smart Cursor and Shift is Auto Select (which swaps the held item).
			// Both read these flags before SetControls runs, so they have to be cleared here.
			ComboModifier modifier = EquipCombo.CurrentModifier();
			if (modifier == ComboModifier.Ctrl && RowHasItems(ComboModifier.Ctrl))
				Player.controlSmart = false;
			else if (modifier == ComboModifier.Shift && RowHasItems(ComboModifier.Shift))
				Player.controlTorch = false;
		}

		public override void SetControls()
		{
			HeldCombo = -1;

			if (!CanDriveInput())
			{
				if (Swapping)
					Player.controlUseItem = false;
				return;
			}

			if (Swapping)
			{
				// Stick with the combo that started the use; anything else waits for the hand-back.
				if (EquipCombo.IsHeld(SwapCombo) && !Player.mouseInterface)
					HeldCombo = SwapCombo;
			}
			else if (!Player.mouseInterface)
			{
				HeldCombo = EquipCombo.FindHeld(Slots);

				if (HeldCombo >= 0 && EquipCombo.ButtonOf(HeldCombo) == ComboButton.Right && CursorOnInteractable())
					HeldCombo = -1;
			}

			if (HeldCombo < 0)
			{
				// Don't let a plain click keep reusing an item that is only on loan.
				if (Swapping)
					Player.controlUseItem = false;
				return;
			}

			Player.controlUseItem = true;

			// Right click would otherwise open chests, talk to NPCs or trigger alt-use.
			if (EquipCombo.ButtonOf(HeldCombo) != ComboButton.Left)
				Player.controlUseTile = false;
		}

		public override bool PreItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer)
				return true;

			// Hotbar selection moved before the use began: return the item to where it was lent.
			if (Swapping && Player.selectedItem != swapHotbarSlot && Player.itemAnimation == 0)
				EndSwap();

			if (!Swapping && HeldCombo >= 0 && CanStartUse())
				BeginSwap(HeldCombo);

			return true;
		}

		public override void PostItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer || !Swapping)
				return;

			bool useOver = Player.itemAnimation == 0 && Player.ItemTimeIsZero && !Player.channel;
			if (useOver && HeldCombo != SwapCombo)
				EndSwap();
		}

		// Never let a lent item be written to disk or dropped in place of the real hotbar item.
		public override void PreSavePlayer() => EndSwap();

		public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
		{
			EndSwap();
			return true;
		}

		public override void SaveData(TagCompound tag)
		{
			tag["slots"] = Slots.Select(ItemIO.Save).ToList();

			// ItemIO doesn't keep the favorite mark, which vanilla stores per inventory slot.
			tag["favorites"] = Enumerable.Range(0, Slots.Length).Where(i => Slots[i].favorited).ToList();
			tag["enabled"] = Enabled;
			tag["panelPosition"] = PanelPosition;
			tag["windowOpen"] = WindowOpen;
		}

		public override void LoadData(TagCompound tag)
		{
			IList<TagCompound> saved = tag.GetList<TagCompound>("slots");
			for (int i = 0; i < Slots.Length && i < saved.Count; i++)
				Slots[i] = ItemIO.Load(saved[i]);

			foreach (int favorite in tag.GetList<int>("favorites"))
			{
				if (favorite >= 0 && favorite < Slots.Length && !Slots[favorite].IsAir)
					Slots[favorite].favorited = true;
			}

			if (tag.ContainsKey("enabled"))
				Enabled = tag.GetBool("enabled");

			if (tag.ContainsKey("panelPosition"))
				PanelPosition = tag.Get<Vector2>("panelPosition");

			if (tag.ContainsKey("windowOpen"))
				WindowOpen = tag.GetBool("windowOpen");
		}

		/// <summary>Puts a lent item back into the grid and restores the hotbar slot.</summary>
		public void EndSwap()
		{
			if (!Swapping)
				return;

			// Read back from the hotbar: the item may have been consumed or replaced during use.
			Slots[SwapCombo] = Player.inventory[swapHotbarSlot] ?? new Item();
			Player.inventory[swapHotbarSlot] = swappedOut;
			SyncHotbarSlot(swapHotbarSlot);

			SwapCombo = -1;
			swapHotbarSlot = -1;
			swappedOut = null;
		}

		private void BeginSwap(int combo)
		{
			int slot = Player.selectedItem;

			swappedOut = Player.inventory[slot];
			Player.inventory[slot] = Slots[combo];
			SwapCombo = combo;
			swapHotbarSlot = slot;
			SyncHotbarSlot(slot);
		}

		private bool CanStartUse()
		{
			// Slot 58 is the cursor item; vanilla is already using whatever the mouse holds.
			return Player.selectedItem < 10
				&& Main.mouseItem.IsAir
				&& Player.itemAnimation == 0
				&& Player.ItemTimeIsZero
				&& !Player.channel;
		}

		private bool CanDriveInput()
		{
			return Active
				&& Main.hasFocus
				&& !Main.drawingPlayerChat
				&& !Main.editSign
				&& !Main.editChest
				&& !Main.blockInput
				&& !Player.dead
				&& !Player.CCed;
		}

		private bool RowHasItems(ComboModifier modifier)
		{
			for (int column = 0; column < EquipCombo.Columns; column++)
			{
				if (!Slots[EquipCombo.Index(modifier, (ComboButton)column)].IsAir)
					return true;
			}

			return false;
		}

		/// <summary>
		/// Right click keeps its vanilla meaning over NPCs and interactable tiles (chests, doors,
		/// beds, signs...), so a mapped right-click item never locks the player out of them.
		/// </summary>
		private bool CursorOnInteractable()
		{
			if (Main.HoveringOverAnNPC || Main.SmartInteractShowingGenuine)
				return true;

			Point tileCoords = Main.MouseWorld.ToTileCoordinates();
			Tile tile = Framing.GetTileSafely(tileCoords);

			return tile.HasTile
				&& TileID.Sets.HasOutlines[tile.TileType]
				&& Player.IsInTileInteractionRange(tileCoords.X, tileCoords.Y, TileReachCheckSettings.Simple);
		}

		private void Toggle()
		{
			if (Swapping)
				EndSwap();

			Enabled = !Enabled;

			string state = Enabled ? "Enabled" : "Disabled";
			Color color = Enabled ? new Color(130, 235, 150) : new Color(235, 140, 130);
			Main.NewText(Language.GetTextValue($"Mods.MultiEquip.Messages.{state}"), color);

			if (Enabled && !HasModule)
				Main.NewText(Language.GetTextValue("Mods.MultiEquip.Messages.NeedsModule"), new Color(235, 210, 120));
		}

		private void SyncHotbarSlot(int slot)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, Player.whoAmI, PlayerItemSlotID.Inventory0 + slot, Player.inventory[slot].prefix);
		}
	}
}
