using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MultiEquip.Common;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;

namespace MultiEquip.UI
{
	/// <summary>One cell of the grid, bound to a combo index of the local player's MultiEquipPlayer.</summary>
	internal class ComboSlot : UIElement
	{
		public const float Scale = 0.75f;

		// Chest look keeps the grid visually apart from the inventory. Clicks are handled here
		// instead of ItemSlot.Handle, whose chest/bank shift-click paths act on real containers.
		private const int DrawContext = ItemSlot.Context.ChestItem;

		private static readonly Color HeldOutline = new(255, 220, 90);
		private static readonly Color FavoriteOutline = new(242, 193, 78, 170);

		private readonly int combo;

		public static float Size => TextureAssets.InventoryBack.Width() * Scale;

		public ComboSlot(int combo)
		{
			this.combo = combo;
			Width.Set(Size, 0f);
			Height.Set(Size, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Player player = Main.LocalPlayer;
			MultiEquipPlayer multiEquip = player.GetModPlayer<MultiEquipPlayer>();
			ref Item item = ref multiEquip.Slots[combo];

			if (IsMouseHovering)
			{
				player.mouseInterface = true;

				// Alt + click favorites, as in the vanilla inventory.
				bool favoriting = (Main.keyState.IsKeyDown(Keys.LeftAlt) || Main.keyState.IsKeyDown(Keys.RightAlt)) && !item.IsAir;
				if (favoriting)
					Main.cursorOverride = CursorOverrideID.FavoriteStar;

				// The grid is frozen while one of its items is on loan to the hotbar.
				if (!multiEquip.Swapping && Main.mouseLeft && Main.mouseLeftRelease)
				{
					if (favoriting)
						ToggleFavorite(item);
					else
						SwapWithCursor(ref item);
				}

				ItemSlot.MouseHover(ref item, DrawContext);
			}

			CalculatedStyle dimensions = GetDimensions();

			float previousScale = Main.inventoryScale;
			Main.inventoryScale = Scale;
			ItemSlot.Draw(spriteBatch, ref item, DrawContext, dimensions.Position(), Color.White);
			Main.inventoryScale = previousScale;

			if (item.favorited)
				DrawFavoriteMark(spriteBatch, dimensions.ToRectangle());

			if (combo == multiEquip.HeldCombo || combo == multiEquip.SwapCombo)
				DrawOutline(spriteBatch, dimensions.ToRectangle(), HeldOutline);
		}

		internal static void ToggleFavorite(Item item)
		{
			item.favorited = !item.favorited;
			SoundEngine.PlaySound(SoundID.MenuTick);
			Main.mouseLeftRelease = false;
		}

		/// <summary>Gold frame plus the vanilla favorite star in the corner.</summary>
		internal static void DrawFavoriteMark(SpriteBatch spriteBatch, Rectangle area)
		{
			DrawOutline(spriteBatch, area, FavoriteOutline);

			Texture2D star = TextureAssets.Cursors[CursorOverrideID.FavoriteStar].Value;
			spriteBatch.Draw(star, new Vector2(area.X + 2, area.Y + 2), null, Color.White, 0f, Vector2.Zero, 0.6f, SpriteEffects.None, 0f);
		}

		private static void SwapWithCursor(ref Item slot)
		{
			Item cursor = Main.mouseItem;
			if (cursor.IsAir && slot.IsAir)
				return;

			// Only things that can actually be used belong in the grid.
			if (!cursor.IsAir && cursor.useStyle == ItemUseStyleID.None)
				return;

			Utils.Swap(ref slot, ref Main.mouseItem);
			SoundEngine.PlaySound(SoundID.Grab);

			// The favorite mark belongs to the grid slot, not to an item on the cursor.
			Main.mouseItem.favorited = false;

			// Consume the click so no later interface layer handles it again.
			Main.mouseLeftRelease = false;
		}

		internal static void DrawOutline(SpriteBatch spriteBatch, Rectangle area, Color color)
		{
			const int thickness = 2;
			Texture2D pixel = TextureAssets.MagicPixel.Value;

			spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, area.Width, thickness), color);
			spriteBatch.Draw(pixel, new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), color);
			spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, thickness, area.Height), color);
			spriteBatch.Draw(pixel, new Rectangle(area.Right - thickness, area.Y, thickness, area.Height), color);
		}
	}
}
