using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MultiEquip.Common;
using MultiEquip.Common.Ammo;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace MultiEquip.UI
{
	/// <summary>
	/// The MultiEquip window. The Equipment tab is the 3x4 mapping grid (columns are mouse
	/// buttons, rows are modifiers); the Ammo tab is the ammo belt. Next to the inventory sits
	/// a small button that opens and closes the window.
	/// </summary>
	internal class MultiEquipGridState : UIState
	{
		private enum Tab
		{
			Equipment,
			Ammo,
		}

		// Just under the inventory rows, clear of the chest and crafting areas. Draggable anyway.
		public static readonly Vector2 DefaultPosition = new(570f, 262f);

		// Right of vanilla's ammo column, level with its first slot.
		private static readonly Vector2 ToggleButtonPosition = new(572f, 105f);

		private const float Padding = 10f;
		private const float Gap = 4f;
		private const float TitleHeight = 24f;
		private const float TabHeight = 22f;
		private const float HeaderHeight = 20f;
		private const float RowLabelWidth = 44f;
		private const float ButtonHeight = 26f;
		private const int AmmoColumns = 4;

		private static readonly Color OnColor = new(130, 235, 150);
		private static readonly Color OffColor = new(235, 140, 130);
		private static readonly Color NoModuleColor = new(170, 170, 170);
		private static readonly Color BusyColor = new(235, 210, 120);
		private static readonly Color ButtonColor = new(63, 82, 151, 200);
		private static readonly Color ButtonHoverColor = new(96, 118, 196, 230);
		private static readonly Color TabActiveColor = new(96, 118, 196, 240);
		private static readonly Color HintColor = new(200, 200, 215);

		private DraggablePanel panel;
		private UIText status;
		private string statusKey;

		private Tab tab = Tab.Equipment;
		private readonly Dictionary<Tab, PanelPage> pages = new();
		private readonly Dictionary<Tab, UITextPanel<LocalizedText>> tabButtons = new();
		private UITextPanel<LocalizedText> firstButton;
		private UITextPanel<LocalizedText> secondButton;
		private UIText ammoHint;
		private string ammoHintText;

		private float panelWidth;

		public override void OnInitialize()
		{
			float slot = ComboSlot.Size;
			panelWidth = Padding + RowLabelWidth + EquipCombo.Columns * slot + (EquipCombo.Columns - 1) * Gap + Padding;

			float tabsTop = Padding + TitleHeight;
			float pageTop = tabsTop + TabHeight + Gap;
			float pageHeight = HeaderHeight + EquipCombo.Rows * slot + (EquipCombo.Rows - 1) * Gap;
			float buttonsTop = pageTop + pageHeight + 2 * Gap;

			panel = new DraggablePanel();
			panel.SetPadding(0f);
			panel.Width.Set(panelWidth, 0f);
			panel.Height.Set(buttonsTop + 2 * ButtonHeight + Gap + Padding, 0f);
			panel.Left.Set(DefaultPosition.X, 0f);
			panel.Top.Set(DefaultPosition.Y, 0f);
			panel.Dropped += position => Main.LocalPlayer.GetModPlayer<MultiEquipPlayer>().PanelPosition = position;

			BuildHeader();
			BuildTabs(tabsTop);

			pages[Tab.Equipment] = BuildEquipmentPage(pageTop, pageHeight);
			pages[Tab.Ammo] = BuildAmmoPage(pageTop, pageHeight);

			firstButton = AddButton(buttonsTop, FirstButtonAction);
			secondButton = AddButton(buttonsTop + ButtonHeight + Gap, SecondButtonAction);
			ShowTab(Tab.Equipment);

			var toggle = new WindowToggleButton();
			toggle.Left.Set(ToggleButtonPosition.X, 0f);
			toggle.Top.Set(ToggleButtonPosition.Y, 0f);
			Append(toggle);
		}

		private void BuildHeader()
		{
			var title = new UIText("MultiEquip", 0.9f);
			title.Left.Set(Padding, 0f);
			title.Top.Set(Padding, 0f);
			panel.Append(title);

			var close = new UIImageButton(ModContent.Request<Texture2D>("Terraria/Images/UI/SearchCancel"));
			close.HAlign = 1f;
			close.Left.Set(-Padding + 4f, 0f);
			close.Top.Set(Padding - 2f, 0f);
			close.OnLeftClick += (_, _) =>
			{
				Main.LocalPlayer.GetModPlayer<MultiEquipPlayer>().WindowOpen = false;
				SoundEngine.PlaySound(SoundID.MenuClose);
			};
			panel.Append(close);

			status = new UIText("", 0.8f);
			status.Top.Set(Padding + 2f, 0f);
			status.Left.Set(-Padding - 24f, 0f);
			status.HAlign = 1f;
			panel.Append(status);
		}

		private void BuildTabs(float top)
		{
			float width = (panelWidth - 2 * Padding - Gap) / 2f;
			int index = 0;
			foreach (Tab each in Enum.GetValues<Tab>())
			{
				var button = new UITextPanel<LocalizedText>(Language.GetText($"Mods.MultiEquip.UI.Tabs.{each}"), 0.75f);
				button.SetPadding(3f);
				button.Left.Set(Padding + index * (width + Gap), 0f);
				button.Top.Set(top, 0f);
				button.Width.Set(width, 0f);
				button.Height.Set(TabHeight, 0f);
				button.OnLeftClick += (_, _) =>
				{
					if (tab != each)
					{
						ShowTab(each);
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				};
				panel.Append(button);
				tabButtons[each] = button;
				index++;
			}
		}

		private PanelPage BuildEquipmentPage(float top, float height)
		{
			PanelPage page = NewPage(top, height);
			float slot = ComboSlot.Size;
			float gridLeft = Padding + RowLabelWidth;

			string[] columnKeys = { "Left", "Middle", "Right" };
			for (int column = 0; column < EquipCombo.Columns; column++)
			{
				var header = new UIText(Language.GetText($"Mods.MultiEquip.UI.Columns.{columnKeys[column]}"), 0.75f)
				{
					TextOriginX = 0.5f,
				};
				header.Left.Set(gridLeft + column * (slot + Gap), 0f);
				header.Width.Set(slot, 0f);
				page.Append(header);
			}

			string[] rowKeys = { "None", "Ctrl", "Shift", "Alt" };
			for (int row = 0; row < EquipCombo.Rows; row++)
			{
				float rowTop = HeaderHeight + row * (slot + Gap);

				var label = new UIText(Language.GetText($"Mods.MultiEquip.UI.Rows.{rowKeys[row]}"), 0.75f);
				label.Left.Set(Padding, 0f);
				label.Top.Set(rowTop + slot / 2f - 8f, 0f);
				page.Append(label);

				for (int column = 0; column < EquipCombo.Columns; column++)
				{
					var cell = new ComboSlot(EquipCombo.Index((ComboModifier)row, (ComboButton)column));
					cell.Left.Set(gridLeft + column * (slot + Gap), 0f);
					cell.Top.Set(rowTop, 0f);
					page.Append(cell);
				}
			}

			return page;
		}

		private PanelPage BuildAmmoPage(float top, float height)
		{
			PanelPage page = NewPage(top, height);
			float slot = ComboSlot.Size;
			int rows = MultiAmmoPlayer.SlotCount / AmmoColumns;
			float gridLeft = (panelWidth - (AmmoColumns * slot + (AmmoColumns - 1) * Gap)) / 2f;

			for (int i = 0; i < MultiAmmoPlayer.SlotCount; i++)
			{
				var cell = new AmmoSlot(i);
				cell.Left.Set(gridLeft + i % AmmoColumns * (slot + Gap), 0f);
				cell.Top.Set(HeaderHeight + i / AmmoColumns * (slot + Gap), 0f);
				page.Append(cell);
			}

			// The belt is one row shorter than the equipment grid; the hint fills that space.
			ammoHint = new UIText("", 0.7f) { TextColor = HintColor };
			ammoHint.Left.Set(gridLeft, 0f);
			ammoHint.Top.Set(HeaderHeight + rows * (slot + Gap) + 2f, 0f);
			page.Append(ammoHint);

			return page;
		}

		private static PanelPage NewPage(float top, float height)
		{
			var page = new PanelPage();
			page.Top.Set(top, 0f);
			page.Width.Set(0f, 1f);
			page.Height.Set(height, 0f);
			return page;
		}

		private void ShowTab(Tab next)
		{
			if (pages[tab].Parent != null)
				panel.RemoveChild(pages[tab]);

			tab = next;
			panel.Append(pages[tab]);

			foreach ((Tab each, UITextPanel<LocalizedText> button) in tabButtons)
				button.BackgroundColor = each == tab ? TabActiveColor : ButtonColor;

			string first = tab == Tab.Equipment ? "EquipBest" : "StoreAmmo";
			string second = tab == Tab.Equipment ? "UnequipAll" : "ReturnAmmo";
			firstButton.SetText(Language.GetText($"Mods.MultiEquip.UI.Buttons.{first}"));
			secondButton.SetText(Language.GetText($"Mods.MultiEquip.UI.Buttons.{second}"));
			panel.Recalculate();
		}

		private string FirstButtonAction(Player player)
		{
			if (tab == Tab.Ammo)
			{
				int stored = player.GetModPlayer<MultiAmmoPlayer>().StoreFromInventory();
				return stored > 0
					? Language.GetTextValue("Mods.MultiEquip.Messages.StoredAmmo", stored)
					: Language.GetTextValue("Mods.MultiEquip.Messages.NoAmmoToStore");
			}

			int equipped = GridActions.EquipBest(player);
			return equipped > 0
				? Language.GetTextValue("Mods.MultiEquip.Messages.EquippedBest", equipped)
				: Language.GetTextValue("Mods.MultiEquip.Messages.NothingToEquip");
		}

		private string SecondButtonAction(Player player)
		{
			if (tab == Tab.Ammo)
				return Language.GetTextValue("Mods.MultiEquip.Messages.ReturnedAmmo", player.GetModPlayer<MultiAmmoPlayer>().ReturnToInventory());

			return Language.GetTextValue("Mods.MultiEquip.Messages.UnequippedAll", GridActions.UnequipAll(player));
		}

		private UITextPanel<LocalizedText> AddButton(float top, Func<Player, string> action)
		{
			var button = new UITextPanel<LocalizedText>(LocalizedText.Empty, 0.8f)
			{
				BackgroundColor = ButtonColor,
			};
			button.SetPadding(4f);
			button.Left.Set(Padding, 0f);
			button.Top.Set(top, 0f);
			button.Width.Set(panelWidth - 2 * Padding, 0f);
			button.Height.Set(ButtonHeight, 0f);

			button.OnMouseOver += (_, _) =>
			{
				button.BackgroundColor = ButtonHoverColor;
				SoundEngine.PlaySound(SoundID.MenuTick);
			};
			button.OnMouseOut += (_, _) => button.BackgroundColor = ButtonColor;
			button.OnLeftClick += (_, _) =>
			{
				Player player = Main.LocalPlayer;

				// Grid items can't move while one is lent to the hotbar; the belt has no such state.
				if (tab == Tab.Equipment && GridActions.IsBusy(player))
				{
					Main.NewText(Language.GetTextValue("Mods.MultiEquip.Messages.GridBusy"), BusyColor);
					return;
				}

				SoundEngine.PlaySound(SoundID.Grab);
				Main.NewText(action(player), OnColor);
			};

			panel.Append(button);
			return button;
		}

		public override void Update(GameTime gameTime)
		{
			MultiEquipPlayer multiEquip = Main.LocalPlayer.GetModPlayer<MultiEquipPlayer>();

			if (multiEquip.WindowOpen && panel.Parent == null)
				Append(panel);
			else if (!multiEquip.WindowOpen && panel.Parent != null)
				RemoveChild(panel);

			// Follows the saved spot, which also covers switching characters.
			if (panel.Parent != null && !panel.Dragging)
				panel.MoveTo(multiEquip.PanelPosition.X < 0f ? DefaultPosition : multiEquip.PanelPosition);

			UpdateStatus(multiEquip);
			UpdateAmmoHint();
			base.Update(gameTime);
		}

		private void UpdateStatus(MultiEquipPlayer multiEquip)
		{
			string key = !multiEquip.HasModule ? "NoModule" : multiEquip.Enabled ? "On" : "Off";
			if (key == statusKey)
				return;

			statusKey = key;
			status.SetText(Language.GetText($"Mods.MultiEquip.UI.Status.{key}"));
			status.TextColor = key switch
			{
				"On" => OnColor,
				"Off" => OffColor,
				_ => NoModuleColor,
			};
		}

		/// <summary>Keeps the hint in step with whatever key the player bound to cycling.</summary>
		private void UpdateAmmoHint()
		{
			List<string> keys = MultiAmmoSystem.CycleKeybind?.GetAssignedKeys(InputMode.Keyboard);
			string key = keys is { Count: > 0 } ? keys[0] : "-";
			string text = Language.GetTextValue("Mods.MultiEquip.UI.AmmoHint", key);
			if (text == ammoHintText)
				return;

			ammoHintText = text;
			ammoHint.SetText(text);
		}
	}

	/// <summary>Content area of a tab. Its empty space drags the panel like the background does.</summary>
	internal class PanelPage : UIElement
	{
	}
}
