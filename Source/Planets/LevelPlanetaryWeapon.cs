using Godot;
using System;
using System.Collections.Generic;
using SanjeetBalamurugan.OrbitRevolution.Weapons;

namespace SanjeetBalamurugan.OrbitRevolution.Planets;

public partial class LevelPlanetaryWeapon : Node
{
	[Export] public Node2D[] Planets { get; set; } = new Node2D[2];
	[Export] public Control Sun { get; set; }
	[Export] public bool IsTutorial { get; set; } = true; // First Level?
	[Export] public Levels.LevelManager Level { get; set; }
	public Node2D CurrentPlanet => Planets[_activeIndex];

	[Export] public WeaponData CurrentWeapon { get; set; } = null;
	[Export] public WeaponData[] Loadout { get; set; } = [];

	public int CurrentWeaponIndex => Array.IndexOf(Loadout, CurrentWeapon);

	public event Action<int> WeaponEquipped;
	public event Action<int> FireRefused;

	private readonly Dictionary<WeaponData, ulong> _readyAtMsec = new();

	private int _activeIndex = 0; // 0 for main earth and 1 for pseudo mirror thingy idk (only for level 2)

	// <summary>
	// Change The current Planet, not applicable for level 1
	// </summary>
	public void SwitchActiveSlot()
	{
		_activeIndex = 1 - _activeIndex; // Since there are only two planets, this is alrighty
	}

	public void EquipWeapon(int index)
	{
		if (index < 0 || index >= Loadout.Length || Loadout[index] == null)
		{
			return;
		}

		CurrentWeapon = Loadout[index];
		GD.Print($"[Weapon] Equipped {CurrentWeapon.WeaponName}");
		WeaponEquipped?.Invoke(index);
	}

	private static int KeyToSlot(InputEventKey key)
	{
		Key code = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;

		if (code >= Key.Key1 && code <= Key.Key9)
		{
			return (int)code - (int)Key.Key1;
		}

		if (code >= Key.Kp1 && code <= Key.Kp9)
		{
			return (int)code - (int)Key.Kp1;
		}

		return -1;
	}

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		if (Loadout.Length == 0 && CurrentWeapon != null)
		{
			Loadout = [CurrentWeapon];
		}

		if (CurrentWeapon == null && Loadout.Length > 0)
		{
			CurrentWeapon = Loadout[0];
		}

		if (CurrentWeapon == null || CurrentWeapon.ProjectileOrBeamScene == null)
		{
			SetProcess(false);
			GD.PrintErr("Current Weapon is undefined!!!! panik :>>>>>");
		}

		if (Level == null)
		{
			GD.PrintErr("LevelPlanetaryWeapon has no LevelManager assigned, weapons will cost no energy!");
		}
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo)
		{
			EquipWeapon(KeyToSlot(key));
			return;
		}

		if (@event is InputEventMouseButton mouseButton)
		{
			// Switching planet
			if (mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed && !IsTutorial)
			{
				SwitchActiveSlot();
			}

			if (mouseButton.ButtonIndex == MouseButton.Left && mouseButton.Pressed)
			{
				Fire();
			}
		}
	}

	private void Fire()
	{
		WeaponData weapon = CurrentWeapon;

		if (weapon?.ProjectileOrBeamScene == null || CurrentPlanet == null)
		{
			return;
		}

		if (weapon.Type == WeaponTypes.BiPlanetaryLaser)
		{
			GD.Print("[Weapon] Bi-planetary laser is not available on this level");
			return;
		}

		ulong now = Time.GetTicksMsec();

		if (_readyAtMsec.TryGetValue(weapon, out ulong readyAt) && now < readyAt)
		{
			return;
		}

		Node instance = weapon.ProjectileOrBeamScene.Instantiate();

		if (instance is not IWeaponProjectile projectile)
		{
			instance.Free();
			GD.PrintErr($"[Weapon] {weapon.WeaponName} scene does not implement IWeaponProjectile");
			return;
		}

		if (Level != null && !Level.TrySpendEarthEnergy(weapon.EnergyCostPercent))
		{
			instance.Free();
			GD.Print("[Weapon] Not enough Earth energy");
			FireRefused?.Invoke(CurrentWeaponIndex);
			return;
		}

		_readyAtMsec[weapon] = now + (ulong)(Mathf.Max(weapon.Cooldown, 0.0f) * 1000.0f);

		Control planetNode = GetNode<Control>($"Planets/{CurrentPlanet.Name}/Background");
		Vector2 planetPosition = planetNode.GlobalPosition + (planetNode.Size / 2.0f);

		projectile.Weapon = weapon;
		AddChild(instance);
		projectile.Launch(planetPosition, planetPosition - Sun.GlobalPosition);
	}
}
