using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Xna.Framework;

using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace TrueMelee
{
	public class TrueMelee : Mod
	{

        public static readonly int DistanceCheck = 10;
        public enum TrueMeleeType : byte
        {
            Distance,
            Item,
            Anchor,
            Wizardry,
            Projectile
        }
    }

    public class TrueMeleeConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;
        public static TrueMeleeConfig Instance { get; private set; }
        public override void OnLoaded() => Instance = this;

        public TrueMelee.TrueMeleeType FakeMelee;
        public bool Cumulative;

        public bool RuleApplies(TrueMelee.TrueMeleeType rule)
        {
            if (Cumulative)
                return FakeMelee >= rule;
            return FakeMelee == rule;
        }
    }

    public class MeleeItem : GlobalItem
    {
        public override bool CanShoot(Item item, Player player)
        {
            if (item.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Wizardry))
            {
                return false;
            }
            return base.CanShoot(item, player);
        }
        public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
        {
            if (item.DamageType.CountsAsClass(DamageClass.Melee) && item.noMelee && TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Item))
            {
                //Yeah, I probably could just do 'damage *= 0' but I need to send a message that the result is ZERO
                damage = new StatModifier(0, 0, 0, 0);
            }
        }
    }
    public class MeleeProj : GlobalProjectile
    {
        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee))
            {
                bool shouldKill = false;
                if (TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Projectile))
                {
                    shouldKill = true;
                }
                else if (TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Wizardry) && source is IEntitySource_WithStatsFromItem itemSource)
                {
                    shouldKill = true;
                }

                if (shouldKill)
                {
                    projectile.damage = 0;
                    projectile.friendly = false;
                    projectile.timeLeft = Math.Min(projectile.timeLeft, 1200);
                    projectile.netUpdate = true;
                }
            }
        }
        public override bool? CanDamage(Projectile projectile)
        {
            bool? result = base.CanDamage(projectile);
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee))
            {
                Player owner = Main.player[projectile.owner];
                if (TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Distance) && projectile.DistanceSQ(owner.position) > (TrueMelee.DistanceCheck * 16 * TrueMelee.DistanceCheck * 16))
                    result = false;
                if (TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Anchor) && !projectile.getRect().Intersects(owner.getRect()))
                    result = false;
            }
            return result;
        }
        public override bool? CanHitNPC(Projectile projectile, NPC target)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Distance))
            {
                if(target.DistanceSQ(Main.player[projectile.owner].position) > (TrueMelee.DistanceCheck * 16 * TrueMelee.DistanceCheck * 16))
                    return false;
            }
            return base.CanHitNPC(projectile, target);
        }
        public override bool CanHitPlayer(Projectile projectile, Player target)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Distance))
            {
                if (target.DistanceSQ(Main.player[projectile.owner].position) > (TrueMelee.DistanceCheck * 16 * TrueMelee.DistanceCheck * 16))
                    return false;
            }
            return base.CanHitPlayer(projectile, target);
        }
        public override bool CanHitPvp(Projectile projectile, Player target)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMelee.TrueMeleeType.Distance))
            {
                if (target.DistanceSQ(Main.player[projectile.owner].position) > (TrueMelee.DistanceCheck * 16 * TrueMelee.DistanceCheck * 16))
                    return false;
            }
            return base.CanHitPvp(projectile, target);
        }
    }
}