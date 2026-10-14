using MultiEquip.Content.Items.Testing;
using Terraria.ID;

namespace MultiEquip.Content.Items
{
	/// <summary>Testing helper: hands out 12 of the strongest magic weapons in the game.</summary>
	public class SupremeTesterGrimoire : TesterKit
	{
		protected override int IconItem => ItemID.LunarFlareBook;

		// Moon Lord, lunar pillar, event and late-hardmode boss drops.
		protected override int[] Contents => new int[]
		{
			ItemID.LastPrism,
			ItemID.LunarFlareBook,
			ItemID.NebulaArcanum,
			ItemID.NebulaBlaze,
			ItemID.RazorbladeTyphoon,
			ItemID.BubbleGun,
			ItemID.FairyQueenMagicItem,
			ItemID.ApprenticeStaffT3,
			ItemID.ChargedBlasterCannon,
			ItemID.LaserMachinegun,
			ItemID.Razorpine,
			ItemID.BlizzardStaff,
		};
	}
}
