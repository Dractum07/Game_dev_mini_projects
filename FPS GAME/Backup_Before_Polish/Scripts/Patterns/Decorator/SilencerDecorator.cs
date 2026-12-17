// DECORATOR PATTERN - Concrete decorator: a silencer makes the gunshot quieter (less noise).
public class SilencerDecorator : WeaponStatsDecorator
{
    private readonly float noiseMultiplier;

    public SilencerDecorator(IWeaponStats wrappedStats, float noiseMultiplier = 0.3f) : base(wrappedStats)
    {
        this.noiseMultiplier = noiseMultiplier;
    }

    public override string Description => wrappedStats.Description + " + Silencer";
    public override float Noise => wrappedStats.Noise * noiseMultiplier;
}
