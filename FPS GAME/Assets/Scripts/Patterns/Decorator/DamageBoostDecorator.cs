using UnityEngine;

// DECORATOR PATTERN - Concrete decorator: each bullet does more damage.
public class DamageBoostDecorator : WeaponStatsDecorator
{
    private readonly float damageMultiplier;

    public DamageBoostDecorator(IWeaponStats wrappedStats, float damageMultiplier = 1.5f) : base(wrappedStats)
    {
        this.damageMultiplier = damageMultiplier;
    }

    public override string Description => wrappedStats.Description + " + Damage Boost";
    public override int Damage => Mathf.RoundToInt(wrappedStats.Damage * damageMultiplier);
}
