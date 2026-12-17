// DECORATOR PATTERN - Component interface.
// Gun only talks to this interface, so it never knows which attachments are wrapped around it.
public interface IWeaponStats
{
    string Description { get; }
    int Damage { get; }
    float FireRate { get; }      // seconds between shots (smaller = faster)
    int MagazineSize { get; }
    float ReloadTime { get; }
    float Bloom { get; }         // 0 = perfectly accurate, 1 = up to 10 degrees off
    float Noise { get; }         // volume of the gunshot sound (0 - 1)
}
