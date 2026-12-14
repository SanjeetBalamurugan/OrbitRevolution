using Godot;
using System;

namespace SanjeetBalamurugan.OrbitRevolution.Planets;

public partial class PlanetManager : Control
{
	[Export] public Control sunNode { get; set; }
	[Export] public Control earthMain { get; set; }
	[Export] public float orbitRadius { get; set; }
	[Export] public float angularVelocity = 2.0f;

	private float orbitAngle = 0f; // Current angle of the earth in its orbit
	private Vector2 sunCenter;
	private Vector2 earthOffset;
	private int direction = 1;

	private Vector2 CalculateEarthPosition(float angle)
	{
		float x = sunCenter.X + orbitRadius * Mathf.Cos(angle) - earthOffset.X;
		float y = sunCenter.Y + orbitRadius * Mathf.Sin(angle) - earthOffset.Y;
		return new Vector2(x, y);
	}

	public override void _Ready()
	{
		if (sunNode == null)
		{
			SetProcess(false);
			GD.PrintErr("Sun node is not assigned.");
			return;
		}

		if (earthMain == null)
		{
			SetProcess(false);
			GD.PrintErr("Earth node is not assigned.");
			return;
		}
		
		if (orbitRadius <= 0)
		{
			SetProcess(false);
			GD.PrintErr("Orbit radius is not valid.");
			return;
		}

		sunCenter = sunNode.GlobalPosition + sunNode.Size / 2;
		earthOffset = earthMain.Size / 2;
		earthMain.GlobalPosition = sunCenter - earthOffset + new Vector2(orbitRadius, 0); // Set initial position of the earth
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		sunCenter = sunNode.GlobalPosition + sunNode.Size / 2;
		earthOffset = earthMain.Size / 2;

		orbitAngle += direction * angularVelocity * (float)delta;
		earthMain.GlobalPosition = CalculateEarthPosition(orbitAngle);
	}

	public override void _Input(InputEvent @event)
	{
		if(@event is InputEventMouseButton mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.Left && mouseButton.Pressed)
			{
				direction *= -1;
			}
		}
	}
}
