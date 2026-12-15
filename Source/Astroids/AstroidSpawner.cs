using System;
using Godot;

namespace SanjeetBalamurugan.OrbitRevolution.Astroids;

public partial class AstroidSpawner : Node
{
	[Export] public AstroidData[] Astroids { get; set; } = [];
	[Export] public Control Target { get; set; }
	[Export] public Control[] Victims { get; set; } = [];
	[Export] public float SpawnInterval { get; set; } = 1.5f;
	[Export] public float SpawnRadius { get; set; } = 900.0f;
	[Export] public float AimJitterDegrees { get; set; } = 10.0f;

	public event Action<Astroid, Control> AstroidImpacted;
	public event Action<Astroid> AstroidDestroyed;

	private float _timer;

	public override void _Ready()
	{
		if (Astroids.Length == 0 || Target == null)
		{
			SetProcess(false);
			GD.PrintErr("AstroidSpawner needs Astroids and a Target!");
			return;
		}

		_timer = SpawnInterval;
	}

	public override void _Process(double delta)
	{
		_timer -= (float)delta;

		if (_timer > 0.0f)
		{
			return;
		}

		_timer = SpawnInterval;
		Spawn();
	}

	private void Spawn()
	{
		AstroidData data = PickData();

		if (data?.AstroidScene == null)
		{
			return;
		}

		Vector2 origin = Target.GlobalPosition + (Target.Size / 2.0f);
		Vector2 spawnPosition = origin + Vector2.FromAngle(GD.Randf() * Mathf.Tau) * SpawnRadius;
		float jitter = Mathf.DegToRad((float)GD.RandRange(-AimJitterDegrees, AimJitterDegrees));
		Vector2 direction = (origin - spawnPosition).Rotated(jitter);
		float speed = (float)GD.RandRange(data.MinSpeed, data.MaxSpeed);

		Astroid astroid = data.AstroidScene.Instantiate<Astroid>();
		astroid.Impacted += OnAstroidImpacted;
		astroid.Destroyed += OnAstroidDestroyed;
		AddChild(astroid);
		astroid.Launch(spawnPosition, direction, speed, Victims, data.EnergyDamagePercent);
	}

	private void OnAstroidImpacted(Astroid astroid, Control victim)
	{
		AstroidImpacted?.Invoke(astroid, victim);
	}

	private void OnAstroidDestroyed(Astroid astroid)
	{
		AstroidDestroyed?.Invoke(astroid);
	}

	private AstroidData PickData()
	{
		float total = 0.0f;

		foreach (AstroidData data in Astroids)
		{
			if (data != null)
			{
				total += data.Weight;
			}
		}

		float roll = GD.Randf() * total;

		foreach (AstroidData data in Astroids)
		{
			if (data == null)
			{
				continue;
			}

			roll -= data.Weight;

			if (roll <= 0.0f)
			{
				return data;
			}
		}

		return null;
	}
}
