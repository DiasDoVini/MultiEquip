using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MultiEquip.Common;
using MultiEquip.Common.Orders;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace MultiEquip.Content.Projectiles
{
	/// <summary>
	/// Spectral copy of a grid item fighting or mining next to the player.
	/// ai[0] = grid slot, ai[1] = item type (so every client can draw it), ai[2] = OrderKind.
	/// Only the owner runs the behavior; other clients just draw it where the owner syncs it.
	/// </summary>
	public class OrderCompanion : ModProjectile
	{
		private const int LingerTicks = 40;
		private const int FadeTicks = 12;
		private const float OrbitRadius = 58f;
		private const float YoyoRadius = 26f;

		private int Slot => (int)Projectile.ai[0];
		private int ItemType => (int)Projectile.ai[1];
		private OrderKind Kind => (OrderKind)(int)Projectile.ai[2];
		private CompanionStyle Style => OrderRules.StyleOf(Kind);

		private int age;
		private int linger = LingerTicks;
		private int actionTimer;
		private int orbitIndex;
		private int orbitCount = 1;

		private int lungeTimer;
		private int lungeDuration;
		private Vector2 lungeTarget;
		private float swingSide = 1f;

		private float spin;
		private bool atTarget;
		private bool summoned;
		private bool flipSprite;

		// Only the drawn item matters; the projectile texture itself is never used.
		public override string Texture => "MultiEquip/Content/Items/MultiEquipModule";

		private bool Swinging => lungeTimer > 0;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 6;
			ProjectileID.Sets.TrailingMode[Type] = 2;
		}

		public override void SetDefaults()
		{
			Projectile.width = 36;
			Projectile.height = 36;
			Projectile.friendly = true;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = 2;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.Opacity = 0f;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead)
			{
				Projectile.Kill();
				return;
			}

			// The owner decides when a companion leaves; everyone else keeps it until told otherwise.
			Projectile.timeLeft = 2;
			age++;

			if (Projectile.owner != Main.myPlayer)
			{
				Projectile.Opacity = Math.Min(1f, age / (float)FadeTicks);
				return;
			}

			Item item = owner.GetModPlayer<MultiEquipPlayer>().Slots[Slot];
			if (item.IsAir || item.type != ItemType)
			{
				Projectile.Kill();
				return;
			}

			OrderPlayer orders = owner.GetModPlayer<OrderPlayer>();
			int index = orders.CompanionIndex(Slot);
			bool active = orders.ActiveKind == Kind && index >= 0;

			if (active)
			{
				linger = LingerTicks;
				orbitIndex = index;
				orbitCount = orders.ActiveSlots.Count;
			}
			else if (--linger <= 0)
			{
				Projectile.Kill();
				return;
			}

			if (age == 1)
				OnSummoned(owner);

			Projectile.Opacity = Math.Min(1f, Math.Min(age, linger) / (float)FadeTicks);

			switch (Style)
			{
				case CompanionStyle.Slash:
				case CompanionStyle.Thrust:
					LungeBehavior(owner, orders, item, active);
					break;
				case CompanionStyle.Orbit:
					OrbitBehavior(owner, orders, item, active);
					break;
				case CompanionStyle.Shooter:
					ShooterBehavior(owner, item, active);
					break;
				case CompanionStyle.Summoner:
					SummonerBehavior(owner, item, active);
					break;
				default:
					ToolBehavior(owner, orders, item, active);
					break;
			}

			// Positions drift between clients otherwise; a light periodic sync is enough for visuals.
			if (Main.netMode != NetmodeID.SinglePlayer && (age + Projectile.whoAmI) % 12 == 0)
				Projectile.netUpdate = true;
		}

		private void OnSummoned(Player owner)
		{
			Projectile.Center = owner.Center;

			// Stagger the first action so the whole group doesn't strike on the same frame.
			actionTimer = 1 + orbitIndex * 5;
			swingSide = orbitIndex % 2 == 0 ? 1f : -1f;

			Color glow = OrderRules.GlowColor(Kind);
			for (int i = 0; i < 10; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.RainbowMk2, Main.rand.NextVector2Circular(3f, 3f), 0, glow, 0.9f);
				dust.noGravity = true;
			}
		}

		private Vector2 OrbitPosition(Player owner)
		{
			float angle = MathHelper.TwoPi * orbitIndex / Math.Max(1, orbitCount) - MathHelper.PiOver2 + age * 0.02f;
			float radius = OrbitRadius + orbitCount * 3f;
			Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.75f) * radius;
			return owner.MountedCenter + offset + new Vector2(0f, MathF.Sin(age * 0.08f + orbitIndex) * 4f);
		}

		private void MoveTowards(Vector2 target, float lerp)
		{
			Projectile.velocity = (target - Projectile.Center) * lerp;
		}

		/// <summary>Where melee copies strike: the shared target, or a point toward the cursor.</summary>
		private static Vector2 StrikePoint(Player owner, OrderPlayer orders, float fallbackDistance)
		{
			if (orders.Target is NPC { active: true } target)
				return target.Center;

			Vector2 toCursor = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX * owner.direction);
			return owner.MountedCenter + toCursor * fallbackDistance;
		}

		private void UpdateDamage(Player owner, Item item)
		{
			Projectile.damage = owner.GetWeaponDamage(item);
			Projectile.knockBack = owner.GetWeaponKnockback(item);
			Projectile.CritChance = owner.GetWeaponCrit(item);
			Projectile.DamageType = item.DamageType;
		}

		// Swords sweep, flails spin, whips lash, spears stab straight in and out.
		private void LungeBehavior(Player owner, OrderPlayer orders, Item item, bool active)
		{
			Vector2 home = OrbitPosition(owner);
			UpdateDamage(owner, item);

			if (Swinging)
			{
				// Follow a moving target through the strike.
				if (orders.Target is NPC { active: true } target)
					lungeTarget = target.Center;

				lungeTimer--;
				float progress = 1f - lungeTimer / (float)lungeDuration;

				Vector2 position = Vector2.Lerp(home, lungeTarget, MathF.Sin(progress * MathHelper.Pi));
				Projectile.velocity = position - Projectile.Center;

				float strikeAngle = (lungeTarget - home).ToRotation() + MathHelper.PiOver4;
				Projectile.rotation = Kind switch
				{
					OrderKind.Spear => strikeAngle,
					OrderKind.Flail => strikeAngle + progress * MathHelper.TwoPi * 2f * swingSide,
					_ => strikeAngle + MathHelper.Lerp(-1.1f, 1.1f, progress) * swingSide,
				};
				return;
			}

			MoveTowards(home, 0.25f);

			// Resting weapons point outward, forming a star around the player.
			Projectile.rotation = (Projectile.Center - owner.MountedCenter).ToRotation() + MathHelper.PiOver4;

			if (active && --actionTimer <= 0)
				StartLunge(owner, orders, item);
		}

		private void StartLunge(Player owner, OrderPlayer orders, Item item)
		{
			lungeTarget = StrikePoint(owner, orders, 150f);
			lungeDuration = Math.Max(14, CombinedHooks.TotalAnimationTime(item.useAnimation, owner, item));
			lungeTimer = lungeDuration;
			actionTimer = lungeDuration + 4;
			swingSide = -swingSide;

			// One hit per enemy per lunge.
			Projectile.localNPCHitCooldown = lungeDuration;
			Projectile.ResetLocalNPCHitImmunity();

			SoundEngine.PlaySound(item.UseSound, Projectile.Center);

			// Beam swords (Terra Blade, Enchanted Sword...) also fire from the copy.
			if (Kind == OrderKind.Sword && !item.noMelee && OrderRules.CanShootFromCompanion(item, allowSummons: false))
				VanillaActions.Shoot(owner, item, Projectile.Center);
		}

		// Yoyos fly out to the target and circle it, hitting as they pass.
		private void OrbitBehavior(Player owner, OrderPlayer orders, Item item, bool active)
		{
			UpdateDamage(owner, item);
			Projectile.localNPCHitCooldown = 10;
			spin += 0.45f;
			Projectile.rotation = spin;

			if (!active)
			{
				atTarget = false;
				MoveTowards(OrbitPosition(owner), 0.2f);
				return;
			}

			float angle = MathHelper.TwoPi * orbitIndex / Math.Max(1, orbitCount) + age * 0.18f;
			Vector2 anchor = StrikePoint(owner, orders, 130f) + angle.ToRotationVector2() * YoyoRadius;
			MoveTowards(anchor, 0.3f);
			atTarget = Vector2.Distance(Projectile.Center, anchor) < 48f;
		}

		private void ShooterBehavior(Player owner, Item item, bool active)
		{
			MoveTowards(OrbitPosition(owner), 0.25f);
			PointAt(item, Main.MouseWorld - Projectile.Center);

			if (active && --actionTimer <= 0)
			{
				VanillaActions.Shoot(owner, item, Projectile.Center);
				actionTimer = Math.Max(2, CombinedHooks.TotalUseTime(item.useTime, owner, item));
			}
		}

		// Staffs summon once per call; using the staff again after the copies leave summons again.
		private void SummonerBehavior(Player owner, Item item, bool active)
		{
			MoveTowards(OrbitPosition(owner), 0.25f);
			PointAt(item, Main.MouseWorld - Projectile.Center);

			if (!active || summoned || --actionTimer > 0)
				return;

			summoned = true;

			// Vanilla grants the minion buff on use, not on shoot; minions despawn without it.
			if (item.buffType > 0)
				owner.AddBuff(item.buffType, 3600);

			VanillaActions.Shoot(owner, item, Projectile.Center);
		}

		private void PointAt(Item item, Vector2 direction)
		{
			float angle = direction.ToRotation();
			if (OrderRules.IsDiagonalSprite(item))
			{
				Projectile.rotation = angle + MathHelper.PiOver4;
				flipSprite = false;
			}
			else
			{
				// Guns, bows and tomes face right; mirror them instead of drawing them upside down.
				Projectile.rotation = angle;
				flipSprite = direction.X < 0f;
			}
		}

		private void ToolBehavior(Player owner, OrderPlayer orders, Item item, bool active)
		{
			int tileX = Player.tileTargetX;
			int tileY = Player.tileTargetY;
			bool working = active && orders.ToolTargetValid;

			Vector2 tileCenter = new Point(tileX, tileY).ToWorldCoordinates();
			Vector2 station = OrbitPosition(owner);
			if (working)
			{
				// Gather around the targeted tile, each copy on its own side.
				float angle = MathHelper.TwoPi * orbitIndex / Math.Max(1, orbitCount) - MathHelper.PiOver2;
				station = tileCenter + angle.ToRotationVector2() * (26f + orbitCount * 2f);
			}

			MoveTowards(station, 0.3f);

			spin += working ? 0.35f : 0.08f;
			Vector2 toTile = working ? tileCenter - Projectile.Center : Projectile.Center - owner.MountedCenter;
			Projectile.rotation = toTile.ToRotation() + MathHelper.PiOver4 + MathF.Sin(spin) * (working ? 0.7f : 0.15f);

			if (working && --actionTimer <= 0)
			{
				VanillaActions.Mine(owner, item, Kind, tileX, tileY);

				float useTime = CombinedHooks.TotalUseTime(item.useTime, owner, item);
				if (Kind == OrderKind.Pickaxe)
					useTime *= owner.pickSpeed;
				actionTimer = Math.Max(4, (int)useTime);
			}
		}

		public override bool? CanDamage() => Style switch
		{
			CompanionStyle.Slash or CompanionStyle.Thrust => Swinging,
			CompanionStyle.Orbit => atTarget,
			_ => false,
		};

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			// Yoyos hit with their body; blades along their length.
			if (Style == CompanionStyle.Orbit)
				return projHitbox.Intersects(targetHitbox);

			Item sample = ContentSamples.ItemsByType[ItemType];
			float length = new Vector2(sample.width, sample.height).Length() * sample.scale;
			Vector2 blade = (Projectile.rotation - MathHelper.PiOver4).ToRotationVector2() * length * 0.5f;
			float collisionPoint = 0f;

			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
				Projectile.Center - blade, Projectile.Center + blade, 16f, ref collisionPoint);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Main.instance.LoadItem(ItemType);
			Texture2D texture = TextureAssets.Item[ItemType].Value;
			Rectangle frame = Main.itemAnimations[ItemType]?.GetFrame(texture) ?? texture.Frame();
			Vector2 origin = frame.Size() / 2f;
			float scale = ContentSamples.ItemsByType[ItemType].scale;
			SpriteEffects effects = flipSprite ? SpriteEffects.FlipVertically : SpriteEffects.None;

			// Alpha 0 makes these draws additive: a colored halo and, mid-strike, a fading trail.
			Color glow = OrderRules.GlowColor(Kind) with { A = 0 };

			if (Swinging || atTarget)
			{
				for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
				{
					if (Projectile.oldPos[i] == Vector2.Zero)
						continue;

					float fade = 1f - i / (float)Projectile.oldPos.Length;
					Vector2 trailPosition = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
					Main.EntitySpriteDraw(texture, trailPosition, frame, glow * (0.45f * fade * Projectile.Opacity), Projectile.oldRot[i], origin, scale, effects);
				}
			}

			Vector2 position = Projectile.Center - Main.screenPosition;
			for (int i = 0; i < 4; i++)
			{
				Vector2 offset = (MathHelper.PiOver2 * i).ToRotationVector2() * 2f;
				Main.EntitySpriteDraw(texture, position + offset, frame, glow * (0.6f * Projectile.Opacity), Projectile.rotation, origin, scale, effects);
			}

			// Half lit, half self-glowing, so copies stay readable in dark caves.
			Color body = Color.Lerp(lightColor, Color.White, 0.5f) * (0.9f * Projectile.Opacity);
			Main.EntitySpriteDraw(texture, position, frame, body, Projectile.rotation, origin, scale, effects);
			return false;
		}
	}
}
