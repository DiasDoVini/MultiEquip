using System;
using System.Collections.Generic;
using System.Linq;
using MultiEquip.Common.Orders;
using Terraria;
using Terraria.ModLoader;

namespace MultiEquip.Common
{
	/// <summary>Bulk actions behind the grid buttons. Favorited grid items are never touched.</summary>
	public static class GridActions
	{
		/// <summary>Coins and ammo live past this index; only regular inventory items are picked.</summary>
		private const int MainInventorySlots = 50;

		/// <summary>Which kind gets a grid slot first when there are fewer slots than kinds.</summary>
		private static readonly OrderKind[] Priority =
		{
			OrderKind.Sword, OrderKind.Magic, OrderKind.Bow, OrderKind.Gun,
			OrderKind.Pickaxe, OrderKind.Axe, OrderKind.Hammer,
			OrderKind.Spear, OrderKind.Yoyo, OrderKind.Flail, OrderKind.Boomerang, OrderKind.Whip,
			OrderKind.Marksman, OrderKind.Summon, OrderKind.Sentry,
		};

		// Sword on left click, bow on middle, spell on right, tools on left click behind a modifier.
		private static readonly Dictionary<OrderKind, int> PreferredSlot = new()
		{
			[OrderKind.Sword] = EquipCombo.Index(ComboModifier.None, ComboButton.Left),
			[OrderKind.Bow] = EquipCombo.Index(ComboModifier.None, ComboButton.Middle),
			[OrderKind.Magic] = EquipCombo.Index(ComboModifier.None, ComboButton.Right),
			[OrderKind.Axe] = EquipCombo.Index(ComboModifier.Ctrl, ComboButton.Left),
			[OrderKind.Pickaxe] = EquipCombo.Index(ComboModifier.Shift, ComboButton.Left),
			[OrderKind.Hammer] = EquipCombo.Index(ComboModifier.Alt, ComboButton.Left),
		};

		private sealed record Candidate(Item Item, OrderKind Kind, float Score, int InventorySlot);

		/// <summary>Items can't move while one of them is on loan to the hotbar or being used.</summary>
		public static bool IsBusy(Player player) =>
			player.GetModPlayer<MultiEquipPlayer>().Swapping || player.itemAnimation > 0;

		/// <summary>Sends every unfavorited grid item back to the inventory. Returns how many moved.</summary>
		public static int UnequipAll(Player player)
		{
			Item[] slots = player.GetModPlayer<MultiEquipPlayer>().Slots;
			int moved = 0;

			for (int i = 0; i < slots.Length; i++)
			{
				if (slots[i].IsAir || slots[i].favorited)
					continue;

				Item item = slots[i];
				slots[i] = new Item();
				GiveBack(player, item);
				moved++;
			}

			Recipe.FindRecipes();
			return moved;
		}

		/// <summary>
		/// Fills the unfavorited grid slots with the best items from the grid and the inventory:
		/// first one of every kind (skipping kinds a favorited slot already has), then the next best
		/// of each kind in turn. Returns how many items ended up in those slots.
		/// </summary>
		public static int EquipBest(Player player)
		{
			Item[] slots = player.GetModPlayer<MultiEquipPlayer>().Slots;
			var candidates = new List<Candidate>();
			var covered = new HashSet<OrderKind>();
			int openSlots = 0;

			for (int i = 0; i < slots.Length; i++)
			{
				OrderKind? kind = OrderRules.Classify(slots[i]);
				if (slots[i].favorited)
				{
					if (kind.HasValue)
						covered.Add(kind.Value);
					continue;
				}

				openSlots++;
				if (kind.HasValue)
					candidates.Add(new Candidate(slots[i], kind.Value, Score(player, slots[i], kind.Value), -1));
			}

			// Favorited inventory items are left alone, as vanilla does for its bulk actions.
			for (int i = 0; i < MainInventorySlots; i++)
			{
				Item item = player.inventory[i];
				if (!item.favorited && OrderRules.Classify(item) is OrderKind kind)
					candidates.Add(new Candidate(item, kind, Score(player, item, kind), i));
			}

			List<Candidate> chosen = Choose(candidates, covered, openSlots);

			// Empty the open slots and pull the chosen items out of the inventory, which also
			// makes room for whatever goes back.
			var lifted = new List<Item>();
			for (int i = 0; i < slots.Length; i++)
			{
				if (slots[i].favorited)
					continue;
				if (!slots[i].IsAir)
					lifted.Add(slots[i]);
				slots[i] = new Item();
			}

			foreach (Candidate candidate in chosen.Where(c => c.InventorySlot >= 0))
				player.inventory[candidate.InventorySlot] = new Item();

			Place(slots, chosen);

			var kept = new HashSet<Item>(chosen.Select(c => c.Item), ReferenceEqualityComparer.Instance);
			foreach (Item item in lifted.Where(item => !kept.Contains(item)))
				GiveBack(player, item);

			Recipe.FindRecipes();
			return chosen.Count;
		}

		private static List<Candidate> Choose(List<Candidate> candidates, HashSet<OrderKind> covered, int openSlots)
		{
			Dictionary<OrderKind, Queue<Candidate>> byKind = candidates
				.GroupBy(c => c.Kind)
				.ToDictionary(g => g.Key, g => new Queue<Candidate>(g.OrderByDescending(c => c.Score)));

			var chosen = new List<Candidate>();

			foreach (OrderKind kind in Priority)
			{
				if (chosen.Count == openSlots)
					return chosen;
				if (!covered.Contains(kind) && byKind.TryGetValue(kind, out Queue<Candidate> queue) && queue.Count > 0)
					chosen.Add(queue.Dequeue());
			}

			bool added = true;
			while (added && chosen.Count < openSlots)
			{
				added = false;
				foreach (OrderKind kind in Priority)
				{
					if (chosen.Count == openSlots)
						break;
					if (byKind.TryGetValue(kind, out Queue<Candidate> queue) && queue.Count > 0)
					{
						chosen.Add(queue.Dequeue());
						added = true;
					}
				}
			}

			return chosen;
		}

		/// <summary>Preferred combos first, everything else in the first free slot in grid order.</summary>
		private static void Place(Item[] slots, List<Candidate> chosen)
		{
			var pending = new List<Candidate>();
			foreach (Candidate candidate in chosen)
			{
				if (PreferredSlot.TryGetValue(candidate.Kind, out int slot) && slots[slot].IsAir)
					slots[slot] = candidate.Item;
				else
					pending.Add(candidate);
			}

			foreach (Candidate candidate in pending)
				slots[Array.FindIndex(slots, item => item.IsAir)] = candidate.Item;
		}

		/// <summary>Tools by power, weapons by rough damage per second.</summary>
		private static float Score(Player player, Item item, OrderKind kind)
		{
			float usesPerSecond = 60f / Math.Max(1, CombinedHooks.TotalUseTime(item.useTime, player, item));
			int power = kind switch
			{
				OrderKind.Pickaxe => item.pick,
				OrderKind.Axe => item.axe,
				OrderKind.Hammer => item.hammer,
				_ => 0,
			};

			return power > 0 ? power * 100f + usesPerSecond : player.GetWeaponDamage(item) * usesPerSecond;
		}

		/// <summary>Into the inventory if it fits, on the ground at the player's feet otherwise.</summary>
		public static void GiveBack(Player player, Item item)
		{
			item.favorited = false;
			Item leftover = player.GetItem(player.whoAmI, item, GetItemSettings.InventoryUIToInventorySettings);
			if (!leftover.IsAir)
				player.QuickSpawnItem(player.GetSource_Misc("MultiEquip"), leftover, leftover.stack);
		}
	}
}
