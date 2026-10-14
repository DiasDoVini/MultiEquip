using System;
using MultiEquip.Common.Orders;
using Terraria;
using Terraria.ModLoader;

namespace MultiEquip.Common
{
	/// <summary>
	/// Answers Mod.Call, so other mods can read this one without referencing its assembly.
	/// Commands (the first argument is always the command name, case-insensitive):
	/// <list type="bullet">
	/// <item>"ApiVersion" -> int</item>
	/// <item>"MultiEquipActive", Player -> bool (module worn and the V toggle on)</item>
	/// <item>"GetOrderTwins", Player, Item -> Item[] (grid items of the same Order, never null)</item>
	/// <item>"GetCompanionPosition", Player, Item -> Vector2? (where that item's copy floats)</item>
	/// <item>"SummonCompanions", Player, Item, int -> bool (treat the item as used for N ticks)</item>
	/// </list>
	/// Anything unknown, miscounted or mistyped answers null instead of throwing.
	/// </summary>
	public static class MultiEquipApi
	{
		/// <summary>Raise this whenever the commands above change in a way that breaks callers.</summary>
		public const int Version = 1;

		public static object Call(Mod mod, object[] args)
		{
			if (args == null || args.Length == 0)
				return null;

			if (args[0] is not string command)
			{
				Warn(mod, $"first argument must be the command name as a string, got {Describe(args[0])}.");
				return null;
			}

			try
			{
				return Dispatch(mod, command, args);
			}
			catch (Exception exception)
			{
				// A call from another mod must never take this one down.
				Warn(mod, $"command '{command}' failed: {exception}");
				return null;
			}
		}

		private static object Dispatch(Mod mod, string command, object[] args) => command.ToLowerInvariant() switch
		{
			"apiversion" => Version,
			"multiequipactive" => Active(mod, command, args),
			"getordertwins" => Twins(mod, command, args),
			"getcompanionposition" => CompanionPosition(mod, command, args),
			"summoncompanions" => SummonCompanions(mod, command, args),
			_ => Unknown(mod, command),
		};

		private static object Active(Mod mod, string command, object[] args)
		{
			if (!Expects(mod, command, args, 2) || !Read(mod, command, args, 1, out Player player))
				return null;

			return player.GetModPlayer<MultiEquipPlayer>() is { HasModule: true, Enabled: true };
		}

		private static object Twins(Mod mod, string command, object[] args)
		{
			if (!Expects(mod, command, args, 3)
				|| !Read(mod, command, args, 1, out Player player)
				|| !Read(mod, command, args, 2, out Item weapon))
			{
				return null;
			}

			return player.GetModPlayer<OrderPlayer>().GetTwins(weapon);
		}

		private static object CompanionPosition(Mod mod, string command, object[] args)
		{
			if (!Expects(mod, command, args, 3)
				|| !Read(mod, command, args, 1, out Player player)
				|| !Read(mod, command, args, 2, out Item twin))
			{
				return null;
			}

			// Boxes as a Vector2, or stays null when that item has no copy out.
			return player.GetModPlayer<OrderPlayer>().CompanionPosition(twin);
		}

		private static object SummonCompanions(Mod mod, string command, object[] args)
		{
			if (!Expects(mod, command, args, 4)
				|| !Read(mod, command, args, 1, out Player player)
				|| !Read(mod, command, args, 2, out Item weapon)
				|| !Read(mod, command, args, 3, out int ticks))
			{
				return null;
			}

			return player.GetModPlayer<OrderPlayer>().BeginExternalUse(weapon, ticks);
		}

		private static object Unknown(Mod mod, string command)
		{
			Warn(mod, $"unknown command '{command}'.");
			return null;
		}

		private static bool Expects(Mod mod, string command, object[] args, int count)
		{
			if (args.Length == count)
				return true;

			Warn(mod, $"command '{command}' takes {count} argument(s), got {args.Length}.");
			return false;
		}

		/// <summary>Reads one argument; a missing or mistyped one is reported and refused.</summary>
		private static bool Read<T>(Mod mod, string command, object[] args, int index, out T value)
		{
			if (args[index] is T read)
			{
				value = read;
				return true;
			}

			Warn(mod, $"command '{command}' expects {typeof(T).Name} at argument {index}, got {Describe(args[index])}.");
			value = default;
			return false;
		}

		private static string Describe(object argument) => argument == null ? "null" : argument.GetType().Name;

		private static void Warn(Mod mod, string message) => mod.Logger.Warn("Mod.Call: " + message);
	}
}
