using System.Linq;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Items.Testing
{
	// One kit per Order (magic has the two Grimoires). Each uses a fishing crate as its sprite and
	// spans early to endgame tiers, so a full grid of the same kind is one click away.

	public class TesterSwordKit : TesterKit
	{
		protected override int IconItem => ItemID.WoodenCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.CopperBroadsword, ItemID.IronBroadsword, ItemID.EnchantedSword, ItemID.Muramasa,
			ItemID.BladeofGrass, ItemID.FieryGreatsword, ItemID.NightsEdge, ItemID.Excalibur,
			ItemID.TrueExcalibur, ItemID.TerraBlade, ItemID.InfluxWaver, ItemID.StarWrath,
		};
	}

	public class TesterSpearKit : TesterKit
	{
		protected override int IconItem => ItemID.IronCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.Spear, ItemID.Trident, ItemID.ThunderSpear, ItemID.DarkLance, ItemID.CobaltNaginata,
			ItemID.MythrilHalberd, ItemID.AdamantiteGlaive, ItemID.Gungnir, ItemID.MushroomSpear,
			ItemID.ChlorophytePartisan, ItemID.NorthPole,
		};
	}

	public class TesterYoyoKit : TesterKit
	{
		protected override int IconItem => ItemID.GoldenCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.WoodYoyo, ItemID.JungleYoyo, ItemID.Cascade, ItemID.CorruptYoyo, ItemID.Chik,
			ItemID.FormatC, ItemID.HelFire, ItemID.Amarok, ItemID.Yelets, ItemID.Kraken,
			ItemID.TheEyeOfCthulhu, ItemID.Terrarian,
		};
	}

	public class TesterFlailKit : TesterKit
	{
		protected override int IconItem => ItemID.DungeonFishingCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.Mace, ItemID.FlamingMace, ItemID.BallOHurt, ItemID.TheMeatball, ItemID.BlueMoon,
			ItemID.Sunfury, ItemID.DripplerFlail, ItemID.DaoofPow, ItemID.FlowerPow,
		};
	}

	public class TesterBoomerangKit : TesterKit
	{
		protected override int IconItem => ItemID.JungleFishingCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.WoodenBoomerang, ItemID.EnchantedBoomerang, ItemID.IceBoomerang, ItemID.Flamarang,
			ItemID.ThornChakram, ItemID.FruitcakeChakram, ItemID.CombatWrench, ItemID.LightDisc,
			ItemID.Bananarang, ItemID.PossessedHatchet, ItemID.PaladinsHammer,
		};
	}

	public class TesterWhipKit : TesterKit
	{
		protected override int IconItem => ItemID.CrimsonFishingCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.BlandWhip, ItemID.ThornWhip, ItemID.BoneWhip, ItemID.FireWhip, ItemID.CoolWhip,
			ItemID.SwordWhip, ItemID.ScytheWhip, ItemID.MaceWhip, ItemID.RainbowWhip,
		};
	}

	public class TesterBowKit : TesterKit
	{
		protected override int IconItem => ItemID.FloatingIslandFishingCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.WoodenBow, ItemID.IronBow, ItemID.GoldBow, ItemID.DemonBow, ItemID.MoltenFury,
			ItemID.BeesKnees, ItemID.HellwingBow, ItemID.Marrow, ItemID.IceBow, ItemID.DaedalusStormbow,
			ItemID.ShadowFlameBow, ItemID.Tsunami,
		};

		protected override (int Type, int Stack)[] Supplies => new (int, int)[] { (ItemID.EndlessQuiver, 1) };
	}

	public class TesterGunKit : TesterKit
	{
		protected override int IconItem => ItemID.CorruptFishingCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.FlintlockPistol, ItemID.Musket, ItemID.Handgun, ItemID.PhoenixBlaster, ItemID.Minishark,
			ItemID.Boomstick, ItemID.ClockworkAssaultRifle, ItemID.Megashark, ItemID.Uzi,
			ItemID.VenusMagnum, ItemID.SniperRifle, ItemID.SDMG,
		};

		protected override (int Type, int Stack)[] Supplies => new (int, int)[] { (ItemID.EndlessMusketPouch, 1) };
	}

	public class TesterMarksmanKit : TesterKit
	{
		protected override int IconItem => ItemID.LavaCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.Blowpipe, ItemID.Blowgun, ItemID.Flamethrower, ItemID.ElfMelter, ItemID.DartPistol,
			ItemID.DartRifle, ItemID.StarCannon, ItemID.SuperStarCannon, ItemID.RocketLauncher,
			ItemID.GrenadeLauncher, ItemID.SnowmanCannon, ItemID.Toxikarp,
		};

		protected override (int Type, int Stack)[] Supplies => new (int, int)[]
		{
			(ItemID.Seed, 999), (ItemID.Gel, 999), (ItemID.PoisonDart, 999), (ItemID.FallenStar, 999), (ItemID.RocketI, 999),
		};
	}

	/// <summary>One of every item this mod adds, built from the loaded content so new items join by themselves.</summary>
	public class TesterEverythingCrate : TesterKit
	{
		protected override int IconItem => ItemID.GoldenCrateHard;

		protected override int[] Contents => Mod.GetContent<ModItem>()
			.Where(item => item.Type != Type)
			.Select(item => item.Type)
			.ToArray();
	}

	/// <summary>Several arrow, bullet and rocket types, to fill and cycle the ammo belt.</summary>
	public class TesterAmmoKit : TesterKit
	{
		protected override int IconItem => ItemID.IronCrateHard;

		protected override int[] Contents => System.Array.Empty<int>();

		protected override (int Type, int Stack)[] Supplies => new (int, int)[]
		{
			(ItemID.WoodenArrow, 999), (ItemID.FlamingArrow, 999), (ItemID.JestersArrow, 999), (ItemID.HellfireArrow, 999),
			(ItemID.MusketBall, 999), (ItemID.SilverBullet, 999), (ItemID.MeteorShot, 999), (ItemID.CrystalBullet, 999),
			(ItemID.ExplodingBullet, 999), (ItemID.RocketI, 999), (ItemID.RocketII, 999), (ItemID.RocketIII, 999),
		};
	}

	public class TesterSummonKit : TesterKit
	{
		protected override int IconItem => ItemID.HallowedFishingCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.SlimeStaff, ItemID.HornetStaff, ItemID.ImpStaff, ItemID.SpiderStaff, ItemID.OpticStaff,
			ItemID.PirateStaff, ItemID.Smolstar, ItemID.PygmyStaff, ItemID.RavenStaff, ItemID.XenoStaff,
			ItemID.StardustCellStaff, ItemID.EmpressBlade,
		};
	}

	public class TesterSentryKit : TesterKit
	{
		protected override int IconItem => ItemID.FrozenCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.HoundiusShootius, ItemID.QueenSpiderStaff, ItemID.StaffoftheFrostHydra,
			ItemID.RainbowCrystalStaff, ItemID.MoonlordTurretStaff,
		};
	}

	public class TesterPickaxeKit : TesterKit
	{
		protected override int IconItem => ItemID.OasisCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.CopperPickaxe, ItemID.TinPickaxe, ItemID.IronPickaxe, ItemID.SilverPickaxe,
			ItemID.GoldPickaxe, ItemID.PlatinumPickaxe, ItemID.NightmarePickaxe, ItemID.DeathbringerPickaxe,
			ItemID.MoltenPickaxe, ItemID.TitaniumPickaxe, ItemID.PickaxeAxe, ItemID.SolarFlarePickaxe,
		};
	}

	public class TesterAxeKit : TesterKit
	{
		protected override int IconItem => ItemID.OceanCrate;

		protected override int[] Contents => new int[]
		{
			ItemID.CopperAxe, ItemID.IronAxe, ItemID.GoldAxe, ItemID.PlatinumAxe, ItemID.WarAxeoftheNight,
			ItemID.BloodLustCluster, ItemID.CobaltWaraxe, ItemID.TitaniumWaraxe, ItemID.ChlorophyteGreataxe,
			ItemID.MoltenHamaxe, ItemID.TheAxe, ItemID.LunarHamaxeSolar,
		};
	}

	public class TesterHammerKit : TesterKit
	{
		protected override int IconItem => ItemID.WoodenCrateHard;

		protected override int[] Contents => new int[]
		{
			ItemID.WoodenHammer, ItemID.CopperHammer, ItemID.IronHammer, ItemID.GoldHammer,
			ItemID.PlatinumHammer, ItemID.TheBreaker, ItemID.FleshGrinder, ItemID.Pwnhammer,
			ItemID.Hammush, ItemID.ChlorophyteWarhammer, ItemID.ChlorophyteJackhammer,
		};
	}
}
