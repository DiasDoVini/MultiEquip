using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Common.Orders
{
	/// <summary>One Order per kind of usable equipment. Values index OrderPlayer.WornOrders.</summary>
	public enum OrderKind
	{
		Sword,
		Spear,
		Yoyo,
		Flail,
		Boomerang,
		Whip,
		Magic,
		Bow,
		Gun,
		Marksman,
		Summon,
		Sentry,
		Pickaxe,
		Axe,
		Hammer,
	}

	/// <summary>How a companion of a given kind moves and acts.</summary>
	public enum CompanionStyle
	{
		/// <summary>Lunges at the target sweeping the blade (swords, flails spin, whips).</summary>
		Slash,
		/// <summary>Straight stab at the target (spears).</summary>
		Thrust,
		/// <summary>Flies to the target and circles it, hitting repeatedly (yoyos).</summary>
		Orbit,
		/// <summary>Hovers and fires the item's projectile at the cursor.</summary>
		Shooter,
		/// <summary>Summons its minion or sentry once when called.</summary>
		Summoner,
		/// <summary>Gathers at the targeted tile and hits it.</summary>
		Tool,
	}

	/// <summary>Decides which Order an item belongs to and how its spectral copy behaves.</summary>
	public static class OrderRules
	{
		public const int KindCount = 15;

		/// <summary>
		/// Tool power wins over damage, so a pickaxe is always a pickaxe even though it hurts.
		/// Melee weapons are told apart by the projectile they hold, ranged ones by their ammo.
		/// </summary>
		public static OrderKind? Classify(Item item)
		{
			if (item == null || item.IsAir)
				return null;

			if (item.pick > 0)
				return OrderKind.Pickaxe;
			if (item.axe > 0)
				return OrderKind.Axe;
			if (item.hammer > 0)
				return OrderKind.Hammer;

			if (item.damage <= 0)
				return null;

			Projectile shot = ShotSample(item);

			if (item.CountsAsClass(DamageClass.Summon))
			{
				if (item.sentry || shot?.sentry == true)
					return OrderKind.Sentry;
				if (item.shoot > ProjectileID.None && ProjectileID.Sets.IsAWhip[item.shoot])
					return OrderKind.Whip;
				return OrderKind.Summon;
			}

			if (item.CountsAsClass(DamageClass.Magic))
				return OrderKind.Magic;

			if (item.CountsAsClass(DamageClass.Ranged))
			{
				if (item.useAmmo == AmmoID.Arrow)
					return OrderKind.Bow;
				if (item.useAmmo == AmmoID.Bullet)
					return OrderKind.Gun;
				return OrderKind.Marksman;
			}

			if (item.CountsAsClass(DamageClass.Melee))
			{
				return shot?.aiStyle switch
				{
					ProjAIStyleID.Spear or ProjAIStyleID.ShortSword => OrderKind.Spear,
					ProjAIStyleID.Yoyo => OrderKind.Yoyo,
					ProjAIStyleID.Flail => OrderKind.Flail,
					ProjAIStyleID.Boomerang => OrderKind.Boomerang,
					_ => OrderKind.Sword,
				};
			}

			return null;
		}

		public static CompanionStyle StyleOf(OrderKind kind) => kind switch
		{
			OrderKind.Sword or OrderKind.Flail or OrderKind.Whip => CompanionStyle.Slash,
			OrderKind.Spear => CompanionStyle.Thrust,
			OrderKind.Yoyo => CompanionStyle.Orbit,
			OrderKind.Summon or OrderKind.Sentry => CompanionStyle.Summoner,
			OrderKind.Pickaxe or OrderKind.Axe or OrderKind.Hammer => CompanionStyle.Tool,
			_ => CompanionStyle.Shooter,
		};

		public static bool IsTool(OrderKind kind) => StyleOf(kind) == CompanionStyle.Tool;

		/// <summary>Whether a grid item of this kind can act as a companion.</summary>
		public static bool CanBeCompanion(Item item, OrderKind kind) => StyleOf(kind) switch
		{
			CompanionStyle.Shooter => CanShootFromCompanion(item, allowSummons: false),
			CompanionStyle.Summoner => CanShootFromCompanion(item, allowSummons: true),
			_ => true,
		};

		/// <summary>
		/// Projectiles that live in the player's hands (held weapons, spears, yoyos, flails, whips,
		/// sword swings) or depend on the button staying held (channeling) can't be fired from a
		/// floating copy. Minions and sentries only when the copy is a summoner.
		/// </summary>
		public static bool CanShootFromCompanion(Item item, bool allowSummons)
		{
			if (item.channel)
				return false;

			Projectile sample = ShotSample(item);
			if (sample == null)
				return false;

			if (item.sentry || sample.minion || sample.sentry)
				return allowSummons;

			if (sample.ownerHitCheck || ProjectileID.Sets.IsAWhip[item.shoot])
				return false;

			return sample.aiStyle switch
			{
				ProjAIStyleID.Flail or ProjAIStyleID.Spear or ProjAIStyleID.Drill or ProjAIStyleID.HeldProjectile
					or ProjAIStyleID.Yoyo or ProjAIStyleID.ShortSword or ProjAIStyleID.Whip
					or ProjAIStyleID.NightsEdge or ProjAIStyleID.TrueNightsEdge => false,
				_ => true,
			};
		}

		/// <summary>Swung items, staffs and tools are drawn diagonally; guns, bows and tomes point right.</summary>
		public static bool IsDiagonalSprite(Item item) =>
			item.useStyle == ItemUseStyleID.Swing || Item.staff[item.type] || item.pick > 0 || item.axe > 0 || item.hammer > 0;

		/// <summary>Light tone of each medallion (see Assets/Tools/make-order-amulets.ps1).</summary>
		public static Color GlowColor(OrderKind kind) => kind switch
		{
			OrderKind.Sword => new Color(0xEB, 0x67, 0x67),
			OrderKind.Spear => new Color(0xEB, 0x8E, 0x67),
			OrderKind.Yoyo => new Color(0xEB, 0xD8, 0x5E),
			OrderKind.Flail => new Color(0xBF, 0xD1, 0xEB),
			OrderKind.Boomerang => new Color(0xEB, 0xCE, 0x9B),
			OrderKind.Whip => new Color(0xEB, 0x78, 0xB1),
			OrderKind.Magic => new Color(0x6F, 0x84, 0xEB),
			OrderKind.Bow => new Color(0x81, 0xEB, 0x8A),
			OrderKind.Gun => new Color(0xD0, 0xEB, 0x9B),
			OrderKind.Marksman => new Color(0x81, 0xEB, 0xBF),
			OrderKind.Summon => new Color(0xA8, 0x81, 0xEB),
			OrderKind.Sentry => new Color(0xD6, 0xAD, 0xEB),
			OrderKind.Pickaxe => new Color(0x6F, 0xE0, 0xEB),
			OrderKind.Axe => new Color(0xEB, 0xA0, 0x5E),
			OrderKind.Hammer => new Color(0xEB, 0x81, 0xEB),
			_ => Color.White,
		};

		private static Projectile ShotSample(Item item) =>
			item.shoot > ProjectileID.None && ContentSamples.ProjectilesByType.TryGetValue(item.shoot, out Projectile sample) ? sample : null;
	}
}
