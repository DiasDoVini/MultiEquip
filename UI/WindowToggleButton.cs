using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MultiEquip.Common;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace MultiEquip.UI
{
	/// <summary>Small inventory-style button with the Module icon that shows or hides the window.</summary>
	internal class WindowToggleButton : UIElement
	{
		private const float Scale = 0.6f;

		private readonly Asset<Texture2D> icon = ModContent.Request<Texture2D>("MultiEquip/Content/Items/MultiEquipModule");

		public WindowToggleButton()
		{
			Width.Set(TextureAssets.InventoryBack.Width() * Scale, 0f);
			Height.Set(TextureAssets.InventoryBack.Height() * Scale, 0f);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (IsMouseHovering)
				Main.LocalPlayer.mouseInterface = true;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);

			MultiEquipPlayer multiEquip = Main.LocalPlayer.GetModPlayer<MultiEquipPlayer>();
			multiEquip.WindowOpen = !multiEquip.WindowOpen;
			SoundEngine.PlaySound(multiEquip.WindowOpen ? SoundID.MenuOpen : SoundID.MenuClose);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle area = GetDimensions().ToRectangle();
			bool open = Main.LocalPlayer.GetModPlayer<MultiEquipPlayer>().WindowOpen;

			if (IsMouseHovering)
			{
				Main.LocalPlayer.mouseInterface = true;
				string key = open ? "Mods.MultiEquip.UI.CloseWindow" : "Mods.MultiEquip.UI.OpenWindow";
				Main.hoverItemName = Language.GetTextValue(key);
			}

			// Brighter while hovered, dimmer while the window is closed.
			Color back = IsMouseHovering ? Color.White : open ? new Color(220, 220, 220) : new Color(150, 150, 150);
			spriteBatch.Draw(TextureAssets.InventoryBack.Value, area, back);

			Texture2D texture = icon.Value;
			float fit = (area.Width - 6f) / Math.Max(texture.Width, texture.Height);
			spriteBatch.Draw(texture, area.Center.ToVector2(), null, Color.White, 0f, texture.Size() / 2f, fit, SpriteEffects.None, 0f);
		}
	}
}
