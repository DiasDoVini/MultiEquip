using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MultiEquip.Common.Ammo;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace MultiEquip.UI
{
	/// <summary>
	/// One slot of the ammo belt. Left click places or takes ammo (topping up matching stacks),
	/// right click makes it the chosen ammo of its type, Alt + click favorites it.
	/// </summary>
	internal class AmmoSlot : UIElement
	{
		private const int DrawContext = ItemSlot.Context.ChestItem;

		/// <summary>Chosen ammo of the weapon in hand: what the next shot uses.</summary>
		private static readonly Color InUseOutline = new(255, 220, 90);

		/// <summary>Chosen ammo of some other type, ready for when that weapon comes out.</summary>
		private static readonly Color ChosenOutline = new(130, 235, 150, 170);

		private readonly int index;

		public AmmoSlot(int index)
		{
			this.index = index;
			Width.Set(ComboSlot.Size, 0f);
			Height.Set(ComboSlot.Size, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Player player = Main.LocalPlayer;
			MultiAmmoPlayer belt = player.GetModPlayer<MultiAmmoPlayer>();
			ref Item item = ref belt.Slots[index];

			if (IsMouseHovering)
			{
				player.mouseInterface = true;

				bool favoriting = (Main.keyState.IsKeyDown(Keys.LeftAlt) || Main.keyState.IsKeyDown(Keys.RightAlt)) && !item.IsAir;
				if (favoriting)
					Main.cursorOverride = CursorOverrideID.FavoriteStar;

				if (Main.mouseLeft && Main.mouseLeftRelease)
				{
					if (favoriting)
						ComboSlot.ToggleFavorite(item);
					else
						PlaceOrTake(ref item);
				}
				else if (Main.mouseRight && Main.mouseRightRelease && !item.IsAir)
				{
					belt.Select(index);
					Main.mouseRightRelease = false;
				}

				ItemSlot.MouseHover(ref item, DrawContext);
			}

			CalculatedStyle dimensions = GetDimensions();

			float previousScale = Main.inventoryScale;
			Main.inventoryScale = ComboSlot.Scale;
			ItemSlot.Draw(spriteBatch, ref item, DrawContext, dimensions.Position(), Color.White);
			Main.inventoryScale = previousScale;

			if (item.favorited)
				ComboSlot.DrawFavoriteMark(spriteBatch, dimensions.ToRectangle());

			if (MultiAmmoPlayer.IsAmmo(item) && belt.SelectedSlotFor(item.ammo) == index)
			{
				bool inUse = player.HeldItem.useAmmo == item.ammo;
				ComboSlot.DrawOutline(spriteBatch, dimensions.ToRectangle(), inUse ? InUseOutline : ChosenOutline);
			}
		}

		private static void PlaceOrTake(ref Item slot)
		{
			Item cursor = Main.mouseItem;
			if (cursor.IsAir && slot.IsAir)
				return;

			// The belt only takes ammo.
			if (!cursor.IsAir && !MultiAmmoPlayer.IsAmmo(cursor))
				return;

			// Same ammo tops up the slot (whatever doesn't fit stays on the cursor); anything else swaps.
			bool stacked = !cursor.IsAir && cursor.type == slot.type && ItemLoader.TryStackItems(slot, cursor, out _);
			if (!stacked)
			{
				Utils.Swap(ref slot, ref Main.mouseItem);
				Main.mouseItem.favorited = false;
			}

			SoundEngine.PlaySound(SoundID.Grab);
			Main.mouseLeftRelease = false;
		}
	}
}
