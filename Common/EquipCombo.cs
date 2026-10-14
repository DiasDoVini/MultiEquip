using Microsoft.Xna.Framework.Input;
using Terraria;

namespace MultiEquip.Common
{
	public enum ComboButton
	{
		Left,
		Middle,
		Right,
	}

	public enum ComboModifier
	{
		None,
		Ctrl,
		Shift,
		Alt,
	}

	/// <summary>
	/// Maps (modifier, mouse button) pairs to a flat slot index. The grid has one column per
	/// mouse button and one row per modifier, so index = row * Columns + column.
	/// </summary>
	public static class EquipCombo
	{
		public const int Columns = 3;
		public const int Rows = 4;
		public const int Count = Columns * Rows;

		// Checked in this order when several buttons are held at once.
		private static readonly ComboButton[] ButtonPriority = { ComboButton.Left, ComboButton.Right, ComboButton.Middle };

		public static int Index(ComboModifier modifier, ComboButton button) => (int)modifier * Columns + (int)button;

		public static ComboModifier ModifierOf(int index) => (ComboModifier)(index / Columns);

		public static ComboButton ButtonOf(int index) => (ComboButton)(index % Columns);

		/// <summary>Only one modifier counts at a time: Ctrl beats Shift, which beats Alt.</summary>
		public static ComboModifier CurrentModifier()
		{
			KeyboardState keys = Main.keyState;

			if (keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl))
				return ComboModifier.Ctrl;

			if (keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift))
				return ComboModifier.Shift;

			if (keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt))
				return ComboModifier.Alt;

			return ComboModifier.None;
		}

		public static bool IsButtonDown(ComboButton button) => button switch
		{
			ComboButton.Left => Main.mouseLeft,
			ComboButton.Middle => Main.mouseMiddle,
			ComboButton.Right => Main.mouseRight,
			_ => false,
		};

		public static bool IsHeld(int index) =>
			CurrentModifier() == ModifierOf(index) && IsButtonDown(ButtonOf(index));

		/// <summary>
		/// Returns the held combo whose slot has an item, or -1. A modifier with no item mapped
		/// to the pressed button falls through to vanilla instead of borrowing the plain mapping.
		/// </summary>
		public static int FindHeld(Item[] slots)
		{
			ComboModifier modifier = CurrentModifier();

			foreach (ComboButton button in ButtonPriority)
			{
				if (!IsButtonDown(button))
					continue;

				int index = Index(modifier, button);
				if (!slots[index].IsAir)
					return index;
			}

			return -1;
		}
	}
}
