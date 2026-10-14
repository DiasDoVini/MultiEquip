using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace MultiEquip.UI
{
	/// <summary>Panel that can be dragged by its background and labels, but not by slots or buttons.</summary>
	internal class DraggablePanel : UIPanel
	{
		public bool Dragging { get; private set; }

		/// <summary>Raised with the final top-left position when a drag ends.</summary>
		public event Action<Vector2> Dropped;

		private Vector2 grabOffset;

		public override void LeftMouseDown(UIMouseEvent evt)
		{
			base.LeftMouseDown(evt);

			if (evt.Target != this && evt.Target is not (UIText or PanelPage))
				return;

			Dragging = true;
			grabOffset = evt.MousePosition - new Vector2(Left.Pixels, Top.Pixels);
		}

		public override void LeftMouseUp(UIMouseEvent evt)
		{
			base.LeftMouseUp(evt);
			StopDragging();
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);

			if (Dragging || ContainsPoint(Main.MouseScreen))
				Main.LocalPlayer.mouseInterface = true;

			if (!Dragging)
				return;

			// Mouse-up can be missed if the button is released off-window.
			if (!Main.mouseLeft)
			{
				StopDragging();
				return;
			}

			MoveTo(Main.MouseScreen - grabOffset);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			// mouseInterface is cleared at the start of every draw, so claim the mouse here as well.
			if (Dragging || ContainsPoint(Main.MouseScreen))
				Main.LocalPlayer.mouseInterface = true;

			base.DrawSelf(spriteBatch);
		}

		/// <summary>Moves the panel, keeping it fully inside the parent (the whole UI area).</summary>
		public void MoveTo(Vector2 position)
		{
			CalculatedStyle bounds = Parent.GetDimensions();
			position.X = MathHelper.Clamp(position.X, 0f, Math.Max(0f, bounds.Width - Width.Pixels));
			position.Y = MathHelper.Clamp(position.Y, 0f, Math.Max(0f, bounds.Height - Height.Pixels));

			if (Left.Pixels == position.X && Top.Pixels == position.Y)
				return;

			Left.Set(position.X, 0f);
			Top.Set(position.Y, 0f);
			Recalculate();
		}

		private void StopDragging()
		{
			if (!Dragging)
				return;

			Dragging = false;
			Dropped?.Invoke(new Vector2(Left.Pixels, Top.Pixels));
		}
	}
}
