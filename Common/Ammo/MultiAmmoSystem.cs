using Terraria;
using Terraria.ModLoader;

namespace MultiEquip.Common.Ammo
{
	public class MultiAmmoSystem : ModSystem
	{
		public static ModKeybind CycleKeybind { get; private set; }

		public override void Load()
		{
			CycleKeybind = KeybindLoader.RegisterKeybind(Mod, "CycleAmmo", "G");

			// Vanilla picks ammo only from the inventory. Every shot, the "has ammo" check and the
			// Order copies go through ChooseAmmo, and PickAmmo spends from whatever item it returns,
			// so answering with a belt stack is all it takes for the belt to feed the weapon.
			On_Player.ChooseAmmo += ChooseAmmo;
		}

		public override void Unload()
		{
			CycleKeybind = null;
		}

		private static Item ChooseAmmo(On_Player.orig_ChooseAmmo orig, Player self, Item weapon)
		{
			return self.GetModPlayer<MultiAmmoPlayer>().ChooseFor(weapon) ?? orig(self, weapon);
		}
	}
}
