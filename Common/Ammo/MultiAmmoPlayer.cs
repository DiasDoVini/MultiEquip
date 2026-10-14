using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace MultiEquip.Common.Ammo
{
	/// <summary>
	/// The ammo belt: 12 slots that feed ranged weapons before the inventory does, with one chosen
	/// slot per ammo type (arrows, bullets, rockets...) that the player cycles through.
	/// </summary>
	public class MultiAmmoPlayer : ModPlayer
	{
		public const int SlotCount = 12;

		/// <summary>Coins and ammo slots end here; the belt pulls from all of them.</summary>
		private const int InventoryAndAmmoSlots = 58;

		private static readonly Color PopupColor = new(255, 220, 90);
		private static readonly Color WarningColor = new(235, 140, 130);

		public Item[] Slots;

		/// <summary>Chosen belt slot for each ammo type (AmmoID). Falls back to the first match.</summary>
		private readonly Dictionary<int, int> selected = new();

		/// <summary>The belt feeds weapons only while the MultiEquip Module is worn.</summary>
		public bool BeltActive => Player.GetModPlayer<MultiEquipPlayer>().HasModule;

		public bool HasAnyItem => Slots.Any(item => !item.IsAir);

		/// <summary>Anything a weapon can fire. Coins count as ammo in vanilla (Coin Gun) but stay out.</summary>
		public static bool IsAmmo(Item item) => !item.IsAir && item.ammo > AmmoID.None && !item.notAmmo && !item.IsACoin;

		public override void Initialize()
		{
			Slots = new Item[SlotCount];
			for (int i = 0; i < Slots.Length; i++)
				Slots[i] = new Item();
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (!MultiAmmoSystem.CycleKeybind.JustPressed)
				return;

			bool backwards = Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);
			Cycle(backwards ? -1 : 1);
		}

		/// <summary>Belt ammo for this weapon, or null to let vanilla search the inventory.</summary>
		public Item ChooseFor(Item weapon)
		{
			if (!BeltActive || weapon.useAmmo <= AmmoID.None)
				return null;

			List<int> matching = MatchingSlots(weapon);
			return matching.Count == 0 ? null : Slots[SelectedOf(weapon.useAmmo, matching)];
		}

		/// <summary>The slot currently chosen for an ammo type, or -1 if the belt has none of it.</summary>
		public int SelectedSlotFor(int ammoType)
		{
			var matching = Enumerable.Range(0, Slots.Length).Where(i => IsAmmo(Slots[i]) && Slots[i].ammo == ammoType).ToList();
			return matching.Count == 0 ? -1 : SelectedOf(ammoType, matching);
		}

		public void Select(int slot)
		{
			if (!IsAmmo(Slots[slot]))
				return;

			selected[Slots[slot].ammo] = slot;
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		/// <summary>Moves the held weapon's ammo to the next (or previous) matching belt slot.</summary>
		public void Cycle(int direction)
		{
			Item weapon = Player.HeldItem;
			if (weapon.useAmmo <= AmmoID.None)
			{
				Popup(Language.GetTextValue("Mods.MultiEquip.Messages.NoAmmoWeapon"), WarningColor);
				return;
			}

			List<int> matching = MatchingSlots(weapon);
			if (matching.Count == 0)
			{
				Popup(Language.GetTextValue("Mods.MultiEquip.Messages.NoBeltAmmo"), WarningColor);
				return;
			}

			int current = matching.IndexOf(SelectedOf(weapon.useAmmo, matching));
			int next = matching[(current + direction + matching.Count) % matching.Count];
			selected[weapon.useAmmo] = next;

			SoundEngine.PlaySound(SoundID.MenuTick);
			Popup($"{Slots[next].Name} ({Slots[next].stack})", PopupColor);
		}

		/// <summary>
		/// Pulls ammo from the inventory and ammo slots into the belt, topping up matching stacks
		/// first. Favorited items and placeable ammo (sand for the Sandgun) stay put.
		/// </summary>
		public int StoreFromInventory()
		{
			int moved = 0;
			for (int i = 0; i < InventoryAndAmmoSlots; i++)
			{
				Item source = Player.inventory[i];
				if (!IsAmmo(source) || source.favorited || source.createTile >= TileID.Dirt)
					continue;

				for (int slot = 0; slot < Slots.Length && !source.IsAir; slot++)
				{
					if (Slots[slot].type == source.type)
						ItemLoader.TryStackItems(Slots[slot], source, out _);
				}

				if (!source.IsAir)
				{
					int empty = System.Array.FindIndex(Slots, item => item.IsAir);
					if (empty < 0)
						continue;

					Slots[empty] = source;
				}

				Player.inventory[i] = new Item();
				moved++;
			}

			Recipe.FindRecipes();
			return moved;
		}

		/// <summary>Sends every unfavorited stack back; vanilla puts it in the ammo slots first.</summary>
		public int ReturnToInventory()
		{
			int moved = 0;
			for (int i = 0; i < Slots.Length; i++)
			{
				if (Slots[i].IsAir || Slots[i].favorited)
					continue;

				Item item = Slots[i];
				Slots[i] = new Item();
				GridActions.GiveBack(Player, item);
				moved++;
			}

			Recipe.FindRecipes();
			return moved;
		}

		public override void SaveData(TagCompound tag)
		{
			tag["ammoSlots"] = Slots.Select(ItemIO.Save).ToList();
			tag["ammoFavorites"] = Enumerable.Range(0, Slots.Length).Where(i => Slots[i].favorited).ToList();
			tag["ammoSelectedTypes"] = selected.Keys.ToList();
			tag["ammoSelectedSlots"] = selected.Values.ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			IList<TagCompound> saved = tag.GetList<TagCompound>("ammoSlots");
			for (int i = 0; i < Slots.Length && i < saved.Count; i++)
				Slots[i] = ItemIO.Load(saved[i]);

			foreach (int favorite in tag.GetList<int>("ammoFavorites"))
			{
				if (favorite >= 0 && favorite < Slots.Length && !Slots[favorite].IsAir)
					Slots[favorite].favorited = true;
			}

			IList<int> types = tag.GetList<int>("ammoSelectedTypes");
			IList<int> slots = tag.GetList<int>("ammoSelectedSlots");
			for (int i = 0; i < types.Count && i < slots.Count; i++)
				selected[types[i]] = slots[i];
		}

		private List<int> MatchingSlots(Item weapon)
		{
			var matching = new List<int>();
			for (int i = 0; i < Slots.Length; i++)
			{
				Item ammo = Slots[i];
				if (IsAmmo(ammo) && ammo.ammo == weapon.useAmmo && ItemLoader.CanChooseAmmo(weapon, ammo, Player))
					matching.Add(i);
			}
			return matching;
		}

		/// <summary>The chosen slot if it still holds usable ammo, otherwise the first match.</summary>
		private int SelectedOf(int ammoType, List<int> matching) =>
			selected.TryGetValue(ammoType, out int slot) && matching.Contains(slot) ? slot : matching[0];

		private void Popup(string text, Color color)
		{
			CombatText.NewText(Player.Hitbox, color, text);
		}
	}
}
