// DECORATOR PATTERN - Concrete decorator: an extended magazine holds more bullets.
public class ExtendedMagDecorator : WeaponStatsDecorator
{
    private readonly int extraRounds;

    public ExtendedMagDecorator(IWeaponStats wrappedStats, int extraRounds = 10) : base(wrappedStats)
    {
        this.extraRounds = extraRounds;
    }

    public override string Description => wrappedStats.Description + " + Extended Mag";
    public override int MagazineSize => wrappedStats.MagazineSize + extraRounds;
}
