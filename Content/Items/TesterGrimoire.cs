using MultiEquip.Content.Items.Testing;
using Terraria.ID;

namespace MultiEquip.Content.Items
{
	/// <summary>Testing helper: hands out 12 magic weapons, one for each grid slot.</summary>
	public class TesterGrimoire : TesterKit
	{
		protected override int IconItem => ItemID.SpellTome;

		// Mix of bolts, channeled spells and piercing projectiles to exercise every use path.
		protected override int[] Contents => new int[]
		{
			ItemID.WandofSparking,
			ItemID.AmethystStaff,
			ItemID.Vilethorn,
			ItemID.MagicMissile,
			ItemID.WaterBolt,
			ItemID.AquaScepter,
			ItemID.FlowerofFire,
			ItemID.DemonScythe,
			ItemID.SpaceGun,
			ItemID.CrystalStorm,
			ItemID.GoldenShower,
			ItemID.RainbowRod,
		};
	}
}
