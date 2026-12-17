// DECORATOR PATTERN - Base decorator.
// It IS an IWeaponStats and also HAS an IWeaponStats (the object it wraps).
// By default every stat is passed straight through; concrete decorators override only what they change.
public abstract class WeaponStatsDecorator : IWeaponStats
{
    protected readonly IWeaponStats wrappedStats;

    protected WeaponStatsDecorator(IWeaponStats wrappedStats)
    {
        this.wrappedStats = wrappedStats;
    }

    public virtual string Description => wrappedStats.Description;
    public virtual int Damage => wrappedStats.Damage;
    public virtual float FireRate => wrappedStats.FireRate;
    public virtual int MagazineSize => wrappedStats.MagazineSize;
    public virtual float ReloadTime => wrappedStats.ReloadTime;
    public virtual float Bloom => wrappedStats.Bloom;
    public virtual float Noise => wrappedStats.Noise;
}
