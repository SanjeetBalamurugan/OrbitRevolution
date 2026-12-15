using System;
using System.Globalization;
using Godot;
using SanjeetBalamurugan.OrbitRevolution.Astroids;
using SanjeetBalamurugan.OrbitRevolution.Core;

namespace SanjeetBalamurugan.OrbitRevolution.Levels;

public partial class LevelManager : Node
{
	[Export] public LevelRules Rules { get; set; }
	[Export] public AstroidSpawner Spawner { get; set; }
	[Export] public Control Sun { get; set; }
	[Export] public Control Earth { get; set; }
	[Export] public ProgressBar SunBar { get; set; }
	[Export] public ProgressBar EarthBar { get; set; }
	[Export] public RichTextLabel ScoreLabel { get; set; }
	[Export] public RichTextLabel ComboLabel { get; set; }
	[Export] public RichTextLabel TimerLabel { get; set; }

	public event Action LevelOver;

	public bool IsLevelOver { get; private set; }
	public int Score { get; private set; }

	private EnergyMeter _sunEnergy;
	private EnergyMeter _earthEnergy;
	private ComboTracker _combo;
	private Timer _levelTimer;

	public override void _Ready()
	{
		if (Rules == null || Spawner == null || Sun == null || Earth == null)
		{
			SetProcess(false);
			GD.PrintErr("LevelManager needs Rules, Spawner, Sun and Earth!");
			return;
		}

		_sunEnergy = new EnergyMeter(Rules.MaxEnergy, Rules.StartEnergyPercent);
		_earthEnergy = new EnergyMeter(Rules.MaxEnergy, Rules.StartEnergyPercent);
		_combo = new ComboTracker(Rules.StartCombo, Rules.MinCombo);

		BindBar(SunBar, _sunEnergy);
		BindBar(EarthBar, _earthEnergy);

		_sunEnergy.Depleted += () => GD.Print("[Level] Sun energy depleted");
		_earthEnergy.Depleted += () => GD.Print("[Level] Earth energy depleted");
		_combo.Changed += _ => RefreshComboLabel();

		Spawner.AstroidImpacted += OnAstroidImpacted;
		Spawner.AstroidDestroyed += OnAstroidDestroyed;

		RefreshScoreLabel();
		RefreshComboLabel();

		_levelTimer = new Timer
		{
			OneShot = true,
			WaitTime = Math.Max(Rules.LevelDurationMinutes * 60.0, 1.0)
		};
		_levelTimer.Timeout += OnLevelOver;
		AddChild(_levelTimer);
		_levelTimer.Start();

		RefreshTimerLabel();
	}

	public override void _ExitTree()
	{
		if (Spawner != null)
		{
			Spawner.AstroidImpacted -= OnAstroidImpacted;
			Spawner.AstroidDestroyed -= OnAstroidDestroyed;
		}
	}

	public override void _Process(double delta)
	{
		if (IsLevelOver)
		{
			return;
		}

		TransferSunEnergyToEarth((float)delta);
		RefreshTimerLabel();
	}

	public bool TrySpendEarthEnergy(float percent)
	{
		if (IsLevelOver || _earthEnergy == null)
		{
			return false;
		}

		if (percent <= 0.0f)
		{
			return true;
		}

		if (_earthEnergy.Percent + 0.0001f < percent)
		{
			return false;
		}

		_earthEnergy.DrainPercent(percent);
		return true;
	}

	private void TransferSunEnergyToEarth(float delta)
	{
		if (!Rules.SunFeedsEarth || Rules.SunDrainPercentPerSecond <= 0.0f || Rules.EarthGainPerSunPercent <= 0.0f)
		{
			return;
		}

		float earthMissing = 100.0f - _earthEnergy.Percent;
		float sunAvailable = _sunEnergy.Percent - Rules.SunReservePercent;

		if (earthMissing <= 0.0f || sunAvailable <= 0.0f)
		{
			return;
		}

		float sunDrain = Rules.SunDrainPercentPerSecond * delta;
		float earthGain = sunDrain * Rules.EarthGainPerSunPercent;

		if (earthGain > earthMissing)
		{
			earthGain = earthMissing;
			sunDrain = earthGain / Rules.EarthGainPerSunPercent;
		}

		if (sunDrain > sunAvailable)
		{
			sunDrain = sunAvailable;
			earthGain = sunDrain * Rules.EarthGainPerSunPercent;
		}

		_sunEnergy.DrainPercent(sunDrain);
		_earthEnergy.RestorePercent(earthGain);
	}

	private void OnAstroidImpacted(Astroid astroid, Control victim)
	{
		if (IsLevelOver)
		{
			return;
		}

		EnergyMeter meter = null;

		if (victim == Sun)
		{
			meter = _sunEnergy;
		}
		else if (victim == Earth)
		{
			meter = _earthEnergy;
		}

		if (meter == null)
		{
			return;
		}

		meter.DrainPercent(astroid.EnergyDamagePercent);
		_combo.Decrease(Rules.ComboPenaltyOnHit);
	}

	private void OnAstroidDestroyed(Astroid astroid)
	{
		if (IsLevelOver)
		{
			return;
		}

		float multiplier = _combo.Value;
		float restorePercent = Rules.KillRestorePercent * multiplier;

		if (Rules.RestoreSunOnKill)
		{
			_sunEnergy.RestorePercent(restorePercent);
		}

		if (Rules.RestoreEarthOnKill)
		{
			_earthEnergy.RestorePercent(restorePercent);
		}

		Score += Mathf.RoundToInt(Rules.ScorePerKill * multiplier);
		RefreshScoreLabel();

		_combo.Increase(astroid.KilledBy?.ComboIncrementOnSuccessfulKill ?? 0.0f);
	}

	private void OnLevelOver()
	{
		if (IsLevelOver)
		{
			return;
		}

		IsLevelOver = true;
		Spawner.SetProcess(false);
		RefreshTimerLabel();

		GD.Print(
			$"[Level] Level over | Score: {Score} | Combo: x{FormatCombo(_combo.Value)} | " +
			$"Sun: {_sunEnergy.Percent.ToString("0.0", CultureInfo.InvariantCulture)}% | " +
			$"Earth: {_earthEnergy.Percent.ToString("0.0", CultureInfo.InvariantCulture)}%");

		LevelOver?.Invoke();
	}

	private static void BindBar(ProgressBar bar, EnergyMeter meter)
	{
		if (bar == null)
		{
			return;
		}

		bar.MinValue = 0.0;
		bar.MaxValue = meter.Max;
		bar.Value = meter.Current;
		meter.Changed += (current, _) => bar.Value = current;
	}

	private void RefreshScoreLabel()
	{
		if (ScoreLabel != null)
		{
			ScoreLabel.Text = $"SCORE: {Score}";
		}
	}

	private void RefreshComboLabel()
	{
		if (ComboLabel != null)
		{
			ComboLabel.Text = $"x{FormatCombo(_combo.Value)}";
		}
	}

	private void RefreshTimerLabel()
	{
		if (TimerLabel == null || _levelTimer == null)
		{
			return;
		}

		int seconds = IsLevelOver ? 0 : Mathf.CeilToInt(_levelTimer.TimeLeft);
		TimerLabel.Text = $"{seconds / 60:00}:{seconds % 60:00}";
	}

	private static string FormatCombo(float value)
	{
		return value.ToString("0.00", CultureInfo.InvariantCulture);
	}
}
