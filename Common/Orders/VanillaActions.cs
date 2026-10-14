using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace MultiEquip.Common.Orders
{
	/// <summary>
	/// Runs vanilla's own shooting and mining code on behalf of a companion, so every weapon keeps
	/// its real spread, ammo conversion and mod hooks, and tools add damage to the very same tile.
	/// These methods are private in Terraria; they touch a few player fields as a side effect,
	/// which are saved and restored around each call.
	/// </summary>
	public static class VanillaActions
	{
		private delegate void ShootDelegate(Player player, int playerIndex, Item item, int weaponDamage);
		private delegate void MiningToolDelegate(Player player, Item item, ref bool canHitWalls, int x, int y);
		private delegate void HitWallDelegate(Player player, Item item, int x, int y);

		private static readonly ShootDelegate shoot = Bind<ShootDelegate>("ItemCheck_Shoot");
		private static readonly MiningToolDelegate useMiningTool = Bind<MiningToolDelegate>("ItemCheck_UseMiningTools_ActuallyUseMiningTool");
		private static readonly HitWallDelegate hitWall = Bind<HitWallDelegate>("ItemCheck_UseMiningTools_TryHittingWall");

		/// <summary>Set while a companion fires, so its shots never spend the player's ammo.</summary>
		public static bool FiringCompanion { get; private set; }

		/// <summary>Fires <paramref name="item"/> as if the player were standing at <paramref name="origin"/>.</summary>
		public static void Shoot(Player player, Item item, Vector2 origin)
		{
			PlayerState saved = PlayerState.Capture(player);
			try
			{
				FiringCompanion = true;

				// Vanilla aims from the player's center: move it to the companion for this one call.
				player.position = origin - player.Size / 2f;
				player.inventory[player.selectedItem] = item;
				player.itemAnimation = player.itemAnimationMax = Math.Max(1, item.useAnimation);
				player.itemTime = 0;

				shoot(player, player.whoAmI, item, player.GetWeaponDamage(item));
			}
			finally
			{
				FiringCompanion = false;
				saved.Restore(player);
			}
		}

		/// <summary>Hits tile (x, y) with a tool, sharing the player's mining progress on it.</summary>
		public static void Mine(Player player, Item tool, OrderKind kind, int x, int y)
		{
			// A copy limited to this Order's power, so a hamaxe in the Axe Order never re-slopes blocks.
			Item limited = tool.Clone();
			limited.pick = kind == OrderKind.Pickaxe ? tool.pick : 0;
			limited.axe = kind == OrderKind.Axe ? tool.axe : 0;
			limited.hammer = kind == OrderKind.Hammer ? tool.hammer : 0;

			PlayerState saved = PlayerState.Capture(player);
			try
			{
				Tile tile = Framing.GetTileSafely(x, y);
				if (kind == OrderKind.Hammer)
				{
					// Hammers on blocks change their shape; only walls are safe to share.
					if (!tile.HasTile && tile.WallType > WallID.None)
						hitWall(player, limited, x, y);
				}
				else if (tile.HasTile)
				{
					bool canHitWalls = false;
					useMiningTool(player, limited, ref canHitWalls, x, y);
				}
			}
			finally
			{
				saved.Restore(player);
			}
		}

		private static T Bind<T>(string methodName) where T : Delegate
		{
			MethodInfo method = typeof(Player).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
				?? throw new MissingMethodException(nameof(Player), methodName);
			return method.CreateDelegate<T>();
		}

		/// <summary>The player fields vanilla's shoot/mine code writes to.</summary>
		private readonly struct PlayerState
		{
			private readonly Vector2 position;
			private readonly Item heldItem;
			private readonly int direction;
			private readonly float itemRotation;
			private readonly int itemAnimation;
			private readonly int itemAnimationMax;
			private readonly int itemTime;
			private readonly int itemTimeMax;
			private readonly int toolTime;

			private PlayerState(Player player)
			{
				position = player.position;
				heldItem = player.inventory[player.selectedItem];
				direction = player.direction;
				itemRotation = player.itemRotation;
				itemAnimation = player.itemAnimation;
				itemAnimationMax = player.itemAnimationMax;
				itemTime = player.itemTime;
				itemTimeMax = player.itemTimeMax;
				toolTime = player.toolTime;
			}

			public static PlayerState Capture(Player player) => new(player);

			public void Restore(Player player)
			{
				player.position = position;
				player.inventory[player.selectedItem] = heldItem;
				player.direction = direction;
				player.itemRotation = itemRotation;
				player.itemAnimation = itemAnimation;
				player.itemAnimationMax = itemAnimationMax;
				player.itemTime = itemTime;
				player.itemTimeMax = itemTimeMax;
				player.toolTime = toolTime;
			}
		}
	}
}
