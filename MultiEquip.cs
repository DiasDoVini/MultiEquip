using MultiEquip.Common;
using Terraria.ModLoader;

namespace MultiEquip
{
	public class MultiEquip : Mod
	{
		/// <summary>Cross-mod entry point; see MultiEquipApi for the commands.</summary>
		public override object Call(params object[] args) => MultiEquipApi.Call(this, args);
	}
}
