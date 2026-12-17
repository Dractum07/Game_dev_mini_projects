// DECORATOR PATTERN - Concrete decorator: rapid fire shortens the time between shots.
public class RapidFireDecorator : WeaponStatsDecorator
{
    private readonly float fireRateMultiplier;

    public RapidFireDecorator(IWeaponStats wrappedStats, float fireRateMultiplier = 0.5f) : base(wrappedStats)
    {
        this.fireRateMultiplier = fireRateMultiplier;
    }

    public override string Description => wrappedStats.Description + " + Rapid Fire";
    public override float FireRate => wrappedStats.FireRate * fireRateMultiplier;
}
