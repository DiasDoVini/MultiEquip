using Terraria;
using Terraria.ModLoader;

namespace MultiEquip.Common
{
	/// <summary>Backs the Amulet of Infinite Mana testing accessory.</summary>
	public class InfiniteManaPlayer : ModPlayer
	{
		public bool InfiniteMana;

		public override void ResetEffects()
		{
			InfiniteMana = false;
		}

		// Free casts cover channeled weapons too, since they charge through the same cost check.
		public override void ModifyManaCost(Item item, ref float reduce, ref float mult)
		{
			if (InfiniteMana)
				mult = 0f;
		}

		// Keeps the bar full for anything that drains mana outside the item cost.
		public override void PostUpdate()
		{
			if (!InfiniteMana)
				return;

			Player.statMana = Player.statManaMax2;
			Player.manaRegenDelay = 0;
		}
	}
}
