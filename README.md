# MultiEquip

A tModLoader mod for Terraria 1.4.4 that lets you use up to 12 items at the same time by combining
the three mouse buttons with Ctrl, Shift and Alt.

![MultiEquip Module](icon.png)

## How to use

1. Every new character starts with the **MultiEquip Module**. Existing characters can craft it from
   2 Wood + 2 Stone Block at a Work Bench.
2. Equip the module in any accessory slot.
3. Open your inventory: the 3x4 grid shows up right below it. Drag it by its background or title to
   move it; the position is saved per character.
4. Put items into the cells by clicking with an item on the cursor. Click again to take it back.
5. Click in the world with a cell's combination to use its item.
6. Press **V** to turn MultiEquip on and off. You can rebind it in Settings > Controls > Mod Controls.

|              | Left | Middle | Right |
|--------------|------|--------|-------|
| No modifier  | 0    | 1      | 2     |
| Ctrl         | 3    | 4      | 5     |
| Shift        | 6    | 7      | 8     |
| Alt          | 9    | 10     | 11    |

### Behavior

- A mapped item is lent to the selected hotbar slot while it is being used and returned when you
  release the button. Animations, mana, ammo, channeled weapons and multiplayer all work as in vanilla.
- A combination with no item keeps the vanilla behavior (e.g. Ctrl + left click with an empty cell
  uses your hotbar item).
- With items in the **Ctrl** row, holding Ctrl doesn't toggle Smart Cursor; with items in the
  **Shift** row, holding Shift doesn't trigger Auto Select.
- Right click still opens chests, doors, beds and signs and talks to NPCs when you point at them.
- The grid is locked while one of its items is in use.
- Without the module equipped, the grid still shows up while it holds items, so nothing gets stuck.
- If the game saves, you die or you leave the world mid-use, the lent item goes back to the grid.

### Grid buttons and favorites

- **Alt + click** a filled cell to favorite it (gold frame and star). Favorited cells are never touched by
  the buttons below. The mark is saved with the character.
- **Equip best** fills every unfavorited cell with the best items from the grid and the main inventory
  (favorited inventory items are left alone). It first takes one item of every kind, in this priority:
  sword, magic, bow, gun, pickaxe, axe, hammer, spear, yoyo, flail, boomerang, whip, marksman, minion,
  sentry. Kinds a favorited cell already has are skipped in that first pass. Remaining cells get the next
  best of each kind in turn. Tools are ranked by power, weapons by damage per second.
  Preferred cells: sword on left click, bow on middle, magic on right, axe on Ctrl + left, pickaxe on
  Shift + left, hammer on Alt + left. Everything else takes the first free cell.
- **Unequip all** sends every unfavorited item back to the inventory.
- Items that don't fit in the inventory drop at the player's feet. Both buttons wait while an item is in use.

### Window

The window has two tabs, **Items** (the grid) and **Ammo** (the belt below). The **X** in its corner closes it and
the Module button to the right of vanilla's ammo column opens or closes it again. Whether it is open is saved per character.

## MultiAmmo: the ammo belt

The **Ammo** tab holds 12 ammo stacks. While the MultiEquip Module is worn, the belt feeds every weapon before
the inventory does: a bow fires the belt's chosen arrow, a gun its chosen bullet, a launcher its chosen rocket, and
the shot is taken from that belt stack.

- **Choose**: right click a belt slot to make it the chosen ammo of its type (yellow frame = what the weapon in
  hand fires, green frame = chosen for another weapon type).
- **Cycle**: press **G** to move the weapon in hand to the next matching belt ammo, **Shift + G** to go back. The
  new ammo and its count pop up over the player. Rebind it in Controls > Mod Controls (*Cycle ammo*).
- When the chosen stack runs out, the next matching one in the belt takes over; with none left, vanilla falls back
  to the inventory as usual.
- **Store ammo** pulls every ammo stack from the inventory and ammo slots into the belt, topping up matching
  stacks first. Favorited items, coins and placeable ammo (sand for the Sandgun) stay where they are.
- **Return ammo** sends every unfavorited stack back (vanilla puts it in the ammo slots first).
- Alt + click favorites a belt slot, as in the grid.
- Order copies (Bow, Gun, Marksman) fire the chosen belt ammo too, still without spending it.
- Vanilla's ammo counter on the hotbar only counts the inventory, not the belt.

How it works: `Common/Ammo/MultiAmmoSystem.cs` hooks `Player.ChooseAmmo` (`On_Player.ChooseAmmo`). Every shot, the
"has ammo" check and the Order copies ask that method which stack to use, and `PickAmmo` spends from the stack it
returns, so answering with a belt stack is enough.

## Order amulets

Each Order amulet (accessory) makes the grid items of one kind work together. While you use an item of
that kind, from the grid or the hotbar, every **other** grid item of the same kind shows up as a spectral
copy around you. Copies fade out shortly after you stop. Orders work even with the V toggle off.

| Amulet | Items (how they are sorted) | What the copies do |
|---|---|---|
| Sword | melee weapons not listed below | Take turns lunging at the enemy nearest the cursor (or toward the cursor), sweeping the blade. Beam swords also fire their beam. |
| Spear | melee with a spear or shortsword projectile | Take turns stabbing straight at the target. |
| Yoyo | melee with a yoyo projectile | Fly to the target and spin around it, hitting as they pass. |
| Flail | melee with a flail projectile | Take turns crashing into the target, spinning. |
| Boomerang | melee with a boomerang projectile | Throw their own boomerang at the cursor. |
| Whip | summon whips | Take turns lashing the target. |
| Magic | magic damage | Cast their spell at the cursor on their own use time. No mana cost. |
| Bow | ranged, arrow ammo | Fire at the cursor on their own use time. No ammo spent, but it must be in the inventory. |
| Gun | ranged, bullet ammo | Same as bows. |
| Marksman | other ranged (launchers, flamethrowers, dart guns...) | Same as bows. |
| Summoning | minion staffs | Summon their minion once per use, within the minion limit. |
| Sentry | sentry staffs | Place their sentry once per use, within the sentry limit. |
| Pickaxe | pickaxe power | Gather around the targeted block and hit it; damage adds up with the player's. |
| Axe | axe power | Same, on the targeted tree. |
| Hammer | hammer power | Same, on the targeted wall (blocks are skipped so their shape never changes). |

Tool power wins over damage type, so a pickaxe is always in the Pickaxe Order. Items with several tool
powers count as the first of pickaxe, axe, hammer, and each copy only uses the power of its own Order.
A few weapons with a custom projectile land in the Sword Order (e.g. Flairon, Shadowflame Knife).

Channeled and held weapons (Last Prism, Charged Blaster Cannon, Laser Machinegun, Magic Missile, Rainbow
Rod) can't fire away from the player, so they never join as copies. They can still be the item you use.

Recipes: 1 Chain + 5 Iron/Lead Bar at an Anvil, plus: Wooden Sword (Sword), Topaz (Spear), 10 Cobweb
(Yoyo), 1 Chain (Flail), Sapphire (Boomerang), Ruby (Whip), 3 Fallen Stars (Magic), Wooden Bow (Bow),
Diamond (Gun), 10 Gel (Marksman), Amber (Summoning), Amethyst (Sentry), 25 Stone Blocks (Pickaxe),
25 Wood (Axe) or Wooden Hammer (Hammer).

The **Order of Everything** combines all 15 amulets at a Tinkerer's Workshop and grants every Order from a
single accessory slot.

How it works: copies are `OrderCompanion` projectiles. Shots and tool hits run vanilla's own (private)
`ItemCheck_Shoot`, `ItemCheck_UseMiningTools_ActuallyUseMiningTool` and `ItemCheck_UseMiningTools_TryHittingWall`
through reflection (`Common/Orders/VanillaActions.cs`), so spreads, ammo conversion, mod hooks and tile
damage behave exactly as when the player uses the item.

## Testing items

Turn on **Enable testing items** in the mod config (server side) to unlock their recipes: 1 Dirt Block
each, no crafting station. None of them is consumed.

- **Tester's Elixir**: life 500 and mana 200 (counts as every crystal and fruit consumed).
- **Tester's Grimoire**: 12 magic weapons (Wand of Sparking, Amethyst Staff, Vilethorn, Magic Missile,
  Water Bolt, Aqua Scepter, Flower of Fire, Demon Scythe, Space Gun, Crystal Storm, Golden Shower and
  Rainbow Rod).
- **Supreme Tester's Grimoire**: the 12 strongest magic weapons (Last Prism, Lunar Flare,
  Nebula Arcanum, Nebula Blaze, Razorblade Typhoon, Bubble Gun, Nightglow, Betsy's Wrath,
  Charged Blaster Cannon, Laser Machinegun, Razorpine and Blizzard Staff).
- **Amulet of Infinite Mana** (accessory): spells cost no mana and the mana bar stays full.
- **Tester's Crates**, one per Order besides magic, each spanning early game to endgame:
  swords (12), spears (11), yoyos (12), flails (9), boomerangs (11), whips (9), bows (12, plus an Endless
  Quiver), guns (12, plus an Endless Musket Pouch), marksman weapons (12, plus seeds, gel, darts, fallen
  stars and rockets), minion staffs (12), sentry staffs (5), pickaxes (12), axes (12) and hammers (11).
- **Tester's Ammo Crate**: 999 each of 4 arrow, 5 bullet and 3 rocket types, to fill and cycle the ammo belt.
- **Tester's Crate of Everything**: one of every item in the mod (built from the loaded content, so new items
  join automatically).

## API for other mods

Other mods read this one through `Mod.Call`, with no assembly reference, so both sides build on their own.
The current **API version is 1**; it goes up whenever these commands change in a way that breaks callers.
The first argument is always the command name (case-insensitive).

| Command | Arguments | Returns |
|---|---|---|
| `ApiVersion` | — | `int`: the version above |
| `MultiEquipActive` | `Player` | `bool`: module worn **and** the V toggle on. While true, MultiEquip owns the middle mouse button |
| `GetOrderTwins` | `Player`, `Item` weapon | `Item[]`: grid items of the weapon's Order, in grid order, the weapon itself (by reference) aside. Empty when the amulet isn't worn or the item has no Order, never `null` |
| `GetCompanionPosition` | `Player`, `Item` twin | `Vector2?`: the center of that item's floating copy, or `null` while it has none |
| `SummonCompanions` | `Player`, `Item` weapon, `int` ticks | `bool`: opens a window of `ticks` ticks in which the weapon counts as being used, so its copies come out and act as usual. False without the module, without the amulet, with an item that has no Order, or with `ticks <= 0` |

`SummonCompanions` exists for attacks that aren't item uses, such as another mod's special moves. The window
ends on its own, and also when the held item changes, when the player dies or when the world is left. A real
item use always takes over, and the copies are never duplicated. Like the rest of the Order system, it only
does anything on the owner's client.

An unknown command, a wrong number of arguments or a wrong type answers `null` and logs a warning; `Call`
never throws at the caller.

## Building

Clone the project into `ModSources\MultiEquip` (or link it there with a directory junction). Build it from tModLoader's *Workshop > Develop Mods* menu, or run `dotnet build`
from `ModSources\MultiEquip`, which writes `Mods\MultiEquip.tmod`. tModLoader must be closed (or the
mod disabled) for the build to replace the `.tmod`.

### Art

The module sprite (`Content/Items/MultiEquipModule.png`, 48x48) and the mod icon (`icon.png`, 80x80)
are generated by `Assets/Tools/make-icon.ps1` from four vanilla Terraria item sprites (Items 509, 510, 653 and 654), which are
not included in this repository: extract them from your own Terraria installation into a folder of your choice and pass it as `-AssetDir`. The four tools
are rotated in 90 degree steps into a star, heads recolored to one metal palette and handles to gold.

```powershell
powershell -ExecutionPolicy Bypass -File .\Assets\Tools\make-icon.ps1 -AssetDir <folder with Item_509/510/653/654.png> -OutItem .\Content\Items\MultiEquipModule.png -OutIcon .\icon.png
```

The 15 Order amulets and the Order of Everything (`Content/Items/Orders/*.png`, 26x42) come from `Assets/Tools/make-order-amulets.ps1`:
the Cross Necklace chain (vanilla `Item_554.png`, also supplied through `-AssetDir`) recolored to the same gold, holding a medallion in the Order's color with a glyph.
Each Order is one hue in the script; it prints the light tone that `OrderRules.GlowColor` uses for the
copies' glow, so update both together.

```powershell
powershell -ExecutionPolicy Bypass -File .\Assets\Tools\make-order-amulets.ps1 -AssetDir <folder with Item_554.png> -OutDir .\Content\Items\Orders
```

`Assets/` (the tool scripts) is excluded from the packaged mod through `buildIgnore` in `build.txt`.
