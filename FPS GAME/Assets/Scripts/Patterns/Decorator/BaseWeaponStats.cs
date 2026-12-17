// DECORATOR PATTERN - Concrete component.
// The gun's own stats with no attachments, built from the values in the Gun's Inspector.
public class BaseWeaponStats : IWeaponStats
{
    public string Description { get; }
    public int Damage { get; }
    public float FireRate { get; }
    public int MagazineSize { get; }
    public float ReloadTime { get; }
    public float Bloom { get; }
    public float Noise { get; }

    public BaseWeaponStats(string description, int damage, float fireRate, int magazineSize,
                           float reloadTime, float bloom, float noise)
    {
        Description = description;
        Damage = damage;
        FireRate = fireRate;
        MagazineSize = magazineSize;
        ReloadTime = reloadTime;
        Bloom = bloom;
        Noise = noise;
    }
}
