using System.ComponentModel;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace MultiEquip.Common
{
	public class MultiEquipConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		/// <summary>
		/// Unlocks the dirt recipes of the testing helpers. Off by default so a published build
		/// doesn't hand endgame weapons to regular players.
		/// </summary>
		[DefaultValue(false)]
		public bool EnableTestingItems { get; set; }
	}

	public static class TestingItemRecipes
	{
		/// <summary>Makes a recipe craftable only while testing items are enabled in the config.</summary>
		public static Recipe AddTestingCondition(this Recipe recipe, Mod mod)
		{
			return recipe.AddCondition(
				mod.GetLocalization("Conditions.TestingItemsEnabled"),
				() => ModContent.GetInstance<MultiEquipConfig>().EnableTestingItems);
		}
	}
}
