using Godot;
using SanjeetBalamurugan.OrbitRevolution.Planets;

namespace SanjeetBalamurugan.OrbitRevolution.Levels;

public partial class WeaponIndicator : Node2D
{
	[Export] public LevelPlanetaryWeapon Weapons { get; set; }
	[Export] public ColorRect[] Slots { get; set; } = [];
	[Export(PropertyHint.Range, "0,1,0.05")] public float InactiveAlpha { get; set; } = 0.3f;
	[Export] public float ActiveScale { get; set; } = 1.15f;
	[Export] public Color RefusedColor { get; set; } = new Color(1.0f, 0.2f, 0.2f, 1.0f);
	[Export] public float RefusedFlashSeconds { get; set; } = 0.25f;

	private float _flashLeft;

	public override void _Ready()
	{
		if (Weapons == null)
		{
			SetProcess(false);
			GD.PrintErr("WeaponIndicator needs a LevelPlanetaryWeapon!");
			return;
		}

		Weapons.WeaponEquipped += OnWeaponEquipped;
		Weapons.FireRefused += OnFireRefused;
		Callable.From(Refresh).CallDeferred();
	}

	public override void _ExitTree()
	{
		if (Weapons != null && IsInstanceValid(Weapons))
		{
			Weapons.WeaponEquipped -= OnWeaponEquipped;
			Weapons.FireRefused -= OnFireRefused;
		}
	}

	public override void _Process(double delta)
	{
		if (_flashLeft <= 0.0f)
		{
			return;
		}

		_flashLeft -= (float)delta;

		if (_flashLeft <= 0.0f)
		{
			Refresh();
		}
	}

	private void OnWeaponEquipped(int index)
	{
		_flashLeft = 0.0f;
		Refresh();
	}

	private void OnFireRefused(int index)
	{
		Refresh();

		if (index < 0 || index >= Slots.Length || Slots[index] == null)
		{
			return;
		}

		Slots[index].Modulate = RefusedColor;
		_flashLeft = RefusedFlashSeconds;
	}

	private void Refresh()
	{
		int active = Weapons.CurrentWeaponIndex;
		int count = Weapons.Loadout.Length;

		for (int i = 0; i < Slots.Length; i++)
		{
			ColorRect slot = Slots[i];

			if (slot == null)
			{
				continue;
			}

			bool isActive = i == active;

			slot.Visible = i < count;
			slot.PivotOffset = slot.Size / 2.0f;
			slot.Scale = isActive ? Vector2.One * ActiveScale : Vector2.One;
			slot.Modulate = new Color(1.0f, 1.0f, 1.0f, isActive ? 1.0f : InactiveAlpha);
		}
	}
}
