// DECORATOR PATTERN - Concrete decorator: a scope makes the gun more accurate (less bloom).
public class ScopeDecorator : WeaponStatsDecorator
{
    private readonly float bloomMultiplier;

    public ScopeDecorator(IWeaponStats wrappedStats, float bloomMultiplier = 0.25f) : base(wrappedStats)
    {
        this.bloomMultiplier = bloomMultiplier;
    }

    public override string Description => wrappedStats.Description + " + Scope";
    public override float Bloom => wrappedStats.Bloom * bloomMultiplier;
}
