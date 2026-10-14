using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using MultiEquip.Content.Projectiles;
using Terraria;
using Terraria.ModLoader;

namespace MultiEquip.Common.Orders
{
	/// <summary>
	/// While the player uses an item whose Order amulet is worn, every other grid item of the
	/// same kind is summoned as a spectral companion that attacks or mines alongside it.
	/// </summary>
	public class OrderPlayer : ModPlayer
	{
		/// <summary>Melee copies look for a target this far from the cursor...</summary>
		private const float TargetSearchRadius = 480f;

		/// <summary>...and never fly further than this from the player.</summary>
		private const float TargetMaxReach = 720f;

		/// <summary>Worn Order amulets, indexed by OrderKind. Reset every frame, set by the amulets.</summary>
		public readonly bool[] WornOrders = new bool[OrderRules.KindCount];

		/// <summary>Kind being used right now with its Order worn, or null. Owner client only.</summary>
		public OrderKind? ActiveKind { get; private set; }

		/// <summary>Grid slots joining the current use, in grid order. Owner client only.</summary>
		public IReadOnlyList<int> ActiveSlots => activeSlots;

		/// <summary>Enemy melee copies converge on, or null to strike toward the cursor.</summary>
		public NPC Target { get; private set; }

		/// <summary>True while the tile under the cursor is in reach of the tool being used.</summary>
		public bool ToolTargetValid { get; private set; }

		public bool HasAnyOrder
		{
			get
			{
				foreach (bool worn in WornOrders)
				{
					if (worn)
						return true;
				}
				return false;
			}
		}

		private readonly List<int> activeSlots = new();

		private Item activeLeader;

		// Window opened through Mod.Call by another mod (Art of War attacks), which are not item uses.
		private Item externalWeapon;
		private int externalTicks;

		public override void ResetEffects()
		{
			for (int i = 0; i < WornOrders.Length; i++)
				WornOrders[i] = false;
		}

		// A window must never outlive the world it was opened in.
		public override void OnEnterWorld() => ClearExternalWindow();

		public override bool CanConsumeAmmo(Item weapon, Item ammo) => !VanillaActions.FiringCompanion;

		public override void PostItemCheck()
		{
			if (Player.whoAmI != Main.myPlayer)
				return;

			UpdateActiveOrder();

			if (ActiveKind is OrderKind kind)
			{
				UpdateTargets(kind);
				SummonMissingCompanions(kind);
			}
		}

		/// <summary>Position of a slot among the current companions, used to spread them out.</summary>
		public int CompanionIndex(int slot) => activeSlots.IndexOf(slot);

		/// <summary>
		/// Treats <paramref name="weapon"/> as being used for the next <paramref name="ticks"/> ticks, so
		/// its Order copies come out and act as usual. For attacks that aren't item uses, such as another
		/// mod's special moves. False when the Order can't be summoned at all.
		/// </summary>
		public bool BeginExternalUse(Item weapon, int ticks)
		{
			if (Player.whoAmI != Main.myPlayer || ticks <= 0 || weapon == null || weapon.IsAir)
				return false;

			if (!Player.GetModPlayer<MultiEquipPlayer>().HasModule)
				return false;

			if (OrderRules.Classify(weapon) is not OrderKind kind || !WornOrders[(int)kind])
				return false;

			externalWeapon = weapon;
			externalTicks = ticks;
			return true;
		}

		/// <summary>Grid items of the same Order as the weapon, in grid order, the weapon itself aside.</summary>
		public Item[] GetTwins(Item weapon)
		{
			if (weapon == null || weapon.IsAir
				|| OrderRules.Classify(weapon) is not OrderKind kind
				|| !WornOrders[(int)kind])
			{
				return Array.Empty<Item>();
			}

			return Player.GetModPlayer<MultiEquipPlayer>().Slots
				.Where(item => !ReferenceEquals(item, weapon) && OrderRules.Classify(item) == kind)
				.ToArray();
		}

		/// <summary>Where that item's floating copy is right now, or null while it has none.</summary>
		public Vector2? CompanionPosition(Item twin)
		{
			if (twin == null || twin.IsAir)
				return null;

			Item[] slots = Player.GetModPlayer<MultiEquipPlayer>().Slots;
			int slot = Array.FindIndex(slots, item => ReferenceEquals(item, twin));
			if (slot < 0)
				return null;

			Projectile companion = FindCompanion(ModContent.ProjectileType<OrderCompanion>(), slot);
			return companion?.Center;
		}

		/// <summary>The external window ends on its own, and with the item, the player or the world.</summary>
		private void UpdateExternalWindow()
		{
			if (externalWeapon == null)
				return;

			bool stillValid = externalTicks > 0
				&& !Player.dead
				&& ReferenceEquals(Player.HeldItem, externalWeapon);

			if (!stillValid)
			{
				ClearExternalWindow();
				return;
			}

			externalTicks--;
		}

		private void ClearExternalWindow()
		{
			externalWeapon = null;
			externalTicks = 0;
		}

		private void UpdateActiveOrder()
		{
			ActiveKind = null;
			activeSlots.Clear();
			activeLeader = null;

			UpdateExternalWindow();

			// A real use always wins; the external window only fills in when nothing is being used.
			Item leader = ItemInUse() ?? externalWeapon;
			if (leader == null || OrderRules.Classify(leader) is not OrderKind kind || !WornOrders[(int)kind])
				return;

			Item[] slots = Player.GetModPlayer<MultiEquipPlayer>().Slots;
			for (int i = 0; i < slots.Length; i++)
			{
				Item item = slots[i];

				// The leader is not a companion of itself (a lent grid item is the same object).
				if (ReferenceEquals(item, leader) || OrderRules.Classify(item) != kind || !OrderRules.CanBeCompanion(item, kind))
					continue;

				activeSlots.Add(i);
			}

			if (activeSlots.Count > 0)
			{
				ActiveKind = kind;
				activeLeader = leader;
			}
		}

		/// <summary>The held item while it is actually being used, or null.</summary>
		private Item ItemInUse()
		{
			if (Player.dead || Player.CCed)
				return null;

			Item held = Player.HeldItem;
			bool inUse = Player.itemAnimation > 0 || (Player.channel && held.channel);
			return inUse ? held : null;
		}

		private void UpdateTargets(OrderKind kind)
		{
			Target = null;
			ToolTargetValid = false;

			if (OrderRules.StyleOf(kind) is CompanionStyle.Slash or CompanionStyle.Thrust or CompanionStyle.Orbit)
				Target = FindTargetNearCursor();
			else if (OrderRules.IsTool(kind))
				ToolTargetValid = Player.IsTargetTileInItemRange(activeLeader);
		}

		private NPC FindTargetNearCursor()
		{
			NPC best = null;
			float bestDistance = TargetSearchRadius;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy() || Vector2.Distance(npc.Center, Player.Center) > TargetMaxReach)
					continue;

				float distance = Vector2.Distance(npc.Center, Main.MouseWorld);
				if (distance < bestDistance)
				{
					bestDistance = distance;
					best = npc;
				}
			}

			return best;
		}

		private void SummonMissingCompanions(OrderKind kind)
		{
			int companionType = ModContent.ProjectileType<OrderCompanion>();
			Item[] slots = Player.GetModPlayer<MultiEquipPlayer>().Slots;

			foreach (int slot in activeSlots)
			{
				if (FindCompanion(companionType, slot) != null)
					continue;

				Projectile.NewProjectile(Player.GetSource_Misc("MultiEquipOrder"), Player.Center, Vector2.Zero, companionType,
					0, 0f, Player.whoAmI, slot, slots[slot].type, (int)kind);
			}
		}

		private Projectile FindCompanion(int companionType, int slot)
		{
			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.type == companionType && projectile.owner == Player.whoAmI && (int)projectile.ai[0] == slot)
					return projectile;
			}

			return null;
		}
	}
}
