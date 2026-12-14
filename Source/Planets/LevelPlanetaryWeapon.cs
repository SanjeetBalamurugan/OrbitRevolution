using Godot;
using System;

namespace SanjeetBalamurugan.OrbitRevolution.Planets;

public partial class LevelPlanetaryWeapon : Node
{
	[Export] public Node2D[] Planets { get; set; } = new Node2D[2];
	[Export] public Control Sun { get; set; }
	[Export] public bool IsTutorial { get; set; } = true; // First Level?
	public Node2D CurrentPlanet => Planets[_activeIndex];

	[Export] public Weapons.WeaponData CurrentWeapon { get; set; } = null;

	private int _activeIndex = 0; // 0 for main earth and 1 for pseudo mirror thingy idk (only for level 2)

	// <summary>
	// Change The current Planet, not applicable for level 1
	// </summary>
	public void SwitchActiveSlot()
	{
		_activeIndex = 1 - _activeIndex; // Since there are only two planets, this is alrighty
	}

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		if (CurrentWeapon == null || CurrentWeapon.ProjectileOrBeamScene == null)
		{
			SetProcess(false);
			GD.PrintErr("Current Weapon is undefined!!!! panik :>>>>>");
		}
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton)
		{
			// Switching planet
			if (mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed && !IsTutorial)
			{
				SwitchActiveSlot();
			}

			if (mouseButton.ButtonIndex == MouseButton.Left && mouseButton.Pressed)
			{
				Control planetNode = GetNode<Control>($"Planets/{CurrentPlanet.Name}/Background");
				Vector2 planetPosition = planetNode.GlobalPosition + (planetNode.Size / 2.0f);
				Weapons.Bullets bulletInstance = CurrentWeapon.ProjectileOrBeamScene.Instantiate<Weapons.Bullets>();

				AddChild(bulletInstance);
				bulletInstance.Launch(planetPosition, planetPosition - Sun.GlobalPosition);
			}
		}
	}
}
