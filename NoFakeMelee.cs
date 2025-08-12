using System.ComponentModel;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace NoFakeMelee
{
	public class NoFakeMelee : Mod
	{
        //Used for Distance rule, listed here so I can easily change the max distance
        public static readonly int DistanceCheck = 10;
    }

    //Represents the True Melee restrictions/rules.
    public enum TrueMeleeType : byte
    {
        Distance = 0, //Distance rule (<10 tiles)
        Anchor = 1, //Hitbox overlapping rule (getRect().Intersects(Player.getRect()))
        Item = 2, //Item hitbox rule (Item.noMelee)
        //SpriteAnchor is unused, but is something I may add in the future, since weapons like spears don't have their actual hitbox overlapping with the player
        //SpriteAnchor = ?
        Wizardry = 3, //Projectile ON USE rule (Item.shoot==0)
        Projectile = 4 //Melee projectile rule (proj.DamageType is DamageClass.Melee ? proj.Kill())
    }

    //Insignificant for mod operation, only provided for user to have config options
    public class TrueMeleeConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;
        public static TrueMeleeConfig Instance { get; private set; }
        public override void OnLoaded() => Instance = this;

        [DrawTicks]
        [DefaultValue(TrueMeleeType.Wizardry)]
        public TrueMeleeType FakeMelee;
        [DefaultValue(true)]
        public bool Cumulative;

        public bool RuleApplies(TrueMeleeType rule)
        {
            if (Cumulative)
                return FakeMelee >= rule;
            return FakeMelee == rule;
        }
    }

    //This modifies ALL items that exist in the game, vanilla and modded
    public class MeleeItem : GlobalItem
    {
        //Prevents melee weapons from spawning projectiles if Wizardry or Projectile rule is set
        public override bool CanShoot(Item item, Player player)
        {
            if (item.DamageType.CountsAsClass(DamageClass.Melee) && (TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Wizardry) || TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Projectile)))
            {
                return false;
            }
            return base.CanShoot(item, player);
        }
        //Item damage becomes 0 if it does not have a damaging Item hitbox (ie, if item.noMelee, as seen below), and the Item hitbox rule is set
        public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
        {
            if (item.DamageType.CountsAsClass(DamageClass.Melee) && item.noMelee && TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Item))
            {
                //Yeah, I probably could just do 'damage *= 0' but I need to send a message that the result is ZERO
                damage = new StatModifier(0, 0, 0, 0);
            }
        }
    }
    
    //This modified ALL projectiles that exist in the game, vanilla and modded
    public class MeleeProj : GlobalProjectile
    {
        //Prevents melee projectiles from being spawned if the Projectile rule is set
        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee))
            {
                if (TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Projectile))
                {
                    projectile.damage = 0;
                    projectile.friendly = false;
                    projectile.Kill();
                }
            }
        }
        //Prevents melee projectiles from dealing damage if Distance rule is set, or Anchor (overlap) rule is set, and their respective conditions are met
        public override bool? CanDamage(Projectile projectile)
        {
            bool? result = base.CanDamage(projectile);
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee))
            {
                Player owner = Main.player[projectile.owner];
                if (TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Distance) && projectile.DistanceSQ(owner.position) > (NoFakeMelee.DistanceCheck * 16 * NoFakeMelee.DistanceCheck * 16))
                    result = false;
                if (TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Anchor) && !projectile.getRect().Intersects(owner.getRect()))
                    result = false;
            }
            return result;
        }
        //Prevents melee projectiles from dealing damage if Distance rule is set, and the target is too far away
        public override bool? CanHitNPC(Projectile projectile, NPC target)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Distance))
            {
                if(target.DistanceSQ(Main.player[projectile.owner].position) > (NoFakeMelee.DistanceCheck * 16 * NoFakeMelee.DistanceCheck * 16))
                    return false;
            }
            return base.CanHitNPC(projectile, target);
        }
        //Prevents melee projectiles from dealing damage if Distance rule is set, and the target is too far away
        public override bool CanHitPlayer(Projectile projectile, Player target)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Distance))
            {
                if (target.DistanceSQ(Main.player[projectile.owner].position) > (NoFakeMelee.DistanceCheck * 16 * NoFakeMelee.DistanceCheck * 16))
                    return false;
            }
            return base.CanHitPlayer(projectile, target);
        }
        //Prevents melee projectiles from dealing damage if Distance rule is set, and the target is too far away
        public override bool CanHitPvp(Projectile projectile, Player target)
        {
            if (projectile.friendly && projectile.DamageType.CountsAsClass(DamageClass.Melee) && TrueMeleeConfig.Instance.RuleApplies(TrueMeleeType.Distance))
            {
                if (target.DistanceSQ(Main.player[projectile.owner].position) > (NoFakeMelee.DistanceCheck * 16 * NoFakeMelee.DistanceCheck * 16))
                    return false;
            }
            return base.CanHitPvp(projectile, target);
        }
    }
}