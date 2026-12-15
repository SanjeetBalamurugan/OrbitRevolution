using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Weapons;

public interface IWeaponProjectile
{
	WeaponData Weapon { get; set; }

	void Launch(Vector2 spawnGlobalPosition, Vector2 direction);
}
