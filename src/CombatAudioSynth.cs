using System;
using System.Collections.Generic;

namespace TimeLightCombatAudio
{
internal enum ClashStyle
{
	SwordParry,
	HeavyClash,
	ArmorGlint,
	RobotArc
}

internal enum WeaponAudioClass : byte
{
	Katana,
	Sabre,
	Blunt,
	Heavy,
	Hacker,
	Polearm,
	Unarmed
}

internal enum WeaponSoundFamily : byte
{
	Katana,
	Nodachi,
	WakizashiNinja,
	Sabre,
	RingedSabre,
	HeavyPlank,
	FragmentAxe,
	PaladinCross,
	PolearmBlade,
	HeavyPolearm,
	StaffWood,
	JitteIronClub,
	MartialArts
}

internal enum AudioGenre : byte
{
	MartialArts80s,
	AmericanNinja90s,
	Realistic,
	SamuraiKurosawa,
	AnimeHyper
}

internal readonly struct AudioGenreProfile
{
	public readonly AudioGenre Genre;
	public readonly float SwingQScale;
	public readonly float SwingSheenScale;
	public readonly float SwingPitchSpan;
	public readonly float SwingSnapScale;
	public readonly float RingJingleScale;
	public readonly float UnarmedWhipScale;
	public readonly float ClashPitchScale;
	public readonly float ClashDecayScale;
	public readonly float ClashShimmerScale;
	public readonly float ClashSlapbackMix;
	public readonly float HitSubScale;
	public readonly float HitSlapMix;
	public readonly float HitSliceScale;
	public readonly float HitArmorScale;

	public AudioGenreProfile(
		AudioGenre genre,
		float swingQScale, float swingSheenScale, float swingPitchSpan, float swingSnapScale,
		float ringJingleScale, float unarmedWhipScale,
		float clashPitchScale, float clashDecayScale, float clashShimmerScale, float clashSlapbackMix,
		float hitSubScale, float hitSlapMix, float hitSliceScale, float hitArmorScale)
	{
		Genre = genre;
		SwingQScale = swingQScale;
		SwingSheenScale = swingSheenScale;
		SwingPitchSpan = swingPitchSpan;
		SwingSnapScale = swingSnapScale;
		RingJingleScale = ringJingleScale;
		UnarmedWhipScale = unarmedWhipScale;
		ClashPitchScale = clashPitchScale;
		ClashDecayScale = clashDecayScale;
		ClashShimmerScale = clashShimmerScale;
		ClashSlapbackMix = clashSlapbackMix;
		HitSubScale = hitSubScale;
		HitSlapMix = hitSlapMix;
		HitSliceScale = hitSliceScale;
		HitArmorScale = hitArmorScale;
	}

	public static bool IsKnown(string name) => TryParse(name).HasValue;

	public static AudioGenre Parse(string name) => TryParse(name) ?? AudioGenre.MartialArts80s;

	private static AudioGenre? TryParse(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		string s = name.Trim().ToLowerInvariant().Replace('-', '_').Replace(' ', '_');
		return s switch
		{
			"80s_martial_arts" or "80s" or "martial_arts" or "kung_fu" or "kungfu" => AudioGenre.MartialArts80s,
			"90s_american_ninja" or "90s" or "90s_ninja" or "american_ninja" or "ninja" => AudioGenre.AmericanNinja90s,
			"realistic" or "real" or "historical" or "grounded" => AudioGenre.Realistic,
			"samurai_kurosawa" or "kurosawa" or "samurai" or "chanbara" => AudioGenre.SamuraiKurosawa,
			"anime_hyper" or "anime" or "shonen" or "hyper" => AudioGenre.AnimeHyper,
			_ => null,
		};
	}

	public static string ToKey(AudioGenre genre)
	{
		return genre switch
		{
			AudioGenre.AmericanNinja90s => "90s_american_ninja",
			AudioGenre.Realistic => "realistic",
			AudioGenre.SamuraiKurosawa => "samurai_kurosawa",
			AudioGenre.AnimeHyper => "anime_hyper",
			_ => "80s_martial_arts",
		};
	}

	public static AudioGenreProfile For(AudioGenre genre)
	{
		return genre switch
		{
			AudioGenre.AmericanNinja90s => new AudioGenreProfile(
				genre,
				swingQScale: 1.24f, swingSheenScale: 2.15f, swingPitchSpan: 1.24f, swingSnapScale: 1.45f,
				ringJingleScale: 1.35f, unarmedWhipScale: 1.35f,
				clashPitchScale: 1.08f, clashDecayScale: 1.42f, clashShimmerScale: 2.10f, clashSlapbackMix: 0.45f,
				hitSubScale: 1.32f, hitSlapMix: 0.35f, hitSliceScale: 1.28f, hitArmorScale: 1.20f),
			AudioGenre.Realistic => new AudioGenreProfile(
				genre,
				swingQScale: 0.72f, swingSheenScale: 0.18f, swingPitchSpan: 0.90f, swingSnapScale: 0.55f,
				ringJingleScale: 0.55f, unarmedWhipScale: 0.65f,
				clashPitchScale: 0.92f, clashDecayScale: 0.52f, clashShimmerScale: 0.15f, clashSlapbackMix: 0f,
				hitSubScale: 0.88f, hitSlapMix: 0f, hitSliceScale: 0.85f, hitArmorScale: 0.78f),
			AudioGenre.SamuraiKurosawa => new AudioGenreProfile(
				genre,
				swingQScale: 1.25f, swingSheenScale: 0.90f, swingPitchSpan: 1.06f, swingSnapScale: 1.15f,
				ringJingleScale: 1.0f, unarmedWhipScale: 0.90f,
				clashPitchScale: 1.10f, clashDecayScale: 1.15f, clashShimmerScale: 0.95f, clashSlapbackMix: 0f,
				hitSubScale: 1.25f, hitSlapMix: 0.15f, hitSliceScale: 1.18f, hitArmorScale: 1.10f),
			AudioGenre.AnimeHyper => new AudioGenreProfile(
				genre,
				swingQScale: 1.45f, swingSheenScale: 2.30f, swingPitchSpan: 1.35f, swingSnapScale: 1.55f,
				ringJingleScale: 1.50f, unarmedWhipScale: 1.50f,
				clashPitchScale: 1.14f, clashDecayScale: 1.52f, clashShimmerScale: 2.35f, clashSlapbackMix: 0.25f,
				hitSubScale: 1.40f, hitSlapMix: 0.28f, hitSliceScale: 1.35f, hitArmorScale: 1.30f),
			_ => new AudioGenreProfile(
				AudioGenre.MartialArts80s,
				swingQScale: 1.35f, swingSheenScale: 1.45f, swingPitchSpan: 1.18f, swingSnapScale: 1.30f,
				ringJingleScale: 1.40f, unarmedWhipScale: 1.45f,
				clashPitchScale: 1.04f, clashDecayScale: 1.22f, clashShimmerScale: 1.55f, clashSlapbackMix: 0.12f,
				hitSubScale: 1.12f, hitSlapMix: 0.72f, hitSliceScale: 1.12f, hitArmorScale: 1.15f),
		};
	}
}

internal readonly struct WeaponAcousticProfile
{
	public readonly WeaponAudioClass Class;

	public readonly WeaponSoundFamily Family;

	public readonly float WeightKg;

	public readonly float Length;

	public readonly float Sharpness;

	public readonly bool IsRanged;

	public WeaponAcousticProfile(WeaponAudioClass cls, float weightKg, float length, float sharpness, bool isRanged = false, WeaponSoundFamily? family = null)
	{
		Class = cls;
		WeightKg = Math.Clamp(weightKg, 0.5f, 90f);
		Length = Math.Clamp(length, 6f, 44f);
		Sharpness = Math.Clamp(sharpness, 0f, 1f);
		IsRanged = isRanged;
		Family = family ?? DefaultFamily(cls, WeightKg, Length);
	}

	public static WeaponSoundFamily DefaultFamily(WeaponAudioClass cls, float weightKg, float length)
	{
		return cls switch
		{
			WeaponAudioClass.Katana => (length >= 27f) ? WeaponSoundFamily.Nodachi : ((length <= 16f) ? WeaponSoundFamily.WakizashiNinja : WeaponSoundFamily.Katana),
			WeaponAudioClass.Sabre => (length <= 16f && weightKg <= 4f) ? WeaponSoundFamily.WakizashiNinja : WeaponSoundFamily.Sabre,
			WeaponAudioClass.Heavy => (weightKg >= 36f) ? WeaponSoundFamily.FragmentAxe : WeaponSoundFamily.HeavyPlank,
			WeaponAudioClass.Hacker => WeaponSoundFamily.PaladinCross,
			WeaponAudioClass.Polearm => (weightKg >= 12f) ? WeaponSoundFamily.HeavyPolearm : WeaponSoundFamily.PolearmBlade,
			WeaponAudioClass.Blunt => (weightKg <= 5f && length >= 22f) ? WeaponSoundFamily.StaffWood : WeaponSoundFamily.JitteIronClub,
			_ => WeaponSoundFamily.MartialArts,
		};
	}

	public static WeaponSoundFamily ClassifyFamily(WeaponAudioClass cls, string name, float weightKg, float length)
	{
		if (!string.IsNullOrEmpty(name))
		{
			string n = name.ToLowerInvariant();
			if (n.Contains("ring") || n.Contains("dadao") || n.Contains("holed")) return WeaponSoundFamily.RingedSabre;
			if (n.Contains("nodachi") || n.Contains("odachi")) return WeaponSoundFamily.Nodachi;
			if (n.Contains("wakizashi") || n.Contains("ninja") || n.Contains("tanto") || n.Contains("short")) return WeaponSoundFamily.WakizashiNinja;
			if (n.Contains("fragment")) return WeaponSoundFamily.FragmentAxe;
			if (n.Contains("plank") || n.Contains("falling sun") || n.Contains("exile")) return WeaponSoundFamily.HeavyPlank;
			if (n.Contains("paladin") || n.Contains("cleaver") || n.Contains("hacker") || n.Contains("flesh") || n.Contains("moon")) return WeaponSoundFamily.PaladinCross;
			if (n.Contains("heavy polearm") || n.Contains("halberd")) return WeaponSoundFamily.HeavyPolearm;
			if (n.Contains("staff") || n.Contains("stick") || n.Contains("wood")) return WeaponSoundFamily.StaffWood;
			if (n.Contains("jitte") || n.Contains("club") || n.Contains("mace") || n.Contains("kanabo") || n.Contains("rod")) return WeaponSoundFamily.JitteIronClub;
			if (n.Contains("naginata") || n.Contains("polearm") || n.Contains("pike") || n.Contains("spear") || n.Contains("glaive")) return WeaponSoundFamily.PolearmBlade;
			if (n.Contains("katana") || n.Contains("topper")) return WeaponSoundFamily.Katana;
			if (n.Contains("sabre") || n.Contains("saber") || n.Contains("desert") || n.Contains("foreign") || n.Contains("horse")) return WeaponSoundFamily.Sabre;
			if (n.Contains("martial") || n.Contains("unarmed") || n.Contains("fist")) return WeaponSoundFamily.MartialArts;
		}
		return DefaultFamily(cls, weightKg, length);
	}

	public static WeaponAcousticProfile FromFamily(WeaponSoundFamily fam)
	{
		return fam switch
		{
			WeaponSoundFamily.Katana => new WeaponAcousticProfile(WeaponAudioClass.Katana, 2.5f, 22f, 0.95f, false, fam),
			WeaponSoundFamily.Nodachi => new WeaponAcousticProfile(WeaponAudioClass.Katana, 5.5f, 32f, 0.92f, false, fam),
			WeaponSoundFamily.WakizashiNinja => new WeaponAcousticProfile(WeaponAudioClass.Katana, 1.5f, 14f, 0.98f, false, fam),
			WeaponSoundFamily.Sabre => new WeaponAcousticProfile(WeaponAudioClass.Sabre, 5.5f, 22f, 0.80f, false, fam),
			WeaponSoundFamily.RingedSabre => new WeaponAcousticProfile(WeaponAudioClass.Sabre, 6.5f, 23f, 0.84f, false, fam),
			WeaponSoundFamily.HeavyPlank => new WeaponAcousticProfile(WeaponAudioClass.Heavy, 24f, 32f, 0.56f, false, fam),
			WeaponSoundFamily.FragmentAxe => new WeaponAcousticProfile(WeaponAudioClass.Heavy, 40f, 30f, 0.38f, false, fam),
			WeaponSoundFamily.PaladinCross => new WeaponAcousticProfile(WeaponAudioClass.Hacker, 14f, 25f, 0.65f, false, fam),
			WeaponSoundFamily.PolearmBlade => new WeaponAcousticProfile(WeaponAudioClass.Polearm, 6.0f, 31f, 0.78f, false, fam),
			WeaponSoundFamily.HeavyPolearm => new WeaponAcousticProfile(WeaponAudioClass.Polearm, 15f, 33f, 0.62f, false, fam),
			WeaponSoundFamily.StaffWood => new WeaponAcousticProfile(WeaponAudioClass.Blunt, 3.5f, 28f, 0.04f, false, fam),
			WeaponSoundFamily.JitteIronClub => new WeaponAcousticProfile(WeaponAudioClass.Blunt, 9.5f, 19f, 0.08f, false, fam),
			_ => new WeaponAcousticProfile(WeaponAudioClass.Unarmed, 1.5f, 10f, 0.0f, false, WeaponSoundFamily.MartialArts),
		};
	}

	public static WeaponAcousticProfile FromClass(WeaponAudioClass cls)
	{
		return cls switch
		{
			WeaponAudioClass.Katana => FromFamily(WeaponSoundFamily.Katana),
			WeaponAudioClass.Sabre => FromFamily(WeaponSoundFamily.Sabre),
			WeaponAudioClass.Blunt => FromFamily(WeaponSoundFamily.JitteIronClub),
			WeaponAudioClass.Heavy => FromFamily(WeaponSoundFamily.HeavyPlank),
			WeaponAudioClass.Hacker => FromFamily(WeaponSoundFamily.PaladinCross),
			WeaponAudioClass.Polearm => FromFamily(WeaponSoundFamily.PolearmBlade),
			_ => FromFamily(WeaponSoundFamily.MartialArts),
		};
	}

	public static WeaponAcousticProfile FromWeaponSwitch(string weaponSwitch)
	{
		if (string.IsNullOrEmpty(weaponSwitch))
		{
			return FromClass(WeaponAudioClass.Unarmed);
		}
		if (weaponSwitch.Equals("Katanas", StringComparison.OrdinalIgnoreCase))
		{
			return FromClass(WeaponAudioClass.Katana);
		}
		if (weaponSwitch.Equals("Sabres", StringComparison.OrdinalIgnoreCase))
		{
			return FromClass(WeaponAudioClass.Sabre);
		}
		if (weaponSwitch.Equals("Heavy", StringComparison.OrdinalIgnoreCase) || weaponSwitch.Equals("Heavy_Weapons", StringComparison.OrdinalIgnoreCase))
		{
			return FromClass(WeaponAudioClass.Heavy);
		}
		if (weaponSwitch.Equals("Hackers", StringComparison.OrdinalIgnoreCase))
		{
			return FromClass(WeaponAudioClass.Hacker);
		}
		if (weaponSwitch.Equals("Blunt", StringComparison.OrdinalIgnoreCase))
		{
			return FromClass(WeaponAudioClass.Blunt);
		}
		if (weaponSwitch.Equals("Polearms", StringComparison.OrdinalIgnoreCase))
		{
			return FromClass(WeaponAudioClass.Polearm);
		}
		if (weaponSwitch.Equals("Bow", StringComparison.OrdinalIgnoreCase) || weaponSwitch.Equals("Turret", StringComparison.OrdinalIgnoreCase))
		{
			return new WeaponAcousticProfile(WeaponAudioClass.Unarmed, 2f, 12f, 0f, isRanged: true, WeaponSoundFamily.MartialArts);
		}
		return FromClass(WeaponAudioClass.Sabre);
	}
}

internal enum SwingArchetype : byte
{
	WhipCut,
	WideArc,
	DoubleFlutter,
	LowChop,
	RazorThrust
}

internal readonly struct SwingSynthConfig
{
	public readonly WeaponAcousticProfile Weapon;

	public readonly float Energy;

	public readonly float Brightness;

	public readonly float Gain;

	public readonly uint Seed;

	public readonly float Variation;

	public readonly int ForcedArchetype;

	public readonly float PitchBias;

	public readonly float GameSpeed;

	public readonly AudioGenre Genre;

	public SwingSynthConfig(WeaponAcousticProfile weapon, float energy, float brightness, float gain, uint seed, float variation = 1f, int forcedArchetype = -1, float pitchBias = 0f, float gameSpeed = 1f, AudioGenre genre = AudioGenre.MartialArts80s)
	{
		Weapon = weapon;
		Energy = Math.Clamp(energy, 0.5f, 1.8f);
		Brightness = Math.Clamp(brightness, 0.35f, 2f);
		Gain = Math.Clamp(gain, 0f, 3f);
		Seed = ((seed == 0) ? 1370092321u : seed);
		Variation = Math.Clamp(variation, 0f, 1.5f);
		ForcedArchetype = forcedArchetype;
		PitchBias = Math.Clamp(pitchBias, -1f, 1f);
		GameSpeed = Math.Clamp(gameSpeed, 0.2f, 8f);
		Genre = genre;
	}
}

internal readonly struct ClashSynthConfig
{
	public readonly ClashStyle Style;

	public readonly float Power;

	public readonly float Brightness;

	public readonly float Gain;

	public readonly uint Seed;

	public readonly float GameSpeed;

	public readonly int Variant;

	public readonly AudioGenre Genre;

	public readonly WeaponSoundFamily WeaponFamily;

	public ClashSynthConfig(ClashStyle style, float power, float brightness, float gain, uint seed, float gameSpeed = 1f, int variant = -1, AudioGenre genre = AudioGenre.MartialArts80s, WeaponSoundFamily weaponFamily = WeaponSoundFamily.Katana)
	{
		Style = style;
		Power = Math.Clamp(power, 0.5f, 2.4f);
		Brightness = Math.Clamp(brightness, 0.35f, 2f);
		Gain = Math.Clamp(gain, 0f, 3f);
		Seed = ((seed == 0) ? 3248834441u : seed);
		GameSpeed = Math.Clamp(gameSpeed, 0.2f, 8f);
		Variant = variant;
		Genre = genre;
		WeaponFamily = weaponFamily;
	}
}

internal enum BoltAudioKind : byte
{
	Launch,
	Flyby,
	Landed,
	ArmorDeflect,
	FleshImpact
}

internal enum BoltWeightClass : byte
{
	LightArrow,
	CrossbowBolt,
	HeavyHarpoon
}

internal readonly struct BoltSynthConfig
{
	public readonly BoltAudioKind Kind;

	public readonly BoltWeightClass Weight;

	public readonly float SpeedNorm;

	public readonly float Brightness;

	public readonly float Gain;

	public readonly uint Seed;

	public readonly float GameSpeed;

	public BoltSynthConfig(BoltAudioKind kind, BoltWeightClass weight, float speedNorm, float brightness, float gain, uint seed, float gameSpeed = 1f)
	{
		Kind = kind;
		Weight = weight;
		SpeedNorm = Math.Clamp(speedNorm, 0.45f, 2f);
		Brightness = Math.Clamp(brightness, 0.35f, 2f);
		Gain = Math.Clamp(gain, 0f, 3f);
		Seed = ((seed == 0) ? 2954327825u : seed);
		GameSpeed = Math.Clamp(gameSpeed, 0.2f, 8f);
	}
}

internal enum VoiceArchetype : byte
{
	HumanMale,
	HumanFemale,
	ShekMale,
	ShekFemale,
	Hive,
	Robot
}

internal enum BattleVoiceKind : byte
{
	AttackEffort,
	ParryStrain,
	BattleShout,
	// Injury priority increases from a short flinch through a fatal reaction.
	HitPain,
	HeavyPain,
	Knockout,
	LimbCrushed,
	LimbLost,
	Death
}

internal enum InjuryTone : byte
{
	Neutral,
	Cut,
	Blunt,
	Piercing
}

internal readonly struct BattleVoiceConfig
{
	public readonly VoiceArchetype Voice;

	public readonly BattleVoiceKind Kind;

	public readonly InjuryTone Tone;

	public readonly float RaceColor;

	public readonly float Intensity;

	public readonly float CharacterPitch;

	public readonly float Gain;

	public readonly uint Seed;

	public readonly float GameSpeed;

	public BattleVoiceConfig(VoiceArchetype voice, BattleVoiceKind kind, float intensity, float characterPitch, float gain, uint seed, float gameSpeed = 1f, InjuryTone tone = InjuryTone.Neutral, float raceColor = 0f)
	{
		Tone = tone;
		RaceColor = Math.Clamp(raceColor, -1f, 1f);
		Voice = voice;
		Kind = kind;
		Intensity = Math.Clamp(intensity, 0.55f, 1.8f);
		CharacterPitch = Math.Clamp(characterPitch, 0.82f, 1.22f);
		Gain = Math.Clamp(gain, 0f, 3f);
		Seed = ((seed == 0) ? 4028379937u : seed);
		GameSpeed = Math.Clamp(gameSpeed, 0.2f, 8f);
	}
}

internal enum CreatureAudioClass : byte
{
	Bonedog,
	BeakThing,
	HornedBeast,
	SkinSpider,
	IronSpider,
	Gorillo
}

internal enum CreatureActionKind : byte
{
	Attack,
	Impact
}

internal readonly struct CreatureSynthConfig
{
	public readonly CreatureAudioClass Creature;

	public readonly CreatureActionKind Action;

	public readonly float Intensity;

	public readonly float Gain;

	public readonly uint Seed;

	public readonly float GameSpeed;

	public CreatureSynthConfig(CreatureAudioClass creature, CreatureActionKind action, float intensity, float gain, uint seed, float gameSpeed = 1f)
	{
		Creature = creature;
		Action = action;
		Intensity = Math.Clamp(intensity, 0.55f, 1.9f);
		Gain = Math.Clamp(gain, 0f, 3f);
		Seed = ((seed == 0) ? 3303698433u : seed);
		GameSpeed = Math.Clamp(gameSpeed, 0.12f, 20f);
	}
}

internal readonly struct MeleeHitSynthConfig
{
	public readonly bool IsCut;

	public readonly float Power;

	public readonly float Gain;

	public readonly uint Seed;

	public readonly float GameSpeed;

	public readonly int Variant;

	public readonly AudioGenre Genre;

	public MeleeHitSynthConfig(bool isCut, float power, float gain, uint seed, float gameSpeed = 1f, int variant = -1, AudioGenre genre = AudioGenre.MartialArts80s)
	{
		IsCut = isCut;
		Power = Math.Clamp(power, 0.55f, 2.2f);
		Gain = Math.Clamp(gain, 0f, 3f);
		Seed = ((seed == 0) ? 1098361361u : seed);
		GameSpeed = Math.Clamp(gameSpeed, 0.12f, 20f);
		Variant = variant;
		Genre = genre;
	}
}

internal interface IRawSynthSource
{
	bool IsFinished { get; }

	float DurationSeconds { get; }

	void Render(Span<float> buffer);
}

internal static class GameSpeedAcoustics
{
	public static float EffectiveSpeed(float rawSpeed, bool enabled, float strength)
	{
		if (!enabled || strength <= 0.001f)
		{
			return 1f;
		}
		float num = Math.Clamp(rawSpeed, 0.12f, 20f);
		if (MathF.Abs(num - 1f) < 0.02f)
		{
			return 1f;
		}
		return Math.Clamp(MathF.Pow(num, Math.Clamp(strength, 0f, 1.5f)), 0.12f, 20f);
	}

	public static float SwingDurationScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, -0.62f), 0.2f, 1f);
		}
		return 1f;
	}

	public static float SwingPitchScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.22f), 1f, 1.52f);
		}
		return 1f;
	}

	public static float SwingRateScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.58f), 1f, 3.2f);
		}
		return 1f;
	}

	public static float ClashDurationScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, -0.58f), 0.22f, 1f);
		}
		return 1f;
	}

	public static float ClashPitchScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.12f), 1f, 1.26f);
		}
		return 1f;
	}

	public static float BoltDurationScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, -0.64f), 0.2f, 1f);
		}
		return 1f;
	}

	public static float BoltPitchScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.2f), 1f, 1.48f);
		}
		return 1f;
	}

	public static float BoltRateScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.65f), 1f, 3.5f);
		}
		return 1f;
	}

	public static float VoiceDurationScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, -0.52f), 0.3f, 1f);
		}
		return 1f;
	}

	public static float VoiceF0Scale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.1f), 1f, 1.18f);
		}
		return 1f;
	}

	public static float VoiceTractScale(float s)
	{
		if (!(s <= 1f))
		{
			return Math.Clamp(MathF.Pow(s, 0.04f), 1f, 1.08f);
		}
		return 1f;
	}

	public static float PlaybackRate(float currentEffSpeed, float spawnEffSpeed, bool isVoice)
	{
		float num = MathF.Max(1f, spawnEffSpeed);
		float num2 = currentEffSpeed / num;
		if (num2 < 1f)
		{
			float y = (isVoice ? 0.72f : 0.86f);
			float min = (isVoice ? 0.26f : 0.16f);
			return Math.Clamp(MathF.Pow(MathF.Max(0.08f, num2), y), min, 1f);
		}
		if (num2 > 1f)
		{
			float y2 = (isVoice ? 0.28f : 0.42f);
			float max = (isVoice ? 1.32f : 1.85f);
			return Math.Clamp(MathF.Pow(num2, y2), 1f, max);
		}
		return 1f;
	}

	public static float HighSpeedVolumeTrimDb(float s)
	{
		if (s < 0.92f)
		{
			return Math.Clamp(-0.9f * MathF.Log2(MathF.Max(0.15f, s)), 0f, 2.2f);
		}
		if (s <= 1.05f)
		{
			return 0f;
		}
		return Math.Clamp(-2.1f * MathF.Log2(s), -5.5f, 0f);
	}
}

internal sealed class VarispeedProcessor
{
	private readonly IRawSynthSource _source;

	private readonly bool _isVoice;

	private readonly float _spawnEffSpeed;

	private readonly int _sampleRate;

	private readonly float _invSr;

	private const int ChunkSize = 256;

	private readonly float[] _srcBuf = new float[260];

	private int _srcValid;

	private double _readPos;

	private bool _sourceEof;

	private bool _primed;

	private float _curRate;

	private float _pauseGain = 1f;

	private readonly float _rateSlew;

	private readonly float _pauseSlew;

	private SvfFilter _slomoSubSvf;

	private float _slomoWarmLp;

	public bool IsFinished
	{
		get
		{
			if (_sourceEof)
			{
				return _readPos >= (double)(_srcValid - 2);
			}
			return false;
		}
	}

	public float CurrentRate => _curRate;

	public VarispeedProcessor(IRawSynthSource source, bool isVoice, float spawnEffSpeed, int sampleRate = 44100)
	{
		_source = source;
		_isVoice = isVoice;
		_spawnEffSpeed = Math.Clamp(spawnEffSpeed, 0.12f, 20f);
		_sampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)_sampleRate;
		_curRate = GameSpeedAcoustics.PlaybackRate(_spawnEffSpeed, _spawnEffSpeed, _isVoice);
		_rateSlew = 1f - MathF.Exp(-1f / (0.022f * (float)_sampleRate));
		_pauseSlew = 1f - MathF.Exp(-1f / (0.016f * (float)_sampleRate));
	}

	private void EnsureSamples()
	{
		if (!_primed)
		{
			_primed = true;
			_srcBuf[0] = 0f;
			int num = 256;
			_source.Render(_srcBuf.AsSpan(1, num));
			_srcValid = 1 + num;
			_readPos = 1.0;
			if (_source.IsFinished)
			{
				_sourceEof = true;
				_srcBuf[_srcValid] = 0f;
				_srcBuf[_srcValid + 1] = 0f;
				_srcValid += 2;
			}
			return;
		}
		int num2 = (int)_readPos;
		if (num2 >= 128)
		{
			int num3 = num2 - 1;
			int num4 = Math.Max(0, _srcValid - num3);
			if (num4 > 0)
			{
				Array.Copy(_srcBuf, num3, _srcBuf, 0, num4);
			}
			_srcValid = num4;
			_readPos -= num3;
		}
		if (_sourceEof || _srcValid >= 240)
		{
			return;
		}
		int num5 = Math.Min(256 - _srcValid, 128);
		if (num5 <= 0)
		{
			return;
		}
		_source.Render(_srcBuf.AsSpan(_srcValid, num5));
		_srcValid += num5;
		if (_source.IsFinished)
		{
			_sourceEof = true;
			int num6 = Math.Min(2, _srcBuf.Length - _srcValid);
			for (int i = 0; i < num6; i++)
			{
				_srcBuf[_srcValid++] = 0f;
			}
		}
	}

	private static float CubicHermite(float y0, float y1, float y2, float y3, float t)
	{
		float num = 0.5f * (y2 - y0);
		float num2 = y0 - 2.5f * y1 + 2f * y2 - 0.5f * y3;
		return (((0.5f * (y3 - y0) + 1.5f * (y1 - y2)) * t + num2) * t + num) * t + y1;
	}

	public void Render(Span<float> buffer, float targetEffSpeed, bool paused)
	{
		if (IsFinished)
		{
			buffer.Clear();
			return;
		}
		float num = GameSpeedAcoustics.PlaybackRate(targetEffSpeed, _spawnEffSpeed, _isVoice);
		float num2 = (paused ? 0f : 1f);
		float rateSlew = _rateSlew;
		float pauseSlew = _pauseSlew;
		float invSr = _invSr;
		for (int i = 0; i < buffer.Length; i++)
		{
			_pauseGain += (num2 - _pauseGain) * pauseSlew;
			if (_pauseGain < 0.0005f && paused)
			{
				buffer[i] = 0f;
				continue;
			}
			_curRate += (num - _curRate) * rateSlew;
			EnsureSamples();
			int num3 = (int)_readPos;
			if (num3 + 2 >= _srcValid)
			{
				buffer[i] = 0f;
				continue;
			}
			float t = (float)(_readPos - (double)num3);
			float y = ((num3 > 0) ? _srcBuf[num3 - 1] : 0f);
			float y2 = _srcBuf[num3];
			float y3 = _srcBuf[num3 + 1];
			float y4 = _srcBuf[num3 + 2];
			float num4 = CubicHermite(y, y2, y3, y4, t);
			if (_curRate < 0.90f)
			{
				float cutoffHz = Math.Clamp(11500f * MathF.Sqrt(MathF.Max(0.12f, _curRate)), 1800f, 14000f);
				float lpCoeff = 1f - MathF.Exp(-2f * MathF.PI * cutoffHz * invSr);
				_slomoWarmLp += (num4 - _slomoWarmLp) * lpCoeff;
				float num5 = Math.Clamp((0.90f - _curRate) / 0.70f, 0f, 1f);
				float warmed = num4 + (_slomoWarmLp - num4) * num5;
				float num6 = _slomoSubSvf.ProcessLowpass(warmed, 125f, 0.80f, invSr);
				num4 = warmed + num6 * (num5 * (_isVoice ? 0.18f : 0.28f));
			}
			float absSample = MathF.Abs(num4);
			if (absSample > 0.70f)
			{
				num4 = MathF.Sign(num4) * (0.70f + 0.24f * MathF.Tanh((absSample - 0.70f) / 0.30f));
			}
			buffer[i] = num4 * _pauseGain;
			_readPos += _curRate;
		}
	}
}

internal struct SvfFilter
{
	private float _ic1eq;

	private float _ic2eq;

	public float ProcessBandpass(float input, float freqHz, float q, float invSampleRate)
	{
		float num = Math.Clamp(freqHz * invSampleRate, 0.0005f, 0.44f);
		float num2 = MathF.Tan(MathF.PI * num);
		float num3 = 1f / MathF.Max(q, 0.35f);
		float num4 = 1f / (1f + num2 * (num2 + num3));
		float num5 = num2 * num4;
		float num6 = num2 * num5;
		float num7 = input - _ic2eq;
		float num8 = num4 * _ic1eq + num5 * num7;
		float num9 = _ic2eq + num5 * _ic1eq + num6 * num7;
		_ic1eq = 2f * num8 - _ic1eq;
		_ic2eq = 2f * num9 - _ic2eq;
		return num8;
	}

	public float ProcessLowpass(float input, float freqHz, float q, float invSampleRate)
	{
		float num = Math.Clamp(freqHz * invSampleRate, 0.0005f, 0.44f);
		float num2 = MathF.Tan(MathF.PI * num);
		float num3 = 1f / MathF.Max(q, 0.5f);
		float num4 = 1f / (1f + num2 * (num2 + num3));
		float num5 = num2 * num4;
		float num6 = num2 * num5;
		float num7 = input - _ic2eq;
		float num8 = num4 * _ic1eq + num5 * num7;
		float num9 = _ic2eq + num5 * _ic1eq + num6 * num7;
		_ic1eq = 2f * num8 - _ic1eq;
		_ic2eq = 2f * num9 - _ic2eq;
		return num9;
	}

	public float ProcessHighpass(float input, float freqHz, float q, float invSampleRate)
	{
		float num = Math.Clamp(freqHz * invSampleRate, 0.0005f, 0.44f);
		float num2 = MathF.Tan(MathF.PI * num);
		float num3 = 1f / MathF.Max(q, 0.5f);
		float num4 = 1f / (1f + num2 * (num2 + num3));
		float num5 = num2 * num4;
		float num6 = num2 * num5;
		float num7 = input - _ic2eq;
		float num8 = num4 * _ic1eq + num5 * num7;
		float num9 = _ic2eq + num5 * _ic1eq + num6 * num7;
		_ic1eq = 2f * num8 - _ic1eq;
		_ic2eq = 2f * num9 - _ic2eq;
		return input - num3 * num8 - num9;
	}
}

internal sealed class ProceduralSwingSynth : IRawSynthSource
{
	public readonly int SampleRate;

	public readonly int TotalSamples;

	public readonly SwingArchetype Archetype;

	public readonly float PitchOffsetSigned;

	private readonly float _invSr;

	private readonly float _invTotal;

	private readonly float _peakFrac;

	private readonly float _attackCurve;

	private readonly float _decayPower;

	private readonly float _gain;

	private readonly float _bodyStartHz;

	private readonly float _bodyPeakHz;

	private readonly float _bodyEndHz;

	private readonly float _bodyQ;

	private readonly float _bodyMix;

	private readonly float _formant2Ratio;

	private readonly float _formant2Q;

	private readonly float _formant2Mix;

	private readonly float _subPeakHz;

	private readonly float _subMix;

	private readonly float _edgeStartHz;

	private readonly float _edgePeakHz;

	private readonly float _edgeEndHz;

	private readonly float _edgeQ;

	private readonly float _edgeMix;

	private readonly float _snapMix;

	private readonly float _flutterHz;

	private readonly float _flutterDepth;

	private readonly float _flutterPhase0;

	private readonly float _secondPeakFrac;

	private readonly float _secondPeakAmp;

	private readonly float _steelFreq1;

	private readonly float _steelFreq2;

	private readonly float _steelMix;

	private float _steelPhase1;

	private float _steelPhase2;

	private float _steelEnv;

	private SvfFilter _bodySvf;

	private SvfFilter _formant2Svf;

	private SvfFilter _subSvf;

	private SvfFilter _edgeSvf;

	private SvfFilter _airSnapSvf;

	private float _pinkB0;

	private float _pinkB1;

	private float _pinkB2;

	private uint _rng;

	private int _sampleIndex;

	public float DurationSeconds => (float)TotalSamples / (float)SampleRate;

	public bool IsFinished => _sampleIndex >= TotalSamples;

	public ProceduralSwingSynth(in SwingSynthConfig cfg, int sampleRate = 44100)
	{
		SampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)SampleRate;
		_rng = cfg.Seed ^ 0x9E3779B9u;
		if (_rng == 0)
		{
			_rng = 324508639u;
		}
		WeaponAcousticProfile weapon = cfg.Weapon;
		float energy = cfg.Energy;
		float brightness = cfg.Brightness;
		float variation = cfg.Variation;
		float num = Math.Clamp(MathF.Log2(MathF.Max(1f, weapon.WeightKg)) / 5.5f, 0f, 1f);
		float num2 = Math.Clamp((weapon.Length - 10f) / 26f, 0f, 1f);
		float sharpness = weapon.Sharpness;
		Archetype = (SwingArchetype)((cfg.ForcedArchetype >= 0 && cfg.ForcedArchetype <= 4) ? cfg.ForcedArchetype : ((int)(Rand() * 5f) % 5));
		float num3 = MathF.Pow(2f, (PitchOffsetSigned = Math.Clamp(RandSigned() * 0.85f + cfg.PitchBias * 0.45f, -1f, 1f)) * (0.28f * variation));
		float num4 = 1f + RandSigned() * (0.21f * variation);
		float num5 = 1f + RandSigned() * (0.28f * variation);
		float num6 = 1f + RandSigned() * (0.26f * variation);
		float num7;
		float num8;
		float num9;
		float num10;
		float num11;
		float num12;
		float num13;
		float num14;
		switch (weapon.Family)
		{
		case WeaponSoundFamily.Katana:
			num7 = 0.175f + num2 * 0.04f;
			num8 = 840f; num9 = 2900f; num10 = 0.09f; num11 = 0.94f; num12 = 0.16f; num13 = 1.65f; num14 = 4.6f;
			break;
		case WeaponSoundFamily.Nodachi:
			num7 = 0.245f + num2 * 0.055f;
			num8 = 640f; num9 = 2250f; num10 = 0.18f; num11 = 0.86f; num12 = 0.15f; num13 = 1.58f; num14 = 4.0f;
			break;
		case WeaponSoundFamily.WakizashiNinja:
			num7 = 0.135f + num2 * 0.025f;
			num8 = 1080f; num9 = 3550f; num10 = 0.06f; num11 = 0.96f; num12 = 0.19f; num13 = 1.75f; num14 = 5.0f;
			break;
		case WeaponSoundFamily.Sabre:
			num7 = 0.215f + num * 0.05f;
			num8 = 620f; num9 = 2150f; num10 = 0.20f; num11 = 0.74f; num12 = 0.11f; num13 = 1.48f; num14 = 3.7f;
			break;
		case WeaponSoundFamily.RingedSabre:
			num7 = 0.225f + num * 0.055f;
			num8 = 680f; num9 = 2380f; num10 = 0.19f; num11 = 0.82f; num12 = 0.22f; num13 = 1.55f; num14 = 4.1f;
			break;
		case WeaponSoundFamily.HeavyPlank:
			num7 = 0.32f + num * 0.11f;
			num8 = 295f; num9 = 1080f; num10 = 0.92f; num11 = 0.46f; num12 = 0.06f; num13 = 1.34f; num14 = 2.6f;
			break;
		case WeaponSoundFamily.FragmentAxe:
			num7 = 0.36f + num * 0.13f;
			num8 = 240f; num9 = 880f; num10 = 1.12f; num11 = 0.40f; num12 = 0.04f; num13 = 1.25f; num14 = 2.2f;
			break;
		case WeaponSoundFamily.PaladinCross:
			num7 = 0.255f + num * 0.075f;
			num8 = 430f; num9 = 1580f; num10 = 0.48f; num11 = 0.64f; num12 = 0.09f; num13 = 1.42f; num14 = 3.1f;
			break;
		case WeaponSoundFamily.PolearmBlade:
			num7 = 0.235f + num2 * 0.06f;
			num8 = 540f; num9 = 2080f; num10 = 0.26f; num11 = 0.74f; num12 = 0.10f; num13 = 1.52f; num14 = 3.7f;
			break;
		case WeaponSoundFamily.HeavyPolearm:
			num7 = 0.285f + num * 0.08f;
			num8 = 410f; num9 = 1520f; num10 = 0.44f; num11 = 0.62f; num12 = 0.07f; num13 = 1.44f; num14 = 3.1f;
			break;
		case WeaponSoundFamily.StaffWood:
			num7 = 0.195f + num2 * 0.05f;
			num8 = 490f; num9 = 1260f; num10 = 0.28f; num11 = 0.42f; num12 = 0f; num13 = 1.85f; num14 = 2.5f;
			break;
		case WeaponSoundFamily.JitteIronClub:
			num7 = 0.245f + num * 0.08f;
			num8 = 365f; num9 = 920f; num10 = 0.62f; num11 = 0.28f; num12 = 0.02f; num13 = 1.30f; num14 = 2.1f;
			break;
		default: // MartialArts fist/kick whip
			num7 = 0.135f;
			num8 = 740f; num9 = 1780f; num10 = 0.14f; num11 = 0.56f; num12 = 0f; num13 = 1.55f; num14 = 2.6f;
			break;
		}
		AudioGenreProfile gp = AudioGenreProfile.For(cfg.Genre);
		if (weapon.Family == WeaponSoundFamily.MartialArts)
		{
			num11 *= gp.UnarmedWhipScale;
			num13 *= gp.SwingQScale;
		}
		if (weapon.Family == WeaponSoundFamily.RingedSabre)
		{
			num12 *= gp.RingJingleScale;
		}
		float num15 = 1f;
		float num16 = 1f;
		float num17 = 1f;
		float num18 = 1f;
		float num19 = 1f;
		float num20 = 1f;
		float num21 = 0.44f;
		float num22 = 0.29f;
		float num23 = 0.32f + num * 0.1f;
		_attackCurve = 1f;
		_decayPower = 1.6f;
		_flutterHz = 7.5f + Rand() * 5f;
		_flutterDepth = 0.06f * variation;
		_flutterPhase0 = Rand() * (MathF.PI * 2f);
		_secondPeakFrac = 0.68f;
		_secondPeakAmp = 0f;
		_snapMix = 0.09f;
		switch (Archetype)
		{
		case SwingArchetype.WhipCut:
			num15 = 0.84f;
			num17 = 1.18f;
			num19 = 1.28f;
			num20 = 1.45f;
			num23 = 0.24f + Rand() * 0.06f;
			_attackCurve = 0.72f;
			_decayPower = 1.95f;
			_snapMix = 0.14f;
			break;
		case SwingArchetype.WideArc:
			num15 = 1.24f;
			num16 = 0.92f;
			num17 = 0.9f;
			num18 = 1.25f;
			num21 = 0.34f;
			num22 = 0.22f;
			num23 = 0.42f + Rand() * 0.09f;
			_attackCurve = 1.35f;
			_decayPower = 1.35f;
			_flutterDepth = 0.12f * variation;
			break;
		case SwingArchetype.DoubleFlutter:
			num15 = 1.12f;
			num16 = 1.04f;
			num17 = 1.08f;
			num23 = 0.29f + Rand() * 0.05f;
			_flutterHz = 11f + Rand() * 7.5f;
			_flutterDepth = 0.22f * variation;
			_secondPeakFrac = 0.6f + Rand() * 0.12f;
			_secondPeakAmp = 0.34f * Math.Clamp(variation, 0.3f, 1.3f);
			_decayPower = 1.45f;
			break;
		case SwingArchetype.LowChop:
			num15 = 1.06f;
			num16 = 0.76f;
			num17 = 0.78f;
			num18 = 1.55f;
			num19 = 0.68f;
			num20 = 0.45f;
			num23 = 0.36f + Rand() * 0.08f;
			_decayPower = 1.5f;
			break;
		case SwingArchetype.RazorThrust:
			num15 = 0.72f;
			num16 = 1.18f;
			num17 = 1.26f;
			num18 = 0.55f;
			num19 = 1.22f;
			num20 = 1.35f;
			num21 = 0.58f;
			num22 = 0.4f;
			num23 = 0.21f + Rand() * 0.06f;
			_attackCurve = 0.65f;
			_decayPower = 2.15f;
			_snapMix = 0.16f;
			break;
		}
		float gameSpeed = cfg.GameSpeed;
		float num24 = GameSpeedAcoustics.SwingDurationScale(gameSpeed);
		float num25 = GameSpeedAcoustics.SwingPitchScale(gameSpeed);
		float num26 = GameSpeedAcoustics.SwingRateScale(gameSpeed);
		float num27 = Math.Clamp(num7 * num15 * num4 * num24 / MathF.Pow(energy, 0.35f), 0.055f, 1.35f);
		TotalSamples = Math.Max(64, (int)MathF.Round(num27 * (float)SampleRate));
		_invTotal = 1f / (float)TotalSamples;
		_peakFrac = Math.Clamp(num23 + RandSigned() * 0.04f, 0.18f, 0.55f);
		_flutterHz *= num26;
		float num28 = 1.08f - num * 0.34f;
		float num29 = 0.88f + energy * 0.18f;
		_bodyPeakHz = Math.Clamp(num8 * num16 * num28 * num29 * num3 * num25, 85f, 2800f);
		_bodyStartHz = _bodyPeakHz * Math.Clamp(num21 / MathF.Sqrt(gp.SwingPitchSpan) + RandSigned() * 0.09f, 0.22f, 0.75f);
		_bodyEndHz = _bodyPeakHz * Math.Clamp(num22 + RandSigned() * 0.07f, 0.18f, 0.6f);
		_bodyQ = Math.Clamp(num13 * num6 * gp.SwingQScale, 0.75f, 3.6f);
		_bodyMix = 0.84f;
		_formant2Ratio = 1.42f + Rand() * 0.72f;
		_formant2Q = Math.Clamp((1.8f + Rand() * 1.4f) * num6 * gp.SwingQScale, 0.9f, 4.4f);
		_formant2Mix = (0.28f + Rand() * 0.26f) * (0.5f + 0.5f * variation);
		_subPeakHz = Math.Clamp((108f + (1f - num) * 78f) * num3 * num25, 55f, 340f);
		_subMix = num10 * num18 * (0.68f + num * 0.55f);
		_edgePeakHz = Math.Clamp(num9 * num17 * num5 * num28 * num29 * brightness * num3 * num25 * MathF.Sqrt(gp.SwingPitchSpan), 260f, 9200f);
		_edgeStartHz = _edgePeakHz * Math.Clamp((num21 + 0.04f) / MathF.Sqrt(gp.SwingPitchSpan) + RandSigned() * 0.08f, 0.24f, 0.78f);
		_edgeEndHz = _edgePeakHz * Math.Clamp(num22 + 0.04f + RandSigned() * 0.07f, 0.2f, 0.62f);
		_edgeQ = Math.Clamp(num14 * num6 * gp.SwingQScale, 1.1f, 7.6f);
		float edgeSharp = ((weapon.Family == WeaponSoundFamily.MartialArts) ? 0.58f : (0.35f + sharpness * 0.65f));
		_edgeMix = num11 * num19 * edgeSharp * (0.65f + brightness * 0.35f) * (0.78f + Rand() * 0.44f);
		float num30 = 0.35f + Rand() * 1.35f;
		_steelFreq1 = Math.Clamp((2550f + (1f - num) * 1650f) * num3 * num25 * (0.88f + Rand() * 0.26f), 1100f, 7600f);
		_steelFreq2 = _steelFreq1 * (1.52f + Rand() * 0.18f);
		_steelMix = num12 * num20 * num30 * sharpness * brightness * gp.SwingSheenScale;
		_snapMix *= gp.SwingSnapScale;
		_gain = cfg.Gain * (0.6f + energy * 0.3f) * (0.88f + Rand() * 0.24f);
		float Rand()
		{
			uint rng = _rng;
			rng ^= rng << 13;
			rng ^= rng >> 17;
			return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
		}
		float RandSigned()
		{
			return Rand() * 2f - 1f;
		}
	}

	private float NextWhite()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
	}

	private float NextPink()
	{
		float num = NextWhite();
		_pinkB0 = 0.99765f * _pinkB0 + num * 0.099046f;
		_pinkB1 = 0.963f * _pinkB1 + num * 0.2965164f;
		_pinkB2 = 0.57f * _pinkB2 + num * 1.0526913f;
		return (_pinkB0 + _pinkB1 + _pinkB2 + num * 0.1848f) * 0.24f;
	}

	public void Render(Span<float> buffer)
	{
		int num = _sampleIndex;
		int totalSamples = TotalSamples;
		if (num >= totalSamples)
		{
			buffer.Clear();
			return;
		}
		float invTotal = _invTotal;
		float peakFrac = _peakFrac;
		float num2 = 1f / peakFrac;
		float num3 = 1f / MathF.Max(0.05f, 1f - peakFrac);
		float invSr = _invSr;
		float num4 = MathF.PI * 2f * invSr;
		float num5 = MathF.PI * 2f * _flutterHz * invSr;
		for (int i = 0; i < buffer.Length; i++)
		{
			if (num >= totalSamples)
			{
				buffer[i] = 0f;
				continue;
			}
			float num6 = (float)num * invTotal;
			float num9;
			float num10;
			float num11;
			if (num6 < peakFrac)
			{
				float num7 = MathF.Pow(Math.Clamp(num6 * num2, 0f, 1f), _attackCurve);
				float num8 = num7 * num7 * (3f - 2f * num7);
				num9 = MathF.Sin(num7 * (MathF.PI / 2f));
				num10 = _bodyStartHz + (_bodyPeakHz - _bodyStartHz) * num8;
				num11 = _edgeStartHz + (_edgePeakHz - _edgeStartHz) * num8;
			}
			else
			{
				float num12 = (num6 - peakFrac) * num3;
				num9 = MathF.Pow(MathF.Max(0f, 1f - num12), _decayPower);
				float num13 = MathF.Pow(MathF.Max(0f, 1f - num12), 1.2f);
				num10 = _bodyEndHz + (_bodyPeakHz - _bodyEndHz) * num13;
				num11 = _edgeEndHz + (_edgePeakHz - _edgeEndHz) * num13;
			}
			if (_secondPeakAmp > 0.01f)
			{
				float num14 = num6 - _secondPeakFrac;
				float num15 = _secondPeakAmp * MathF.Exp((0f - num14 * num14) * 42f);
				num9 = Math.Min(1.08f, num9 + num15);
				num11 *= 1f + num15 * 0.35f;
			}
			float num16 = 1f + _flutterDepth * MathF.Sin(_flutterPhase0 + (float)num * num5);
			float num17 = MathF.Max(0f, num9 * num16);
			float num18 = num17 * num17;
			float num19 = num18 * MathF.Sqrt(MathF.Max(0f, num17));
			float num20 = 1f;
			if (num < 110)
			{
				num20 = (float)num * (1f / 110f);
			}
			else if (num6 > 0.88f)
			{
				num20 = MathF.Max(0f, (1f - num6) * 8.333334f);
			}
			float num21 = NextPink();
			float num22 = NextWhite();
			float input = num21 * 1.45f + num22 * 0.28f;
			float num23 = _bodySvf.ProcessBandpass(input, num10, _bodyQ, invSr) * _bodyMix * num18;
			float freqHz = Math.Min(num10 * _formant2Ratio, 7800f);
			float num24 = _formant2Svf.ProcessBandpass(num21 * 0.9f + num22 * 0.45f, freqHz, _formant2Q, invSr) * _formant2Mix * num18;
			float num25 = 0f;
			if (_subMix > 0.01f)
			{
				float freqHz2 = _subPeakHz * (0.65f + 0.5f * num9);
				num25 = _subSvf.ProcessLowpass(num21 * 1.65f, freqHz2, 0.9f, invSr) * _subMix * num18;
			}
			float num26 = _edgeSvf.ProcessBandpass(num22 * 0.82f + num21 * 0.52f, num11, _edgeQ, invSr) * _edgeMix * num19;
			float num27 = MathF.Exp((0f - (num6 - peakFrac) * (num6 - peakFrac)) * 55f);
			float num28 = _airSnapSvf.ProcessHighpass(num22, 2400f, 0.7f, invSr) * (_snapMix * _edgeMix * num27);
			float num29 = 0f;
			if (_steelMix > 0.005f)
			{
				float num30 = num27 * (0.45f + 0.55f * MathF.Abs(num22));
				_steelEnv = _steelEnv * 0.9985f + num30 * 0.0035f;
				_steelPhase1 += _steelFreq1 * (0.94f + 0.08f * num9) * num4;
				_steelPhase2 += _steelFreq2 * (0.94f + 0.08f * num9) * num4;
				if (_steelPhase1 > MathF.PI * 2f)
				{
					_steelPhase1 -= MathF.PI * 2f;
				}
				if (_steelPhase2 > MathF.PI * 2f)
				{
					_steelPhase2 -= MathF.PI * 2f;
				}
				num29 = (MathF.Sin(_steelPhase1) * 0.65f + MathF.Sin(_steelPhase2) * 0.35f) * _steelEnv * _steelMix * 2.1f;
			}
			float num31 = (num23 + num24 + num25 + num26 + num28 + num29) * _gain * num20;
			buffer[i] = MathF.Tanh(num31 * 1.32f) * 0.88f;
			num++;
		}
		_sampleIndex = num;
	}
}

/// <summary>
/// Continuous 44.1 kHz blade swing synthesizer driven at 60 to 120 Hz from live 3D weapon tip velocity.
/// Uses varispeed-interpolated tape-grain air noise across 6 distinct blade archetypes so slow-mo never turns into static.
/// </summary>
internal sealed class LiveBladeSwingSynth
{
	public static readonly string[] ArchetypeNames = new string[6]
	{
		"TachikazeWhistle",
		"DeepSweep",
		"WhipSnap",
		"TwinAirFlutter",
		"HollowWhoosh",
		"SteelSing"
	};

	public readonly int Archetype;

	private readonly int _sampleRate;

	private readonly float _invSr;

	private readonly int _maxSamples;

	private readonly float _gain;

	private readonly float _sharpness;

	private readonly float _subMix;

	private readonly float _subHz;

	private readonly float _bodyBaseHz;

	private readonly float _bodyPeakHz;

	private readonly float _bodyQ;

	private readonly float _bodyMix;

	private readonly float _formant2Ratio;

	private readonly float _formant2Q;

	private readonly float _formant2Mix;

	private readonly float _vortexBaseHz;

	private readonly float _vortexPeakHz;

	private readonly float _vortexQ;

	private readonly float _vortexMix;

	private readonly float _slitHz;

	private readonly float _slitQ;

	private readonly float _slitMix;

	private readonly float _sheenHz;

	private readonly float _sheen2Ratio;

	private readonly float _sheenMix;

	private readonly float _flutterHz;

	private readonly float _flutterDepth;

	private readonly float _ringJingleMix;

	private readonly float _effectiveSharpness;

	private readonly float _attackSlew;

	private readonly float _releaseSlew;

	private readonly float _impactCutSlew;

	private readonly float _speedSlew;

	private readonly float _pauseSlew;

	private volatile float _targetVel;

	private volatile float _targetEffSpeed;

	private volatile bool _released;

	private volatile bool _impactCut;

	private float _curVel;

	private float _curEffSpeed;

	private float _arcAgeSec;

	private float _pauseGain = 1f;

	private float _duckEnv = 1f;

	private float _sheenPhase;

	private float _sheenPhase2;

	private float _flutterPhase;

	private float _ringPhase;

	private float _ringModPhase;

	private SvfFilter _subSvf;

	private SvfFilter _bodySvf;

	private SvfFilter _formant2Svf;

	private SvfFilter _vortexSvf;

	private SvfFilter _slitSvf;

	private SvfFilter _slomoSubSvf;

	private float _slomoWarmLp;

	private float _pinkB0;

	private float _pinkB1;

	private float _pinkB2;

	private float _pink2B0;

	private float _pink2B1;

	private float _pink2B2;

	private float _an0;

	private float _an1;

	private float _an2;

	private float _an3;

	private float _airPhase;

	private float _vn0;

	private float _vn1;

	private float _vn2;

	private float _vn3;

	private float _vortexPhase;

	private uint _rng;

	private int _sampleIndex;

	public bool IsFinished => (_released && _curVel < 0.002f) || _sampleIndex >= _maxSamples;

	public LiveBladeSwingSynth(WeaponAcousticProfile weapon, float brightness, float gain, uint seed, float initialVelNorm, float initialEffSpeed, int sampleRate = 44100, int archetype = -1, float pitchBias = 0f, AudioGenre genre = AudioGenre.MartialArts80s, float initialDuckGain = 1f)
	{
		_sampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)_sampleRate;
		_maxSamples = _sampleRate * 12;
		_rng = ((seed == 0) ? 1370092321u : seed) ^ 0xA5A5F139u;
		if (_rng == 0)
		{
			_rng = 324508639u;
		}
		Archetype = ((archetype >= 0) ? (archetype % 6) : ((int)(_rng % 6u)));
		AudioGenreProfile gp = AudioGenreProfile.For(genre);
		float wtNorm = Math.Clamp(MathF.Log2(MathF.Max(1f, weapon.WeightKg)) / 5.5f, 0f, 1f);
		float lenNorm = Math.Clamp((weapon.Length - 10f) / 26f, 0f, 1f);
		_sharpness = weapon.Sharpness;
		float bright = Math.Clamp(brightness, 0.4f, 1.8f);
		_ringJingleMix = 0f;
		_effectiveSharpness = ((weapon.Family == WeaponSoundFamily.MartialArts) ? 0.62f : (0.38f + _sharpness * 0.62f));
		switch (weapon.Family)
		{
		case WeaponSoundFamily.Katana:
			_subHz = 145f; _subMix = 0.14f;
			_bodyBaseHz = 430f; _bodyPeakHz = 990f; _bodyQ = 1.50f;
			_vortexBaseHz = 1380f; _vortexPeakHz = 3100f; _vortexQ = 4.4f; _vortexMix = 0.92f;
			_sheenHz = 3650f; _sheenMix = 0.14f;
			break;
		case WeaponSoundFamily.Nodachi:
			_subHz = 122f; _subMix = 0.26f;
			_bodyBaseHz = 320f; _bodyPeakHz = 760f; _bodyQ = 1.44f;
			_vortexBaseHz = 1040f; _vortexPeakHz = 2380f; _vortexQ = 4.0f; _vortexMix = 0.86f;
			_sheenHz = 2950f; _sheenMix = 0.12f;
			break;
		case WeaponSoundFamily.WakizashiNinja:
			_subHz = 165f; _subMix = 0.10f;
			_bodyBaseHz = 560f; _bodyPeakHz = 1260f; _bodyQ = 1.62f;
			_vortexBaseHz = 1780f; _vortexPeakHz = 3920f; _vortexQ = 5.0f; _vortexMix = 0.96f;
			_sheenHz = 4250f; _sheenMix = 0.17f;
			break;
		case WeaponSoundFamily.Sabre:
			_subHz = 128f; _subMix = 0.24f;
			_bodyBaseHz = 340f; _bodyPeakHz = 790f; _bodyQ = 1.38f;
			_vortexBaseHz = 1050f; _vortexPeakHz = 2350f; _vortexQ = 3.7f; _vortexMix = 0.76f;
			_sheenHz = 3100f; _sheenMix = 0.11f;
			break;
		case WeaponSoundFamily.RingedSabre:
			_subHz = 126f; _subMix = 0.24f;
			_bodyBaseHz = 355f; _bodyPeakHz = 830f; _bodyQ = 1.45f;
			_vortexBaseHz = 1120f; _vortexPeakHz = 2520f; _vortexQ = 4.0f; _vortexMix = 0.80f;
			_sheenHz = 3300f; _sheenMix = 0.13f;
			_ringJingleMix = 0.18f * gp.RingJingleScale;
			break;
		case WeaponSoundFamily.HeavyPlank:
			_subHz = 88f; _subMix = 0.92f;
			_bodyBaseHz = 175f; _bodyPeakHz = 420f; _bodyQ = 1.28f;
			_vortexBaseHz = 510f; _vortexPeakHz = 1160f; _vortexQ = 2.6f; _vortexMix = 0.48f;
			_sheenHz = 2350f; _sheenMix = 0.06f;
			break;
		case WeaponSoundFamily.FragmentAxe:
			_subHz = 72f; _subMix = 1.15f;
			_bodyBaseHz = 145f; _bodyPeakHz = 350f; _bodyQ = 1.22f;
			_vortexBaseHz = 420f; _vortexPeakHz = 960f; _vortexQ = 2.3f; _vortexMix = 0.42f;
			_sheenHz = 2050f; _sheenMix = 0.04f;
			break;
		case WeaponSoundFamily.PaladinCross:
			_subHz = 108f; _subMix = 0.52f;
			_bodyBaseHz = 245f; _bodyPeakHz = 575f; _bodyQ = 1.32f;
			_vortexBaseHz = 760f; _vortexPeakHz = 1720f; _vortexQ = 3.1f; _vortexMix = 0.65f;
			_sheenHz = 2700f; _sheenMix = 0.08f;
			break;
		case WeaponSoundFamily.PolearmBlade:
			_subHz = 120f; _subMix = 0.30f;
			_bodyBaseHz = 295f; _bodyPeakHz = 710f; _bodyQ = 1.44f;
			_vortexBaseHz = 990f; _vortexPeakHz = 2280f; _vortexQ = 3.8f; _vortexMix = 0.76f;
			_sheenHz = 3100f; _sheenMix = 0.10f;
			break;
		case WeaponSoundFamily.HeavyPolearm:
			_subHz = 98f; _subMix = 0.50f;
			_bodyBaseHz = 225f; _bodyPeakHz = 530f; _bodyQ = 1.35f;
			_vortexBaseHz = 720f; _vortexPeakHz = 1660f; _vortexQ = 3.2f; _vortexMix = 0.64f;
			_sheenHz = 2600f; _sheenMix = 0.07f;
			break;
		case WeaponSoundFamily.StaffWood:
			_subHz = 130f; _subMix = 0.32f;
			_bodyBaseHz = 290f; _bodyPeakHz = 690f; _bodyQ = 2.25f;
			_vortexBaseHz = 620f; _vortexPeakHz = 1320f; _vortexQ = 2.6f; _vortexMix = 0.44f;
			_sheenHz = 1900f; _sheenMix = 0f;
			_effectiveSharpness = 0.38f;
			break;
		case WeaponSoundFamily.JitteIronClub:
			_subHz = 102f; _subMix = 0.64f;
			_bodyBaseHz = 205f; _bodyPeakHz = 465f; _bodyQ = 1.25f;
			_vortexBaseHz = 475f; _vortexPeakHz = 950f; _vortexQ = 2.1f; _vortexMix = 0.30f;
			_sheenHz = 2100f; _sheenMix = 0.01f;
			_effectiveSharpness = 0.25f;
			break;
		default: // MartialArts fist/kick whip
			_subHz = 138f; _subMix = 0.18f;
			_bodyBaseHz = 420f; _bodyPeakHz = 960f; _bodyQ = 1.55f;
			_vortexBaseHz = 880f; _vortexPeakHz = 1950f * gp.SwingPitchSpan; _vortexQ = 2.8f; _vortexMix = 0.58f * gp.UnarmedWhipScale;
			_sheenHz = 2400f; _sheenMix = 0f;
			break;
		}
		_bodyMix = 0.84f;
		_formant2Ratio = 1.72f;
		_formant2Q = 2.6f;
		_formant2Mix = 0.22f;
		_slitHz = 2450f;
		_slitQ = 4.8f;
		_slitMix = 0.14f;
		_sheen2Ratio = 2.74f;
		_flutterHz = 0f;
		_flutterDepth = 0f;

		switch (Archetype)
		{
		case 0: // TachikazeWhistle
			_bodyMix = 0.62f;
			_vortexQ = MathF.Max(_vortexQ, 6.8f);
			_vortexMix *= 1.18f;
			_slitHz = 2650f;
			_slitQ = 5.6f;
			_slitMix = 0.22f;
			_sheenMix *= 1.45f;
			break;
		case 1: // DeepSweep
			_subMix *= 1.48f;
			_bodyBaseHz *= 0.72f;
			_bodyPeakHz *= 0.78f;
			_bodyQ = 2.5f;
			_bodyMix = 1.06f;
			_vortexBaseHz *= 0.78f;
			_vortexPeakHz *= 0.82f;
			_vortexMix *= 0.56f;
			_slitMix = 0.06f;
			_sheenMix *= 0.45f;
			break;
		case 2: // WhipSnap
			_bodyBaseHz *= 0.82f;
			_bodyPeakHz *= 1.24f;
			_bodyQ = 2.15f;
			_vortexBaseHz *= 0.85f;
			_vortexPeakHz *= 1.26f;
			_vortexQ = 4.6f;
			_vortexMix *= 1.08f;
			_slitHz = 2850f;
			_slitQ = 4.5f;
			_slitMix = 0.20f;
			break;
		case 3: // TwinAirFlutter
			_flutterHz = 15.5f + ((_rng >> 8) & 15u) * 0.38f;
			_flutterDepth = 0.34f;
			_bodyQ = 2.2f;
			_vortexQ = 4.9f;
			_vortexMix *= 0.88f;
			_formant2Ratio = 1.56f;
			_formant2Mix = 0.36f;
			break;
		case 4: // HollowWhoosh
			_bodyQ = 2.8f;
			_bodyMix = 0.78f;
			_formant2Ratio = 1.94f;
			_formant2Q = 4.1f;
			_formant2Mix = 0.74f;
			_vortexMix *= 0.58f;
			_slitMix = 0.10f;
			break;
		default: // 5: SteelSing
			_bodyQ = 2.3f;
			_bodyMix = 0.74f;
			_vortexQ = 3.6f;
			_vortexMix *= 0.64f;
			_sheenHz *= 0.88f;
			_sheenMix = MathF.Max(0.16f, _sheenMix * 1.95f);
			_slitMix = 0.08f;
			break;
		}

		// Apply AudioGenre scaling with constant-loudness Q compensation so focused whistles stay dynamic
		_bodyQ = Math.Clamp(_bodyQ * gp.SwingQScale, 0.85f, 4.4f);
		_vortexQ = Math.Clamp(_vortexQ * gp.SwingQScale, 1.4f, 8.8f);
		_vortexMix *= MathF.Sqrt(4.2f / MathF.Max(2.4f, _vortexQ));
		_bodyPeakHz *= MathF.Sqrt(gp.SwingPitchSpan);
		_vortexPeakHz *= gp.SwingPitchSpan;
		_slitMix *= gp.SwingSnapScale;
		if (weapon.Family != WeaponSoundFamily.StaffWood && weapon.Family != WeaponSoundFamily.MartialArts)
		{
			_sheenMix = MathF.Min(0.24f, _sheenMix * gp.SwingSheenScale);
		}
		else
		{
			_sheenMix = 0f;
		}

		float bias = Math.Clamp(pitchBias, -0.25f, 0.25f);
		float pitchJitter = (0.91f + ((_rng & 255) / 255f) * 0.18f) * (1f + bias);
		float massTrim = 1.05f - wtNorm * 0.24f - lenNorm * 0.06f;
		_bodyBaseHz = Math.Clamp(_bodyBaseHz * massTrim * pitchJitter, 68f, 1800f);
		_bodyPeakHz = Math.Clamp(_bodyPeakHz * massTrim * pitchJitter, 130f, 3200f);
		_vortexBaseHz = Math.Clamp(_vortexBaseHz * massTrim * bright * pitchJitter, 160f, 4600f);
		_vortexPeakHz = Math.Clamp(_vortexPeakHz * massTrim * bright * pitchJitter, 280f, 7600f);
		_slitHz = Math.Clamp(_slitHz * massTrim * bright * pitchJitter, 420f, 5400f);
		_sheenHz = Math.Clamp(_sheenHz * pitchJitter * bright, 1100f, 5800f);
		_gain = Math.Clamp(gain, 0f, 2.5f) * 0.94f;

		_targetVel = Math.Clamp(initialVelNorm, 0.05f, 1.8f);
		_curVel = MathF.Min(_targetVel, 0.20f);
		_targetEffSpeed = Math.Clamp(initialEffSpeed, 0.12f, 20f);
		_curEffSpeed = _targetEffSpeed;
		_duckEnv = Math.Clamp(initialDuckGain, 0.02f, 1f);

		_attackSlew = 1f - MathF.Exp(-1f / (0.008f * (float)_sampleRate));
		_releaseSlew = 1f - MathF.Exp(-1f / (0.038f * (float)_sampleRate));
		_impactCutSlew = 1f - MathF.Exp(-1f / (0.014f * (float)_sampleRate));
		_speedSlew = 1f - MathF.Exp(-1f / (0.018f * (float)_sampleRate));
		_pauseSlew = 1f - MathF.Exp(-1f / (0.014f * (float)_sampleRate));

		for (int k = 0; k < 4; k++)
		{
			_an0 = _an1; _an1 = _an2; _an2 = _an3; _an3 = NextPinkPrimary();
			_vn0 = _vn1; _vn1 = _vn2; _vn2 = _vn3; _vn3 = NextPinkSecondary();
		}
	}

	public void UpdateLiveBlade(float velNorm, float effSpeed)
	{
		if (!_released)
		{
			_targetVel = Math.Clamp(velNorm, 0f, 1.8f);
			_targetEffSpeed = Math.Clamp(effSpeed, 0.12f, 20f);
		}
	}

	public void Release(bool impactCut)
	{
		_released = true;
		_targetVel = 0f;
		if (impactCut)
		{
			_impactCut = true;
		}
	}

	private float NextWhite()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
	}

	private float NextPinkPrimary()
	{
		float w = NextWhite();
		_pinkB0 = 0.99765f * _pinkB0 + w * 0.099046f;
		_pinkB1 = 0.963f * _pinkB1 + w * 0.2965164f;
		_pinkB2 = 0.57f * _pinkB2 + w * 1.0526913f;
		return (_pinkB0 + _pinkB1 + _pinkB2 + w * 0.1848f) * 0.24f;
	}

	private float NextPinkSecondary()
	{
		float w = NextWhite();
		_pink2B0 = 0.99765f * _pink2B0 + w * 0.099046f;
		_pink2B1 = 0.963f * _pink2B1 + w * 0.2965164f;
		_pink2B2 = 0.57f * _pink2B2 + w * 1.0526913f;
		return (_pink2B0 + _pink2B1 + _pink2B2 + w * 0.1848f) * 0.24f;
	}

	private static float Hermite(float y0, float y1, float y2, float y3, float t)
	{
		float a = 0.5f * (y2 - y0);
		float b = y0 - 2.5f * y1 + 2f * y2 - 0.5f * y3;
		return (((0.5f * (y3 - y0) + 1.5f * (y1 - y2)) * t + b) * t + a) * t + y1;
	}

	private float NextSmoothAir(float rate)
	{
		_airPhase += rate;
		while (_airPhase >= 1f)
		{
			_airPhase -= 1f;
			_an0 = _an1;
			_an1 = _an2;
			_an2 = _an3;
			_an3 = NextPinkPrimary();
		}
		return Hermite(_an0, _an1, _an2, _an3, _airPhase);
	}

	private float NextSmoothVortex(float rate)
	{
		_vortexPhase += rate;
		while (_vortexPhase >= 1f)
		{
			_vortexPhase -= 1f;
			_vn0 = _vn1;
			_vn1 = _vn2;
			_vn2 = _vn3;
			_vn3 = NextPinkSecondary();
		}
		return Hermite(_vn0, _vn1, _vn2, _vn3, _vortexPhase);
	}

	public void Render(Span<float> buffer, bool paused, float duckGain)
	{
		if (IsFinished)
		{
			buffer.Clear();
			return;
		}
		float targetPause = (paused ? 0f : 1f);
		float targetVel = (_released ? 0f : _targetVel);
		float targetEffSpd = _targetEffSpeed;
		float targetDuck = Math.Clamp(duckGain, 0.02f, 1f);
		if (_sampleIndex == 0) _duckEnv = targetDuck;
		float invSr = _invSr;
		float twoPiInvSr = MathF.PI * 2f * invSr;
		float attackSlew = _attackSlew;
		float relSlew = _impactCut ? _impactCutSlew : _releaseSlew;
		float speedSlew = _speedSlew;
		float pauseSlew = _pauseSlew;

		for (int i = 0; i < buffer.Length; i++)
		{
			_pauseGain += (targetPause - _pauseGain) * pauseSlew;
			float duckSlew = (targetDuck < _duckEnv) ? 0.0045f : 0.00018f;
			_duckEnv += (targetDuck - _duckEnv) * duckSlew;
			_curEffSpeed += (targetEffSpd - _curEffSpeed) * speedSlew;
			float vSlew = ((targetVel > _curVel) ? attackSlew : relSlew);
			_curVel += (targetVel - _curVel) * vSlew;

			if ((_released && _curVel < 0.002f) || (_pauseGain < 0.0005f && paused))
			{
				buffer[i] = 0f;
				_sampleIndex++;
				continue;
			}

			_arcAgeSec += Math.Clamp(_curEffSpeed, 0.12f, 8f) * invSr;
			float swell = (_arcAgeSec < 0.055f)
				? MathF.Sin(Math.Clamp(_arcAgeSec / 0.055f, 0f, 1f) * (MathF.PI * 0.5f))
				: (0.64f + 0.36f * MathF.Exp(-(_arcAgeSec - 0.055f) * 3.6f));

			float v = Math.Clamp(_curVel, 0f, 1.8f);
			float vComp = (v / (1f + 0.45f * v)) * swell;
			float spdPitch = (_curEffSpeed < 1f)
				? MathF.Pow(Math.Clamp(_curEffSpeed, 0.12f, 1f), 0.72f)
				: MathF.Pow(Math.Clamp(_curEffSpeed, 1f, 8f), 0.25f);

			float noiseRate = Math.Clamp(spdPitch, 0.16f, 1.85f);
			float airA = NextSmoothAir(noiseRate);
			float airB = NextSmoothVortex(noiseRate);

			float flutter = 1f;
			if (_flutterDepth > 0.005f)
			{
				_flutterPhase += _flutterHz * spdPitch * twoPiInvSr;
				if (_flutterPhase > MathF.PI * 2f)
				{
					_flutterPhase -= MathF.PI * 2f;
				}
				flutter = 1f - _flutterDepth * (0.5f - 0.5f * MathF.Cos(_flutterPhase));
			}
			float vMod = vComp * flutter;

			float subHz = Math.Clamp(_subHz * (0.72f + 0.42f * vComp) * spdPitch, 30f, 340f);
			float sub = _subSvf.ProcessBandpass(airA * 1.85f, subHz, 1.15f, invSr) * _subMix * vMod;

			float bodyHz = Math.Clamp((_bodyBaseHz + (_bodyPeakHz - _bodyBaseHz) * MathF.Min(1f, vComp)) * spdPitch, 48f, 4200f);
			float body = _bodySvf.ProcessBandpass(airA * 1.45f, bodyHz, _bodyQ, invSr) * _bodyMix * MathF.Pow(vMod, 1.12f);

			float formant2 = 0f;
			if (_formant2Mix > 0.01f)
			{
				float f2Hz = Math.Clamp(bodyHz * _formant2Ratio, 75f, 6400f);
				formant2 = _formant2Svf.ProcessBandpass(airB * 1.35f, f2Hz, _formant2Q, invSr) * _formant2Mix * MathF.Pow(vMod, 1.18f);
			}

			float vortexHz = Math.Clamp((_vortexBaseHz + (_vortexPeakHz - _vortexBaseHz) * MathF.Min(1.05f, vComp)) * spdPitch, 80f, 7600f);
			float vortex = _vortexSvf.ProcessBandpass(airB * 1.25f + airA * 0.45f, vortexHz, _vortexQ, invSr) * (_vortexMix * _effectiveSharpness) * MathF.Pow(vMod, 1.25f);

			float slit = 0f;
			if (_slitMix > 0.005f)
			{
				float slitFreq = Math.Clamp(_slitHz * spdPitch * (0.86f + 0.22f * vComp), 180f, 6400f);
				slit = _slitSvf.ProcessBandpass(airB * 1.15f, slitFreq, _slitQ, invSr) * (_slitMix * _effectiveSharpness * MathF.Pow(vMod, 1.35f));
			}

			float sheen = 0f;
			if (_sheenMix > 0.005f)
			{
				float sFreq = _sheenHz * spdPitch * (0.88f + 0.20f * MathF.Min(1.1f, vComp));
				_sheenPhase += sFreq * twoPiInvSr;
				_sheenPhase2 += sFreq * _sheen2Ratio * twoPiInvSr;
				if (_sheenPhase > MathF.PI * 2f) _sheenPhase -= MathF.PI * 2f;
				if (_sheenPhase2 > MathF.PI * 2f) _sheenPhase2 -= MathF.PI * 2f;
				sheen = (MathF.Sin(_sheenPhase) * 0.72f + MathF.Sin(_sheenPhase2) * 0.28f) * _sheenMix * MathF.Pow(vMod, 1.48f);
			}

			float ringJingle = 0f;
			if (_ringJingleMix > 0.005f)
			{
				float rBase = 2650f * spdPitch;
				_ringPhase += rBase * twoPiInvSr;
				_ringModPhase += 31f * spdPitch * twoPiInvSr;
				if (_ringPhase > MathF.PI * 2f) _ringPhase -= MathF.PI * 2f;
				if (_ringModPhase > MathF.PI * 2f) _ringModPhase -= MathF.PI * 2f;
				float mod = 0.45f + 0.55f * MathF.Max(0f, MathF.Sin(_ringModPhase));
				ringJingle = (MathF.Sin(_ringPhase) * 0.65f + MathF.Sin(_ringPhase * 1.78f) * 0.35f) * mod * _ringJingleMix * MathF.Pow(vMod, 1.25f);
			}

			float sample = (sub + body + formant2 + vortex + slit + sheen + ringJingle) * _gain;
			if (_curEffSpeed < 0.90f)
			{
				float cutoffHz = Math.Clamp(11500f * MathF.Sqrt(MathF.Max(0.12f, _curEffSpeed)), 1800f, 14000f);
				float lpCoeff = 1f - MathF.Exp(-2f * MathF.PI * cutoffHz * invSr);
				_slomoWarmLp += (sample - _slomoWarmLp) * lpCoeff;
				float slomoAmt = Math.Clamp((0.90f - _curEffSpeed) / 0.70f, 0f, 1f);
				float warmed = sample + (_slomoWarmLp - sample) * slomoAmt;
				float subBoost = _slomoSubSvf.ProcessLowpass(warmed, 125f, 0.80f, invSr);
				sample = warmed + subBoost * (slomoAmt * 0.34f);
			}

			float absSample = MathF.Abs(sample);
			if (absSample > 0.72f)
			{
				sample = MathF.Sign(sample) * (0.72f + 0.24f * MathF.Tanh((absSample - 0.72f) / 0.30f));
			}
			buffer[i] = sample * _pauseGain * _duckEnv;
			_sampleIndex++;
		}
	}
}

internal sealed class ProceduralClashSynth : IRawSynthSource
{
	public readonly int SampleRate;

	public readonly int TotalSamples;

	public readonly int Variant;

	private readonly float _invSr;

	private readonly float _gain;

	private readonly bool _isRobot;

	private readonly bool _isArmor;

	private readonly bool _isWood;

	private readonly float _ringJingleMix;

	private readonly float _slapbackMix;

	private readonly int _slapbackOffset;

	private readonly float _sparkCrackleMix;

	private readonly float _scrapeMix;

	private readonly float _scrapeQ;

	private readonly float _scrapeStartHz;

	private readonly float _scrapeEndHz;

	private readonly float _bodyPunchHz;

	private readonly float _transientSamples;

	private readonly int _doubleTapOffset;

	private readonly float _rehitAmp;

	private float _p0;

	private float _p1;

	private float _p2;

	private float _p3;

	private float _p4;

	private float _p5;

	private float _p6;

	private readonly float _w0;

	private readonly float _w1;

	private readonly float _w2;

	private readonly float _w3;

	private readonly float _w4;

	private readonly float _w5;

	private readonly float _w6;

	private float _a0;

	private float _a1;

	private float _a2;

	private float _a3;

	private float _a4;

	private float _a5;

	private float _a6;

	private readonly float _initA0;

	private readonly float _initA1;

	private readonly float _initA2;

	private readonly float _d0;

	private readonly float _d1;

	private readonly float _d2;

	private readonly float _d3;

	private readonly float _d4;

	private readonly float _d5;

	private readonly float _d6;

	private float _arcPhase1;

	private float _arcPhase2;

	private float _arcEnv;

	private readonly float _arcDecay;

	private readonly float _arcBaseW;

	private float _sparkPhase1;

	private float _sparkPhase2;

	private float _sparkModPhase;

	private readonly float _sparkW1;

	private readonly float _sparkW2;

	private readonly float _sparkModW;

	private float _pinkB0;

	private float _pinkB1;

	private float _pinkB2;

	private float _ringPhase;

	private float _ringModPhase;

	private SvfFilter _impactSvf;

	private SvfFilter _punchSvf;

	private SvfFilter _scrapeSvf;

	private SvfFilter _arcSvf;

	private uint _rng;

	private int _sampleIndex;

	public float DurationSeconds => (float)TotalSamples / (float)SampleRate;

	public bool IsFinished => _sampleIndex >= TotalSamples;

	public ProceduralClashSynth(in ClashSynthConfig cfg, int sampleRate = 44100)
	{
		SampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)SampleRate;
		_rng = cfg.Seed ^ 0xA5A51234u;
		if (_rng == 0)
		{
			_rng = 610839777u;
		}
		float power = cfg.Power;
		float brightness = cfg.Brightness;
		AudioGenreProfile gp = AudioGenreProfile.For(cfg.Genre);
		_isRobot = cfg.Style == ClashStyle.RobotArc;
		_isArmor = cfg.Style == ClashStyle.ArmorGlint;
		_isWood = !_isRobot && !_isArmor && cfg.WeaponFamily == WeaponSoundFamily.StaffWood;
		Variant = ((cfg.Variant >= 0) ? (cfg.Variant % 5) : ((int)(cfg.Seed % 5u)));
		float num2;
		float num3;
		float num4;
		float num;
		switch (cfg.Style)
		{
		case ClashStyle.HeavyClash:
			num = (980f + Rand() * 360f) * (0.92f + brightness * 0.14f);
			num2 = 0.25f + power * 0.04f;
			num3 = 0.46f;
			num4 = 0.14f;
			_scrapeMix = 0.52f;
			_bodyPunchHz = 195f + Rand() * 75f;
			break;
		case ClashStyle.ArmorGlint:
			num = (680f + Rand() * 260f) * (0.92f + brightness * 0.12f);
			num2 = 0.17f + power * 0.03f;
			num3 = 0.38f;
			num4 = 0.06f;
			_scrapeMix = 0.36f;
			_bodyPunchHz = 155f + Rand() * 60f;
			break;
		case ClashStyle.RobotArc:
			num = (1080f + Rand() * 340f) * (0.92f + brightness * 0.12f);
			num2 = 0.22f + power * 0.035f;
			num3 = 0.40f;
			num4 = 0.26f;
			_scrapeMix = 0.45f;
			_bodyPunchHz = 210f + Rand() * 70f;
			break;
		default:
			num = (1280f + Rand() * 440f) * (0.92f + brightness * 0.14f);
			num2 = 0.20f + power * 0.035f;
			num3 = 0.44f;
			num4 = 0.13f;
			_scrapeMix = 0.48f;
			_bodyPunchHz = 225f + Rand() * 85f;
			break;
		}
		float gameSpeed = cfg.GameSpeed;
		float num5 = GameSpeedAcoustics.ClashDurationScale(gameSpeed);
		float num6 = GameSpeedAcoustics.ClashPitchScale(gameSpeed);
		_scrapeQ = 3.6f;
		_rehitAmp = 0.62f;
		float decayScale = (_isArmor ? 0.65f : 1f);
		float beatRatio = 1.135f + Rand() * 0.06f;
		float doubleTapSec = 0.0022f + Rand() * 0.0032f;
		_ringJingleMix = 0f;

		if (!_isRobot && !_isArmor)
		{
			switch (cfg.WeaponFamily)
			{
			case WeaponSoundFamily.Nodachi:
				num *= 0.84f; _bodyPunchHz *= 0.88f; decayScale *= 1.15f;
				break;
			case WeaponSoundFamily.WakizashiNinja:
				num *= 1.26f; _bodyPunchHz *= 1.15f; decayScale *= 0.92f;
				break;
			case WeaponSoundFamily.RingedSabre:
				num *= 1.05f; _ringJingleMix = 0.22f * gp.RingJingleScale;
				break;
			case WeaponSoundFamily.HeavyPlank:
				num *= 0.62f; _bodyPunchHz *= 0.68f; decayScale *= 1.08f;
				break;
			case WeaponSoundFamily.FragmentAxe:
				num *= 0.54f; _bodyPunchHz *= 0.62f; decayScale *= 0.95f;
				break;
			case WeaponSoundFamily.PaladinCross:
				num *= 0.74f; _bodyPunchHz *= 0.78f;
				break;
			case WeaponSoundFamily.PolearmBlade:
				num *= 0.94f;
				break;
			case WeaponSoundFamily.HeavyPolearm:
				num *= 0.76f; _bodyPunchHz *= 0.80f;
				break;
			case WeaponSoundFamily.StaffWood:
				num = 335f + Rand() * 85f;
				_bodyPunchHz = 185f + Rand() * 55f;
				decayScale = 0.34f;
				num2 = 0.14f + power * 0.02f;
				num4 = 0f;
				_scrapeMix *= 0.25f;
				break;
			case WeaponSoundFamily.JitteIronClub:
				num *= 0.72f; _bodyPunchHz *= 0.74f; decayScale *= 0.66f; num4 *= 0.55f;
				break;
			}
		}

		// Apply AudioGenre tuning
		if (!_isWood)
		{
			num *= gp.ClashPitchScale;
			decayScale *= gp.ClashDecayScale;
			num4 *= gp.ClashShimmerScale;
			num2 = MathF.Max(num2, num2 * (0.65f + 0.35f * gp.ClashDecayScale));
		}
		_slapbackMix = (_isWood ? 0f : gp.ClashSlapbackMix);
		_slapbackOffset = (int)((float)SampleRate * Math.Clamp(0.034f * num5, 0.012f, 0.08f));

		if (!_isRobot && !_isArmor && !_isWood)
		{
			switch (Variant)
			{
			case 1: // EdgeBind
				_scrapeMix *= 1.45f;
				_scrapeQ = 8.8f;
				num *= 0.94f;
				break;
			case 2: // CrossguardLock
				num *= 0.72f;
				_bodyPunchHz *= 0.72f;
				decayScale *= 0.78f;
				_scrapeMix *= 0.65f;
				break;
			case 3: // DeflectPing
				num *= 1.24f;
				beatRatio = 1.038f + Rand() * 0.016f;
				decayScale *= 1.16f;
				num2 += 0.03f;
				break;
			case 4: // ChatterClash
				doubleTapSec = 0.022f + Rand() * 0.012f;
				_rehitAmp = 0.85f;
				num2 += 0.04f;
				break;
			default: // 0: CleanParry
				break;
			}
		}

		num *= num6;
		_bodyPunchHz = Math.Clamp(_bodyPunchHz * num6, 95f, 480f);
		_scrapeStartHz = Math.Clamp((2400f + Rand() * 1400f) * num6, 1100f, 4800f);
		_scrapeEndHz = Math.Clamp(_scrapeStartHz * (0.48f + Rand() * 0.14f), 800f, 2400f);
		float num7 = Math.Clamp(num2 * num5, 0.10f, 0.55f);
		TotalSamples = Math.Max(128, (int)MathF.Round(num7 * (float)SampleRate));
		_transientSamples = (float)SampleRate * Math.Clamp(0.012f * num5, 0.005f, 0.024f);
		_doubleTapOffset = (int)((float)SampleRate * Math.Clamp(doubleTapSec * num5, 0.0008f, 0.045f));
		_sparkCrackleMix = num4 * Math.Clamp(power, 0.75f, 1.5f);
		float num8 = MathF.PI * 2f * _invSr;
		float num9 = Math.Clamp(num * 1f * Detune(), 280f, 14000f);
		float num10 = Math.Clamp(num * beatRatio * Detune(), 320f, 14500f);
		float num11 = Math.Clamp(num * 1.71f * Detune(), 440f, 15000f);
		float num12 = Math.Clamp(num * 2.43f * Detune(), 580f, 16000f);
		float num13 = Math.Clamp(num * 3.31f * Detune(), 740f, 16500f);
		float num14 = Math.Clamp(num * 4.48f * Detune(), 900f, 17000f);
		float num15 = Math.Clamp(num * 5.85f * Detune(), 1050f, 17500f);
		_w0 = num9 * num8;
		_w1 = num10 * num8;
		_w2 = num11 * num8;
		_w3 = num12 * num8;
		_w4 = num13 * num8;
		_w5 = num14 * num8;
		_w6 = num15 * num8;
		_a0 = num3 * (_isArmor ? 0.36f : 0.28f);
		_a1 = num3 * (_isArmor ? 0.30f : 0.25f);
		_a2 = num3 * (_isArmor ? 0.24f : 0.24f);
		_a3 = num3 * (_isArmor ? 0.16f : 0.20f) * brightness;
		_a4 = num3 * (_isArmor ? 0.10f : 0.14f) * brightness;
		_a5 = num3 * (_isArmor ? 0.06f : 0.09f) * brightness;
		_a6 = num3 * (_isArmor ? 0.04f : 0.05f) * brightness;
		_initA0 = _a0;
		_initA1 = _a1;
		_initA2 = _a2;
		float num16 = decayScale * num5;
		_d0 = DecayFor(0.092f * num16);
		_d1 = DecayFor(0.076f * num16);
		_d2 = DecayFor(0.060f * num16);
		_d3 = DecayFor(0.048f * num16);
		_d4 = DecayFor(0.037f * num16);
		_d5 = DecayFor(0.029f * num16);
		_d6 = DecayFor(0.022f * num16);
		_sparkW1 = Math.Clamp((3300f + Rand() * 1400f) * num6, 1600f, 6800f) * num8;
		_sparkW2 = Math.Clamp((4800f + Rand() * 1800f) * num6, 2200f, 8800f) * num8;
		_sparkModW = (34f + Rand() * 28f) * num6 * num8;
		_arcEnv = (_isRobot ? (1.15f * Math.Clamp(power, 0.75f, 1.6f)) : 0f);
		_arcDecay = DecayFor(0.095f * num5);
		_arcBaseW = (110f + Rand() * 45f) * num6 * num8;
		_gain = cfg.Gain * Math.Clamp(0.75f + power * 0.36f, 0.65f, 1.75f);
		float DecayFor(float tauSec)
		{
			return MathF.Exp(-1f / MathF.Max(1f, tauSec * (float)SampleRate));
		}
		float Detune()
		{
			return 1f + RandSigned() * 0.028f;
			float RandSigned()
			{
				return Rand() * 2f - 1f;
			}
		}
		float Rand()
		{
			uint rng = _rng;
			rng ^= rng << 13;
			rng ^= rng >> 17;
			return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
		}
	}

	private float NextWhite()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
	}

	private float Next01()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
	}

	private float NextPink()
	{
		float w = NextWhite();
		_pinkB0 = 0.99765f * _pinkB0 + w * 0.099046f;
		_pinkB1 = 0.963f * _pinkB1 + w * 0.2965164f;
		_pinkB2 = 0.57f * _pinkB2 + w * 1.0526913f;
		return (_pinkB0 + _pinkB1 + _pinkB2 + w * 0.1848f) * 0.24f;
	}

	public void Render(Span<float> buffer)
	{
		int num = _sampleIndex;
		int totalSamples = TotalSamples;
		if (num >= totalSamples)
		{
			buffer.Clear();
			return;
		}
		float invSr = _invSr;
		int num2 = Math.Min(totalSamples / 5, (int)((float)SampleRate * 0.045f));
		int num3 = totalSamples - num2;
		float num4 = 1f / (float)Math.Max(1, num2);
		for (int i = 0; i < buffer.Length; i++)
		{
			if (num >= totalSamples)
			{
				buffer[i] = 0f;
				continue;
			}
			float num6 = NextPink() * 1.25f;
			float num7 = 0f;
			if ((float)num < _transientSamples * 3f || (Variant == 4 && num >= _doubleTapOffset && num < _doubleTapOffset + (int)_transientSamples * 2))
			{
				float num8 = MathF.Exp((float)(-num) / MathF.Max(1f, _transientSamples * 0.36f));
				int num9 = num - _doubleTapOffset;
				float num10 = ((num9 >= 0) ? (_rehitAmp * MathF.Exp((float)(-num9) / MathF.Max(1f, _transientSamples * 0.44f))) : 0f);
				float num11 = _impactSvf.ProcessBandpass(num6, 1720f, 1.25f, invSr) * (num8 + num10) * 1.25f;
				float num12 = _punchSvf.ProcessBandpass(num6, _bodyPunchHz, 1.35f, invSr) * (num8 + num10 * 0.65f) * 1.48f;
				num7 = num11 + num12;
			}
			if ((Variant == 4 && !_isRobot && !_isArmor && num == _doubleTapOffset) || (_slapbackMix > 0.02f && num == _slapbackOffset))
			{
				float boost = (num == _slapbackOffset) ? _slapbackMix : 0.52f;
				_a0 = MathF.Max(_a0, _initA0 * boost);
				_a1 = MathF.Max(_a1, _initA1 * boost);
				_a2 = MathF.Max(_a2, _initA2 * (boost * 0.92f));
			}
			float num13 = 0f;
			float num14 = (float)num * invSr;
			if (num14 > 0.004f && num14 < 0.14f && _scrapeMix > 0.01f)
			{
				float num15 = Math.Clamp((num14 - 0.004f) * 8.333334f, 0f, 1f);
				float num16 = MathF.Sin(num15 * MathF.PI) * MathF.Exp((0f - num15) * 2.2f);
				float freqHz = _scrapeStartHz + (_scrapeEndHz - _scrapeStartHz) * num15;
				num13 = _scrapeSvf.ProcessBandpass(num6, freqHz, _scrapeQ, invSr) * _scrapeMix * num16 * 1.28f;
			}
			_p0 += _w0;
			_p1 += _w1;
			_p2 += _w2;
			_p3 += _w3;
			_p4 += _w4;
			_p5 += _w5;
			_p6 += _w6;
			if (_p0 > MathF.PI * 2f) _p0 -= MathF.PI * 2f;
			if (_p1 > MathF.PI * 2f) _p1 -= MathF.PI * 2f;
			if (_p2 > MathF.PI * 2f) _p2 -= MathF.PI * 2f;
			if (_p3 > MathF.PI * 2f) _p3 -= MathF.PI * 2f;
			if (_p4 > MathF.PI * 2f) _p4 -= MathF.PI * 2f;
			if (_p5 > MathF.PI * 2f) _p5 -= MathF.PI * 2f;
			if (_p6 > MathF.PI * 2f) _p6 -= MathF.PI * 2f;
			float num17 = MathF.Tanh((MathF.Sin(_p0) * _a0 + MathF.Sin(_p1) * _a1 + MathF.Sin(_p2) * _a2 + MathF.Sin(_p3) * _a3 + MathF.Sin(_p4) * _a4 + MathF.Sin(_p5) * _a5 + MathF.Sin(_p6) * _a6) * 0.90f) * 0.74f;
			_a0 *= _d0;
			_a1 *= _d1;
			_a2 *= _d2;
			_a3 *= _d3;
			_a4 *= _d4;
			_a5 *= _d5;
			_a6 *= _d6;
			float num18 = 0f;
			if (num14 > 0.004f && num14 < 0.22f && _sparkCrackleMix > 0.01f)
			{
				float sparkDecay = MathF.Exp((0f - num14) * 14f);
				_sparkPhase1 += _sparkW1;
				_sparkPhase2 += _sparkW2;
				_sparkModPhase += _sparkModW;
				if (_sparkPhase1 > MathF.PI * 2f) _sparkPhase1 -= MathF.PI * 2f;
				if (_sparkPhase2 > MathF.PI * 2f) _sparkPhase2 -= MathF.PI * 2f;
				if (_sparkModPhase > MathF.PI * 2f) _sparkModPhase -= MathF.PI * 2f;
				float shimmerMod = 0.55f + 0.45f * MathF.Sin(_sparkModPhase);
				float shimmerTone = (MathF.Sin(_sparkPhase1) * 0.62f + MathF.Sin(_sparkPhase2) * 0.38f) * shimmerMod;
				num18 = shimmerTone * sparkDecay * _sparkCrackleMix * 0.24f;
			}
			float num23 = 0f;
			if (_isRobot && _arcEnv > 0.002f)
			{
				_arcPhase1 += _arcBaseW;
				_arcPhase2 += _arcBaseW * 3.07f;
				if (_arcPhase1 > MathF.PI * 2f) _arcPhase1 -= MathF.PI * 2f;
				if (_arcPhase2 > MathF.PI * 2f) _arcPhase2 -= MathF.PI * 2f;
				float num24 = (float)MathF.Sign(MathF.Sin(_arcPhase1)) * 0.5f + MathF.Sin(_arcPhase2) * 0.4f;
				float num25 = num6 * 0.42f;
				num23 = _arcSvf.ProcessBandpass(num24 * 0.68f + num25, 2200f + MathF.Abs(num24) * 2400f, 2.4f, invSr) * _arcEnv * 0.95f;
				_arcEnv *= _arcDecay;
			}
			float ringClash = 0f;
			if (_ringJingleMix > 0.005f && num14 < 0.30f)
			{
				_ringPhase += 2750f * invSr * MathF.PI * 2f;
				_ringModPhase += 38f * invSr * MathF.PI * 2f;
				if (_ringPhase > MathF.PI * 2f) _ringPhase -= MathF.PI * 2f;
				if (_ringModPhase > MathF.PI * 2f) _ringModPhase -= MathF.PI * 2f;
				float rDecay = MathF.Exp((0f - num14) * 11f);
				ringClash = (MathF.Sin(_ringPhase) * 0.65f + MathF.Sin(_ringPhase * 1.76f) * 0.35f) * (0.5f + 0.5f * MathF.Sin(_ringModPhase)) * rDecay * _ringJingleMix;
			}
			float num26 = 1f;
			if (num < 14)
			{
				num26 = (float)num * (1f / 14f);
			}
			else if (num >= num3)
			{
				num26 = MathF.Max(0f, (float)(totalSamples - num) * num4);
			}
			float num27 = (num7 + num13 + num17 + num18 + num23 + ringClash) * _gain * num26;
			buffer[i] = MathF.Tanh(num27 * 1.02f) * 0.90f;
			num++;
		}
		_sampleIndex = num;
	}
}

internal sealed class ProceduralBoltSynth : IRawSynthSource
{
	public readonly int SampleRate;

	public readonly int TotalSamples;

	public readonly BoltAudioKind Kind;

	public readonly BoltWeightClass Weight;

	private readonly float _invSr;

	private readonly float _invTotal;

	private readonly float _gain;

	private readonly bool _isHarpoon;

	private float _ph0;

	private float _ph1;

	private float _ph2;

	private float _ph3;

	private float _w0;

	private float _w1;

	private float _w2;

	private float _w3;

	private float _amp0;

	private float _amp1;

	private float _amp2;

	private float _amp3;

	private readonly float _dec0;

	private readonly float _dec1;

	private readonly float _dec2;

	private readonly float _dec3;

	private readonly float _pitchGlide;

	private readonly float _fmDepth;

	private readonly float _fmW;

	private float _fmPhase;

	private readonly float _noiseStartHz;

	private readonly float _noisePeakHz;

	private readonly float _noiseEndHz;

	private readonly float _noiseQ;

	private readonly float _noiseMix;

	private readonly float _fletchHz;

	private readonly float _fletchDepth;

	private readonly float _peakFrac;

	private readonly float _thumpHz;

	private readonly float _thumpMix;

	private SvfFilter _svfMain;

	private SvfFilter _svfAirHp;

	private SvfFilter _svfClick;

	private SvfFilter _svfThump;

	private uint _rng;

	private int _sampleIndex;

	public float DurationSeconds => (float)TotalSamples / (float)SampleRate;

	public bool IsFinished => _sampleIndex >= TotalSamples;

	public ProceduralBoltSynth(in BoltSynthConfig cfg, int sampleRate = 44100)
	{
		SampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)SampleRate;
		Kind = cfg.Kind;
		Weight = cfg.Weight;
		_rng = cfg.Seed ^ 0x6C8E9CF5;
		if (_rng == 0)
		{
			_rng = 1999835545u;
		}
		float num = MathF.PI * 2f * _invSr;
		float gameSpeed = cfg.GameSpeed;
		float gsDur = GameSpeedAcoustics.BoltDurationScale(gameSpeed);
		float num2 = GameSpeedAcoustics.BoltPitchScale(gameSpeed);
		float num3 = GameSpeedAcoustics.BoltRateScale(gameSpeed);
		float speedNorm = cfg.SpeedNorm;
		float brightness = cfg.Brightness;
		float num4 = (1f + RandSigned() * 0.16f) * num2;
		float num5 = cfg.Weight switch
		{
			BoltWeightClass.LightArrow => 1.32f, 
			BoltWeightClass.HeavyHarpoon => 0.54f, 
			_ => 1f, 
		};
		bool flag = (_isHarpoon = cfg.Weight == BoltWeightClass.HeavyHarpoon);
		_pitchGlide = 1f;
		_fmDepth = 0f;
		_fmW = 0f;
		_peakFrac = 0.35f;
		_fletchHz = 0f;
		_fletchDepth = 0f;
		_thumpHz = 160f;
		_thumpMix = 0f;
		float num6;
		switch (cfg.Kind)
		{
		case BoltAudioKind.Launch:
		{
			num6 = (flag ? 0.28f : 0.17f) * (0.86f + Rand() * 0.26f) * gsDur;
			float num9 = Math.Clamp((240f + Rand() * 95f) * num5 * num4, 70f, 540f);
			_w0 = num9 * num;
			_w1 = num9 * (2.01f + RandSigned() * 0.02f) * num;
			_w2 = num9 * (3.04f + RandSigned() * 0.03f) * num;
			_w3 = (flag ? 960f : 2350f) * num4 * num;
			_amp0 = (flag ? 0.62f : 0.56f);
			_amp1 = 0.36f;
			_amp2 = 0.22f * brightness;
			_amp3 = (flag ? 0.42f : 0.34f);
			_dec0 = DecayScaled(flag ? 0.12f : 0.072f);
			_dec1 = DecayScaled(flag ? 0.075f : 0.045f);
			_dec2 = DecayScaled(0.028f);
			_dec3 = DecayScaled(0.009f);
			_noiseStartHz = 4200f * num5 * brightness * num2;
			_noisePeakHz = Math.Clamp(5600f * num5 * speedNorm * brightness * num4, 1800f, 9200f);
			_noiseEndHz = 2800f * num5 * num2;
			_noiseQ = 4.2f;
			_noiseMix = 0.28f;
			_peakFrac = 0.09f;
			_thumpHz = Math.Clamp((flag ? 98f : 210f) * num2, 60f, 320f);
			_thumpMix = (flag ? 0.85f : 0.24f);
			break;
		}
		case BoltAudioKind.Flyby:
		{
			num6 = (flag ? 0.3f : 0.175f) / MathF.Pow(speedNorm, 0.35f) * (0.86f + Rand() * 0.26f) * gsDur;
			float num11 = Math.Clamp((3600f + Rand() * 1250f) * num5 * speedNorm * brightness * num4, 950f, 8200f);
			_w0 = num11 * num;
			_w1 = num11 * (flag ? 1.52f : 1.98f) * num;
			_w2 = (flag ? 580f : 1850f) * num4 * num;
			_w3 = 0f;
			_amp0 = (flag ? 0.44f : 0.36f);
			_amp1 = (flag ? 0.22f : 0.18f);
			_amp2 = (flag ? 0.24f : 0.1f);
			_amp3 = 0f;
			_dec0 = DecayFor(num6 * 0.72f);
			_dec1 = DecayFor(num6 * 0.55f);
			_dec2 = DecayFor(num6 * 0.6f);
			_dec3 = 0.99f;
			_pitchGlide = MathF.Pow(0.36f, 1f / Math.Max(80f, num6 * (float)SampleRate));
			_noisePeakHz = Math.Clamp((5400f + Rand() * 1600f) * num5 * speedNorm * brightness * num4, 1600f, 10500f);
			_noiseStartHz = _noisePeakHz * 0.8f;
			_noiseEndHz = _noisePeakHz * 0.34f;
			_noiseQ = (flag ? 5.2f : 7.5f);
			_noiseMix = 0.74f;
			_fletchHz = (flag ? 38f : 78f) * (0.82f + Rand() * 0.38f) * num3;
			_fletchDepth = 0.58f;
			_peakFrac = 0.34f + RandSigned() * 0.06f;
			_thumpHz = Math.Clamp(120f * num2, 70f, 240f);
			_thumpMix = (flag ? 0.34f : 0f);
			break;
		}
		case BoltAudioKind.Landed:
		{
			num6 = (flag ? 0.27f : 0.19f) * (0.86f + Rand() * 0.26f) * gsDur;
			float num8 = Math.Clamp((340f + Rand() * 190f) * num5 * num4, 105f, 920f);
			_w0 = num8 * num;
			_w1 = num8 * 2.756f * num;
			_w2 = num8 * 5.404f * num;
			_w3 = (flag ? 1180f : 2100f) * num4 * num;
			_amp0 = 0.58f;
			_amp1 = 0.3f;
			_amp2 = 0.14f * brightness;
			_amp3 = (flag ? 0.24f : 0.12f);
			_dec0 = DecayScaled(flag ? 0.095f : 0.068f);
			_dec1 = DecayScaled(0.036f);
			_dec2 = DecayScaled(0.018f);
			_dec3 = DecayScaled(0.014f);
			_noiseStartHz = 3200f * num2;
			_noisePeakHz = 2200f * num4;
			_noiseEndHz = 900f * num2;
			_noiseQ = 2.2f;
			_noiseMix = 0.36f;
			_peakFrac = 0.06f;
			_thumpHz = Math.Clamp((flag ? 110f : 185f) * num2, 60f, 300f);
			_thumpMix = (flag ? 0.95f : 0.62f);
			break;
		}
		case BoltAudioKind.ArmorDeflect:
		{
			num6 = 0.27f * (0.86f + Rand() * 0.28f) * gsDur;
			float num10 = Math.Clamp((2250f + Rand() * 950f) * (flag ? 0.72f : 1.08f) * brightness * num4, 850f, 6800f);
			_w0 = num10 * num;
			_w1 = num10 * 1.54f * num;
			_w2 = num10 * 2.68f * num;
			_w3 = num10 * 0.48f * num;
			_amp0 = 0.5f;
			_amp1 = 0.32f;
			_amp2 = 0.2f;
			_amp3 = 0.18f;
			_dec0 = DecayScaled(0.105f);
			_dec1 = DecayScaled(0.072f);
			_dec2 = DecayScaled(0.038f);
			_dec3 = DecayScaled(0.048f);
			_pitchGlide = MathF.Pow(0.46f, 1f / Math.Max(90f, num6 * (float)SampleRate));
			_fmDepth = 0.065f;
			_fmW = (34f + Rand() * 24f) * num3 * num;
			_noiseStartHz = 5600f * num2;
			_noisePeakHz = 4200f * num2;
			_noiseEndHz = 1800f * num2;
			_noiseQ = 3f;
			_noiseMix = 0.34f;
			_peakFrac = 0.05f;
			_thumpHz = Math.Clamp(260f * num2, 110f, 400f);
			_thumpMix = 0.22f;
			break;
		}
		default:
		{
			num6 = (flag ? 0.18f : 0.12f) * (0.85f + Rand() * 0.28f) * gsDur;
			float num7 = Math.Clamp((165f + Rand() * 60f) * num5 * num4, 55f, 440f);
			_w0 = num7 * num;
			_w1 = num7 * 2.25f * num;
			_w2 = 0f;
			_w3 = 0f;
			_amp0 = 0.5f;
			_amp1 = 0.2f;
			_amp2 = 0f;
			_amp3 = 0f;
			_dec0 = DecayScaled(0.032f);
			_dec1 = DecayScaled(0.016f);
			_dec2 = 0.99f;
			_dec3 = 0.99f;
			_noiseStartHz = 2800f * num2;
			_noisePeakHz = 1650f * num4;
			_noiseEndHz = 600f * num2;
			_noiseQ = 1.6f;
			_noiseMix = 0.52f;
			_peakFrac = 0.08f;
			_thumpHz = Math.Clamp((flag ? 95f : 150f) * num2, 55f, 260f);
			_thumpMix = (flag ? 1.1f : 0.8f);
			break;
		}
		}
		TotalSamples = Math.Max(64, (int)MathF.Round(Math.Clamp(num6, 0.048f, 1.35f) * (float)SampleRate));
		_invTotal = 1f / (float)TotalSamples;
		_gain = cfg.Gain * (flag ? 1.12f : 0.96f) * (0.88f + Rand() * 0.24f);
		float DecayFor(float tauSec)
		{
			return MathF.Exp(-1f / MathF.Max(1f, tauSec * (float)SampleRate));
		}
		float DecayScaled(float tauSec)
		{
			return DecayFor(tauSec * gsDur);
		}
		float Rand()
		{
			uint rng = _rng;
			rng ^= rng << 13;
			rng ^= rng >> 17;
			return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
		}
		float RandSigned()
		{
			return Rand() * 2f - 1f;
		}
	}

	private float NextWhite()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
	}

	public void Render(Span<float> buffer)
	{
		int num = _sampleIndex;
		int totalSamples = TotalSamples;
		if (num >= totalSamples)
		{
			buffer.Clear();
			return;
		}
		float invSr = _invSr;
		float invTotal = _invTotal;
		float num2 = Math.Clamp(_peakFrac, 0.04f, 0.65f);
		float num3 = 1f / num2;
		float num4 = 1f / MathF.Max(0.05f, 1f - num2);
		float num5 = MathF.PI * 2f * _fletchHz * invSr;
		bool flag = Kind == BoltAudioKind.Flyby;
		for (int i = 0; i < buffer.Length; i++)
		{
			if (num >= totalSamples)
			{
				buffer[i] = 0f;
				continue;
			}
			float num6 = (float)num * invTotal;
			float num7 = NextWhite();
			float num8 = 1f;
			if (_fmDepth > 0.001f)
			{
				_fmPhase += _fmW;
				if (_fmPhase > MathF.PI * 2f)
				{
					_fmPhase -= MathF.PI * 2f;
				}
				num8 = 1f + _fmDepth * MathF.Sin(_fmPhase);
			}
			_ph0 += _w0 * num8;
			_ph1 += _w1 * num8;
			_ph2 += _w2;
			_ph3 += _w3;
			if (_ph0 > MathF.PI * 2f)
			{
				_ph0 -= MathF.PI * 2f;
			}
			if (_ph1 > MathF.PI * 2f)
			{
				_ph1 -= MathF.PI * 2f;
			}
			if (_ph2 > MathF.PI * 2f)
			{
				_ph2 -= MathF.PI * 2f;
			}
			if (_ph3 > MathF.PI * 2f)
			{
				_ph3 -= MathF.PI * 2f;
			}
			float num9 = MathF.Sin(_ph0) * _amp0 + MathF.Sin(_ph1) * _amp1 + MathF.Sin(_ph2) * _amp2 + MathF.Sin(_ph3) * _amp3;
			_amp0 *= _dec0;
			_amp1 *= _dec1;
			_amp2 *= _dec2;
			_amp3 *= _dec3;
			if (_pitchGlide != 1f)
			{
				_w0 *= _pitchGlide;
				_w1 *= _pitchGlide;
			}
			float num11;
			float freqHz;
			if (num6 < num2)
			{
				float num10 = num6 * num3;
				num11 = (flag ? MathF.Sin(num10 * (MathF.PI / 2f)) : MathF.Sqrt(num10));
				freqHz = _noiseStartHz + (_noisePeakHz - _noiseStartHz) * num10;
			}
			else
			{
				float num12 = (num6 - num2) * num4;
				num11 = MathF.Pow(MathF.Max(0f, 1f - num12), flag ? 1.65f : 3f);
				freqHz = _noiseEndHz + (_noisePeakHz - _noiseEndHz) * MathF.Pow(MathF.Max(0f, 1f - num12), 1.45f);
			}
			if (_fletchDepth > 0.01f)
			{
				float num13 = 0.5f + 0.5f * MathF.Sin((float)num * num5);
				float num14 = 1f - _fletchDepth + _fletchDepth * (num13 * num13);
				num11 *= num14;
				num9 *= num11 * 1.15f;
			}
			float num15 = _svfMain.ProcessBandpass(num7, freqHz, _noiseQ, invSr) * _noiseMix * num11;
			if (flag && !_isHarpoon)
			{
				num15 = _svfAirHp.ProcessHighpass(num15, 1300f, 0.7f, invSr);
			}
			float num16 = 0f;
			if (!flag && num < 220)
			{
				float num17 = MathF.Exp((float)(-num) * (1f / 42f));
				num16 = _svfClick.ProcessHighpass(num7, 2800f, 0.9f, invSr) * num17 * 0.78f;
			}
			float num18 = 0f;
			if (_thumpMix > 0.01f)
			{
				float num19 = (flag ? (num11 * num11) : MathF.Exp((0f - num6) * 10.5f));
				num18 = _svfThump.ProcessLowpass(num7 * 1.9f, _thumpHz, 1.1f, invSr) * _thumpMix * num19;
			}
			float num20 = 1f;
			int num21 = (flag ? 88 : 14);
			if (num < num21)
			{
				num20 = (float)num / (float)num21;
			}
			else if (num6 > 0.88f)
			{
				num20 = MathF.Max(0f, (1f - num6) * 8.333334f);
			}
			float num22 = (num9 + num15 + num16 + num18) * _gain * num20;
			buffer[i] = MathF.Tanh(num22 * 1.28f) * 0.88f;
			num++;
		}
		_sampleIndex = num;
	}
}

// The two phrases share an oscillator, so a caught breath or second syllable
// never opens a second stream. Phase and amplitude are continuous across pulls.
internal readonly struct InjuryContour
{
	public readonly float Duration, Peak, End, Attack, Voice, Air, Tract, Level;
	private readonly float _catch, _length, _second, _fall, _waver, _shiver;
	private readonly VoiceArchetype _race;
	private readonly BattleVoiceKind _kind;

	public InjuryContour(in BattleVoiceConfig cfg, float variation, float timing, float shape)
	{
		_race = cfg.Voice;
		_kind = cfg.Kind;
		// Seconds, peak and final pitch ratios, attack fraction, voicing, air,
		// second onset, length, amplitude and primary decay.
		(Duration, Peak, End, Attack, Voice, Air, _catch, _length, _second, _fall) = cfg.Kind switch
		{
			BattleVoiceKind.HeavyPain   => (0.39f, 1.48f, 0.66f, 0.112f, 0.88f, 0.78f, 0.38f, 0.45f, 0.46f, 2.6f),
			BattleVoiceKind.Knockout   => (0.47f, 1.04f, 0.42f, 0.085f, 0.72f, 1.04f, 0.40f, 0.54f, 0.26f, 3.8f),
			BattleVoiceKind.LimbCrushed => (0.58f, 1.24f, 0.64f, 0.070f, 0.96f, 0.61f, 0.31f, 0.58f, 0.64f, 3.4f),
			BattleVoiceKind.LimbLost   => (0.72f, 1.66f, 0.91f, 0.125f, 0.98f, 0.67f, 0.35f, 0.54f, 0.66f, 2.2f),
			BattleVoiceKind.Death      => (0.88f, 1.22f, 0.36f, 0.084f, 0.86f, 0.86f, 0.46f, 0.47f, 0.38f, 3.1f),
			_                          => (0.21f, 1.27f, 0.76f, 0.140f, 0.76f, 0.92f, 0.42f, 0.39f, 0.14f, 2.5f)
		};
		float articulation = cfg.Tone switch { InjuryTone.Blunt => -1f, InjuryTone.Piercing => 1f, InjuryTone.Cut => 0.44f, _ => 0f };
		Duration *= (0.82f + timing * 0.34f) * (0.92f + 0.08f * cfg.Intensity);
		Peak *= 0.91f + 0.17f * variation + articulation * 0.095f;
		Attack *= 0.75f + 0.48f * shape - articulation * 0.17f;
		Tract = 0.95f + 0.11f * shape + 0.09f * articulation + 0.065f * cfg.RaceColor;
		Duration *= 1f - 0.068f * cfg.RaceColor;
		Peak *= 1f + 0.046f * cfg.RaceColor;
		Air *= 0.81f + variation * 0.39f + 0.15f * articulation;
		_catch += (variation - 0.5f) * 0.17f;
		_length = MathF.Min(_length, 0.99f - _catch);
		_second *= 0.53f + shape * 0.82f;
		_waver = 2f * MathF.PI * (4.3f + variation * 3.6f) * Duration;
		_shiver = 2f * MathF.PI * (19f + timing * 13f) * Duration;
		// Compensate the greater energy of high fundamentals in the formant filters.
		float trim = _race switch
		{
			VoiceArchetype.HumanFemale => 0.70f,
			VoiceArchetype.Hive => 0.78f,
			VoiceArchetype.ShekMale => 1.32f,
			VoiceArchetype.ShekFemale => 0.92f,
			VoiceArchetype.Robot => 1.05f,
			_ => 1f
		};
		Level = trim * (_kind switch
		{
			BattleVoiceKind.LimbLost => 0.73f,
			BattleVoiceKind.LimbCrushed => 1.02f,
			BattleVoiceKind.HitPain => 0.85f,
			_ => 0.91f
		});
	}

	public void Shape(float t, ref float amplitude, ref float pitch, out float breath, out float opening)
	{
		float u = Math.Clamp((t - _catch) / _length, 0f, 1f);
		float second = 4f * u * (1f - u);
		second *= second;
		float primary = t < Attack ? amplitude : MathF.Pow((1f - t) / (1f - Attack), _fall);
		amplitude = MathF.Min(1.08f, primary + second * _second);
		float tremor = MathF.Sin(t * _waver);
		float fade = _kind == BattleVoiceKind.Death ? t * t : 0f;
		pitch *= 1f + 0.037f * tremor + second * (_kind == BattleVoiceKind.LimbLost ? 0.30f : 0.12f);
		opening = 1f + second * 0.15f - fade * 0.16f;
		breath = 1f;
		switch (_race)
		{
			case VoiceArchetype.Hive:
				// A rapid paired chirr, with a higher second pulse.
				float chirr = MathF.Sin(_shiver * t + 0.9f * tremor);
				amplitude *= 0.77f + 0.23f * chirr;
				pitch *= 1.07f + 0.12f * chirr + 0.11f * second;
				opening *= 1.13f;
				break;
			case VoiceArchetype.ShekMale:
			case VoiceArchetype.ShekFemale:
				amplitude *= 0.97f + 0.09f * tremor;
				opening *= 0.92f;
				pitch *= 0.94f;
				break;
			case VoiceArchetype.Robot:
				// Intermittent current through the motor as it runs down.
				float rattle = MathF.Sin(_shiver * t * (1.6f - 0.58f * t));
				amplitude *= 0.78f + 0.22f * rattle;
				pitch = (1f + 0.05f * rattle + second * 0.13f) * (1f - 0.64f * fade);
				break;
			default:
				breath = 0.85f + 0.54f * second + 2.2f * fade;
				amplitude *= 0.96f + 0.08f * tremor;
				break;
		}
	}
}

internal sealed class ProceduralBattleVoiceSynth : IRawSynthSource
{
	private readonly InjuryContour _injury;
	private readonly bool _hurt, _shek;
	private float _subPhase;
	public readonly int SampleRate;

	public readonly int TotalSamples;

	public readonly VoiceArchetype Voice;

	public readonly BattleVoiceKind Kind;

	private readonly float _invSr;

	private readonly float _invTotal;

	private readonly float _gain;

	private readonly bool _isRobot;

	private readonly bool _isHive;

	private readonly float _f0Start;

	private readonly float _f0Peak;

	private readonly float _f0End;

	private readonly float _peakFrac;

	private readonly float _voicedMix;

	private readonly float _breathMix;

	private readonly float _raspAmount;

	private readonly float _fryHz;

	private float _glottalPhase;

	private float _fryPhase;

	private float _prevGlottal;

	private readonly float _f1Start;

	private readonly float _f1End;

	private readonly float _q1;

	private readonly float _f2Start;

	private readonly float _f2End;

	private readonly float _q2;

	private readonly float _f3Start;

	private readonly float _f3End;

	private readonly float _q3;

	private readonly float _g1;

	private readonly float _g2;

	private readonly float _g3;

	private readonly float _chestGain;

	private readonly float _servoStartHz;

	private readonly float _servoEndHz;

	private float _servoPhase;

	private SvfFilter _svfF1;

	private SvfFilter _svfF2;

	private SvfFilter _svfF3;

	private SvfFilter _svfBreath;

	private SvfFilter _svfLipHp;

	private SvfFilter _svfChestLp;

	private float _pinkB0;

	private float _pinkB1;

	private float _pinkB2;

	private uint _rng;

	private int _sampleIndex;

	public float DurationSeconds => (float)TotalSamples / (float)SampleRate;

	public bool IsFinished => _sampleIndex >= TotalSamples;

	public ProceduralBattleVoiceSynth(in BattleVoiceConfig cfg, int sampleRate = 44100)
	{
		SampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)SampleRate;
		Voice = cfg.Voice;
		Kind = cfg.Kind;
		_isRobot = cfg.Voice == VoiceArchetype.Robot;
		_isHive = cfg.Voice == VoiceArchetype.Hive;
		_shek = cfg.Voice is VoiceArchetype.ShekMale or VoiceArchetype.ShekFemale;
		_hurt = cfg.Kind >= BattleVoiceKind.HitPain;
		_rng = cfg.Seed ^ 0xD1B54A35u;
		if (_rng == 0)
		{
			_rng = 2309737967u;
		}
		float intensity = cfg.Intensity;
		float characterPitch = cfg.CharacterPitch;
		float num = 1f + RandSigned() * 0.14f;
		float num2;
		float num3;
		float num4;
		float num5;
		switch (cfg.Voice)
		{
		case VoiceArchetype.HumanFemale:
			num2 = 252f;
			num3 = 1.24f;
			num4 = 0.22f;
			num5 = 0.52f;
			break;
		case VoiceArchetype.ShekMale:
			num2 = 92f;
			num3 = 0.84f;
			num4 = 0.6f;
			num5 = 0.42f;
			break;
		case VoiceArchetype.ShekFemale:
			num2 = 202f;
			num3 = 1.11f;
			num4 = 0.4f;
			num5 = 0.46f;
			break;
		case VoiceArchetype.Hive:
			num2 = 195f;
			num3 = 1.14f;
			num4 = 0.65f;
			num5 = 0.72f;
			break;
		case VoiceArchetype.Robot:
			num2 = 140f;
			num3 = 0.95f;
			num4 = 0.35f;
			num5 = 0.85f;
			break;
		default:
			num2 = 120f;
			num3 = 0.98f;
			num4 = 0.38f;
			num5 = 0.46f;
			break;
		}
		float gameSpeed = cfg.GameSpeed;
		float num6 = GameSpeedAcoustics.VoiceDurationScale(gameSpeed);
		float num7 = GameSpeedAcoustics.VoiceF0Scale(gameSpeed);
		float num8 = GameSpeedAcoustics.VoiceTractScale(gameSpeed);
		float num9 = num3 * (0.94f + (characterPitch - 0.85f) * 0.32f) * num8;
		float num10;
		float num11;
		float num12;
		float num13;
		float num14;
		float num15;
		switch ((int)(Rand() * 4f) % 4)
		{
		case 0:
			num10 = 540f;
			num11 = 1120f;
			num12 = 2480f;
			num13 = 710f;
			num14 = 1240f;
			num15 = 2620f;
			break;
		case 1:
			num10 = 740f;
			num11 = 1320f;
			num12 = 2650f;
			num13 = 560f;
			num14 = 1100f;
			num15 = 2440f;
			break;
		case 2:
			num10 = 470f;
			num11 = 1260f;
			num12 = 1920f;
			num13 = 520f;
			num14 = 1140f;
			num15 = 2250f;
			break;
		default:
			num10 = 610f;
			num11 = 1460f;
			num12 = 2580f;
			num13 = 490f;
			num14 = 1040f;
			num15 = 2380f;
			break;
		}
		float num17;
		float num18;
		float voicedMix;
		float num19;
		float num16;
		switch (cfg.Kind)
		{
		case BattleVoiceKind.ParryStrain:
			num16 = 0.14f + Rand() * 0.08f;
			num17 = 1.12f;
			num18 = 0.82f;
			voicedMix = 0.58f;
			num19 = 0.85f;
			_peakFrac = 0.24f + Rand() * 0.08f;
			break;
		case >= BattleVoiceKind.HitPain:
			_injury = new InjuryContour(cfg, Rand(), Rand(), Rand());
			num16 = _injury.Duration;
			num17 = _injury.Peak;
			num18 = _injury.End;
			voicedMix = _injury.Voice;
			num19 = _injury.Air;
			_peakFrac = _injury.Attack;
			num9 *= _injury.Tract;
			break;
		case BattleVoiceKind.BattleShout:
			num16 = 0.28f + Rand() * 0.16f;
			num17 = 1.24f + Rand() * 0.12f;
			num18 = 0.78f;
			voicedMix = 0.92f;
			num19 = 0.62f;
			_peakFrac = 0.28f + Rand() * 0.1f;
			num10 *= 1.12f;
			num13 *= 1.14f;
			break;
		default:
			num16 = 0.15f + Rand() * 0.11f;
			num17 = 1.14f + Rand() * 0.1f;
			num18 = 0.76f;
			voicedMix = 0.68f;
			num19 = 0.78f;
			_peakFrac = 0.22f + Rand() * 0.1f;
			break;
		}
		if (_isRobot)
		{
			num16 = Math.Clamp(num16 * 0.85f * num6, 0.065f, _hurt ? 1.1f : 0.65f);
			float num20 = GameSpeedAcoustics.SwingPitchScale(gameSpeed);
			_servoStartHz = (_hurt ? 395f * num17 : 310f) * characterPitch * num * num20;
			_servoEndHz = _servoStartHz * (_hurt ? num18 * 0.72f : 1.32f);
		}
		else
		{
			num16 *= num6;
			_servoStartHz = 0f;
			_servoEndHz = 0f;
		}
		TotalSamples = Math.Max(64, (int)MathF.Round(Math.Clamp(num16, 0.065f, 1.1f) * (float)SampleRate));
		_invTotal = 1f / (float)TotalSamples;
		float num21 = Math.Clamp(num2 * characterPitch * num * num7 * (0.94f + intensity * 0.08f), 50f, 440f);
		_f0Start = num21 * (0.92f + Rand() * 0.12f);
		_f0Peak = Math.Clamp(num21 * num17, 55f, 520f);
		_f0End = Math.Clamp(num21 * num18, 44f, 390f);
		_voicedMix = voicedMix;
		_breathMix = num5 * num19 * (0.8f + Rand() * 0.42f);
		_raspAmount = Math.Clamp(num4 * (0.75f + intensity * 0.3f), 0.1f, 0.95f);
		_fryHz = (24f + Rand() * 22f) * ((cfg.Voice == VoiceArchetype.ShekMale) ? 0.85f : 1f);
		float num22 = 1f + RandSigned() * 0.07f;
		_f1Start = Math.Clamp(num10 * num9 * num22, 260f, 1250f);
		_f1End = Math.Clamp(num13 * num9 * num22, 260f, 1250f);
		_f2Start = Math.Clamp(num11 * num9 * num22, 700f, 2550f);
		_f2End = Math.Clamp(num14 * num9 * num22, 700f, 2550f);
		_f3Start = Math.Clamp(num12 * num9 * num22, 1650f, 3900f);
		_f3End = Math.Clamp(num15 * num9 * num22, 1650f, 3900f);
		_q1 = 4.2f + Rand() * 1.4f;
		_q2 = 5.4f + Rand() * 1.8f;
		_q3 = 6.2f + Rand() * 2f;
		bool flag = cfg.Voice == VoiceArchetype.HumanFemale || cfg.Voice == VoiceArchetype.ShekFemale;
		bool flag2 = cfg.Voice == VoiceArchetype.ShekMale;
		_g1 = (flag ? 1.05f : 1.18f);
		_g2 = (flag ? 0.86f : 0.65f);
		_g3 = (flag ? 0.48f : 0.3f);
		_chestGain = (flag ? 0.14f : (flag2 ? 0.52f : 0.38f));
		_gain = cfg.Gain * Math.Clamp(0.72f + intensity * 0.25f, 0.55f, 1.35f) * (_hurt ? _injury.Level : 1f);
		float Rand()
		{
			uint rng = _rng;
			rng ^= rng << 13;
			rng ^= rng >> 17;
			return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
		}
		float RandSigned()
		{
			return Rand() * 2f - 1f;
		}
	}

	private float NextWhite()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
	}

	private float NextPink()
	{
		float num = NextWhite();
		_pinkB0 = 0.99765f * _pinkB0 + num * 0.099046f;
		_pinkB1 = 0.963f * _pinkB1 + num * 0.2965164f;
		_pinkB2 = 0.57f * _pinkB2 + num * 1.0526913f;
		return (_pinkB0 + _pinkB1 + _pinkB2 + num * 0.1848f) * 0.24f;
	}

	public void Render(Span<float> buffer)
	{
		int num = _sampleIndex;
		int totalSamples = TotalSamples;
		if (num >= totalSamples)
		{
			buffer.Clear();
			return;
		}
		float invSr = _invSr;
		float invTotal = _invTotal;
		float peakFrac = _peakFrac;
		float num2 = 1f / MathF.Max(0.05f, peakFrac);
		float num3 = 1f / MathF.Max(0.05f, 1f - peakFrac);
		float num4 = MathF.PI * 2f * invSr;
		float num5 = _fryHz * num4;
		for (int i = 0; i < buffer.Length; i++)
		{
			if (num >= totalSamples)
			{
				buffer[i] = 0f;
				continue;
			}
			float num6 = (float)num * invTotal;
			float num7 = NextWhite();
			float num8 = NextPink();
			float num10;
			float num11;
			if (num6 < peakFrac)
			{
				float num9 = num6 * num2;
				num10 = MathF.Sin(num9 * (MathF.PI / 2f));
				num11 = _f0Start + (_f0Peak - _f0Start) * num9;
			}
			else
			{
				float num12 = (num6 - peakFrac) * num3;
				num10 = _hurt ? 0f : MathF.Pow(MathF.Max(0f, 1f - num12), 1.45f);
				num11 = _f0Peak + (_f0End - _f0Peak) * MathF.Pow(num12, 0.85f);
			}
			float breath = 1f, opening = 1f;
			if (_hurt) _injury.Shape(num6, ref num10, ref num11, out breath, out opening);
			float num13 = 1f;
			if (num < 140)
			{
				num13 = (float)num * (1f / 140f);
			}
			else if (num6 > 0.86f)
			{
				num13 = MathF.Max(0f, (1f - num6) * 7.142857f);
			}
			float num18;
			if (_isRobot)
			{
				float num14 = _servoStartHz + (_servoEndHz - _servoStartHz) * num6;
				if (_hurt) num14 *= num11;
				_servoPhase += num14 * num4;
				if (_servoPhase > MathF.PI * 2f)
				{
					_servoPhase -= MathF.PI * 2f;
				}
				float num15 = (MathF.Sin(_servoPhase) * 0.55f + MathF.Sin(_servoPhase * 2.02f) * 0.25f) * 0.42f;
				float num16 = _svfBreath.ProcessBandpass(num7 * 0.8f + num8 * 0.4f, 1800f + (1f - num6) * 1600f, 2.2f, invSr) * 0.85f;
				float num17 = ((num < 450) ? (_svfChestLp.ProcessLowpass(num8 * 2f, 260f, 1.4f, invSr) * MathF.Exp((float)(-num) * 0.011f) * 0.8f) : 0f);
				num18 = (num15 + num16 + num17) * num10;
			}
			else
			{
				float num19 = 1f + num7 * 0.012f;
				_glottalPhase += num11 * num19 * invSr;
				if (_glottalPhase >= 1f)
				{
					_glottalPhase -= 1f;
				}
				float glottalPhase = _glottalPhase;
				float num21;
				if (glottalPhase < 0.42f)
				{
					float num20 = glottalPhase * 2.3809524f;
					num21 = 0.5f * (1f - MathF.Cos(MathF.PI * num20));
				}
				else if (glottalPhase < 0.62f)
				{
					float num22 = (glottalPhase - 0.42f) * 5f;
					num21 = MathF.Cos(MathF.PI / 2f * num22);
				}
				else
				{
					num21 = 0f;
				}
				float num23 = (num21 - _prevGlottal) * 5.2f;
				_prevGlottal = num21;
				_fryPhase += num5;
				if (_fryPhase > MathF.PI * 2f)
				{
					_fryPhase -= MathF.PI * 2f;
				}
				float num24 = 1f - _raspAmount * 0.42f * (0.5f + 0.5f * MathF.Sin(_fryPhase + num8 * 1.4f));
				float num25 = MathF.Min(1.25f, num10 * 0.85f + MathF.Exp((0f - num6) * 10f) * 0.55f);
				float num26 = (num8 * 0.9f + num7 * 0.45f) * _breathMix * num25 * breath;
				float num27 = 0f;
				if (_isHive)
				{
					float input = ((MathF.Sin(_fryPhase * 2.3f) > 0.72f) ? (num7 * 0.45f) : 0f);
					num27 = _svfBreath.ProcessBandpass(input, 2900f * opening, 3.2f, invSr) * (_hurt ? num10 : 1f);
				}
				float input2 = num23 * _voicedMix * num24 * num10 + num26;
				if (_hurt && _shek)
				{
					// Subharmonic throat resonance under the Shek growl.
					_subPhase += MathF.PI * num11 * invSr;
					if (_subPhase > 2f * MathF.PI) _subPhase -= 2f * MathF.PI;
					float growl = MathF.Sin(_subPhase) * num10 * 0.28f;
					input2 += growl * (1f + num23);
				}
				float num28 = (_f1Start + (_f1End - _f1Start) * num6) * opening;
				float freqHz = _f2Start + (_f2End - _f2Start) * num6;
				float freqHz2 = _f3Start + (_f3End - _f3Start) * num6;
				float num29 = _svfF1.ProcessBandpass(input2, num28, _q1, invSr) * _g1;
				float num30 = _svfF2.ProcessBandpass(input2, freqHz, _q2, invSr) * _g2;
				float num31 = _svfF3.ProcessBandpass(input2, freqHz2, _q3, invSr) * _g3;
				float num32 = _svfChestLp.ProcessLowpass(input2, MathF.Min(340f, num28 * 0.58f), 0.85f, invSr) * _chestGain;
				num18 = _svfLipHp.ProcessHighpass(num29 + num30 + num31 + num32 + num27, 95f, 0.7f, invSr) * 1.35f;
			}
			float num33 = num18 * _gain * num13;
			buffer[i] = MathF.Tanh(num33 * 1.3f) * 0.86f;
			num++;
		}
		_sampleIndex = num;
	}
}

internal sealed class ProceduralCreatureCombatSynth : IRawSynthSource
{
	public readonly int SampleRate;

	public readonly int TotalSamples;

	public readonly CreatureAudioClass Creature;

	public readonly CreatureActionKind Action;

	private readonly float _invSr;

	private readonly float _invTotal;

	private readonly float _gain;

	private readonly int _impCount;

	private readonly int _imp0;

	private readonly int _imp1;

	private readonly int _imp2;

	private readonly int _imp3;

	private readonly int _imp4;

	private readonly float _impAmp0;

	private readonly float _impAmp1;

	private readonly float _impAmp2;

	private readonly float _impAmp3;

	private readonly float _impAmp4;

	private readonly float _impDecaySamples;

	private readonly float _m0Hz;

	private readonly float _m0Q;

	private readonly float _m0Gain;

	private readonly float _m1Hz;

	private readonly float _m1Q;

	private readonly float _m1Gain;

	private readonly float _m2Hz;

	private readonly float _m2Q;

	private readonly float _m2Gain;

	private readonly float _bodyHz;

	private readonly float _bodyMix;

	private readonly float _hissStartHz;

	private readonly float _hissEndHz;

	private readonly float _hissQ;

	private readonly float _hissMix;

	private readonly float _servoHz;

	private readonly float _servoMix;

	private float _servoPhase;

	private SvfFilter _svfM0;

	private SvfFilter _svfM1;

	private SvfFilter _svfM2;

	private SvfFilter _svfBody;

	private SvfFilter _svfHiss;

	private uint _rng;

	private int _sampleIndex;

	public float DurationSeconds => (float)TotalSamples / (float)SampleRate;

	public bool IsFinished => _sampleIndex >= TotalSamples;

	public ProceduralCreatureCombatSynth(in CreatureSynthConfig cfg, int sampleRate = 44100)
	{
		SampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)SampleRate;
		Creature = cfg.Creature;
		Action = cfg.Action;
		_rng = cfg.Seed ^ 0x55AA9911;
		if (_rng == 0)
		{
			_rng = 826366247u;
		}
		float gameSpeed = cfg.GameSpeed;
		float gsDur = GameSpeedAcoustics.ClashDurationScale(gameSpeed);
		float num = GameSpeedAcoustics.ClashPitchScale(gameSpeed);
		float num2 = (1f + RandSigned() * 0.16f) * num;
		bool flag = cfg.Action == CreatureActionKind.Impact;
		_servoHz = 0f;
		_servoMix = 0f;
		_hissStartHz = 1800f;
		_hissEndHz = 900f;
		_hissQ = 1.8f;
		_hissMix = 0f;
		_bodyHz = 140f;
		_bodyMix = 0f;
		float value;
		switch (cfg.Creature)
		{
		case CreatureAudioClass.Bonedog:
			value = (flag ? 0.21f : 0.18f) * (0.88f + Rand() * 0.24f) * gsDur;
			_impCount = (flag ? 4 : 2);
			_imp0 = 0;
			_imp1 = Ms(flag ? (7f + Rand() * 6f) : (16f + Rand() * 14f));
			_imp2 = Ms(18f + Rand() * 12f);
			_imp3 = Ms(34f + Rand() * 16f);
			_imp4 = 0;
			_impAmp0 = 1f;
			_impAmp1 = (flag ? 0.72f : 0.88f);
			_impAmp2 = 0.55f;
			_impAmp3 = 0.38f;
			_impAmp4 = 0f;
			_impDecaySamples = MathF.Max(12f, (float)SampleRate * 0.0022f * gsDur);
			_m0Hz = Math.Clamp((920f + Rand() * 260f) * num2, 450f, 3200f);
			_m0Q = 5.5f;
			_m0Gain = 0.85f;
			_m1Hz = Math.Clamp((2350f + Rand() * 550f) * num2, 1100f, 5800f);
			_m1Q = 7.2f;
			_m1Gain = 1.15f;
			_m2Hz = Math.Clamp((4550f + Rand() * 850f) * num2, 2200f, 8800f);
			_m2Q = 6f;
			_m2Gain = 0.78f;
			_bodyHz = Math.Clamp(165f * num2, 80f, 340f);
			_bodyMix = (flag ? 0.58f : 0.28f);
			_hissStartHz = 1450f * num2;
			_hissEndHz = 780f * num2;
			_hissQ = 2.6f;
			_hissMix = (flag ? 0.22f : 0.42f);
			break;
		case CreatureAudioClass.BeakThing:
			value = (flag ? 0.26f : 0.24f) * (0.88f + Rand() * 0.24f) * gsDur;
			_impCount = (flag ? 3 : 2);
			_imp0 = ((!flag) ? Ms(42f + Rand() * 18f) : 0);
			_imp1 = _imp0 + Ms(11f + Rand() * 8f);
			_imp2 = _imp0 + Ms(26f + Rand() * 14f);
			_imp3 = 0;
			_imp4 = 0;
			_impAmp0 = 1.15f;
			_impAmp1 = 0.65f;
			_impAmp2 = 0.4f;
			_impAmp3 = 0f;
			_impAmp4 = 0f;
			_impDecaySamples = MathF.Max(16f, (float)SampleRate * 0.0038f * gsDur);
			_m0Hz = Math.Clamp((410f + Rand() * 120f) * num2, 220f, 1200f);
			_m0Q = 6.8f;
			_m0Gain = 1.3f;
			_m1Hz = Math.Clamp((1040f + Rand() * 240f) * num2, 550f, 2600f);
			_m1Q = 8.4f;
			_m1Gain = 1.1f;
			_m2Hz = Math.Clamp((2380f + Rand() * 480f) * num2, 1200f, 5200f);
			_m2Q = 6.2f;
			_m2Gain = 0.68f;
			_bodyHz = Math.Clamp(120f * num2, 65f, 240f);
			_bodyMix = (flag ? 0.92f : 0.55f);
			_hissStartHz = 680f * num2;
			_hissEndHz = 320f * num2;
			_hissQ = 1.6f;
			_hissMix = (flag ? 0.18f : 0.52f);
			break;
		case CreatureAudioClass.HornedBeast:
			value = (flag ? 0.28f : 0.25f) * (0.88f + Rand() * 0.24f) * gsDur;
			_impCount = ((!flag) ? 1 : 2);
			_imp0 = ((!flag) ? Ms(25f) : 0);
			_imp1 = Ms(16f + Rand() * 10f);
			_imp2 = 0;
			_imp3 = 0;
			_imp4 = 0;
			_impAmp0 = 1.1f;
			_impAmp1 = 0.58f;
			_impAmp2 = 0f;
			_impAmp3 = 0f;
			_impAmp4 = 0f;
			_impDecaySamples = MathF.Max(20f, (float)SampleRate * 0.0052f * gsDur);
			_m0Hz = Math.Clamp((275f + Rand() * 85f) * num2, 140f, 820f);
			_m0Q = 5.2f;
			_m0Gain = 1.35f;
			_m1Hz = Math.Clamp((690f + Rand() * 180f) * num2, 360f, 1800f);
			_m1Q = 6.5f;
			_m1Gain = 0.95f;
			_m2Hz = Math.Clamp((1540f + Rand() * 340f) * num2, 780f, 3600f);
			_m2Q = 5f;
			_m2Gain = 0.52f;
			_bodyHz = Math.Clamp(92f * num2, 50f, 200f);
			_bodyMix = (flag ? 1.25f : 0.72f);
			_hissStartHz = 520f * num2;
			_hissEndHz = 240f * num2;
			_hissQ = 1.5f;
			_hissMix = (flag ? 0.15f : 0.48f);
			break;
		case CreatureAudioClass.SkinSpider:
			value = (flag ? 0.22f : 0.23f) * (0.86f + Rand() * 0.28f) * gsDur;
			_impCount = 5;
			_imp0 = 0;
			_imp1 = Ms(10f + Rand() * 8f);
			_imp2 = _imp1 + Ms(11f + Rand() * 9f);
			_imp3 = _imp2 + Ms(13f + Rand() * 10f);
			_imp4 = _imp3 + Ms(15f + Rand() * 12f);
			_impAmp0 = 0.95f;
			_impAmp1 = 0.82f;
			_impAmp2 = 1.05f;
			_impAmp3 = 0.72f;
			_impAmp4 = 0.55f;
			_impDecaySamples = MathF.Max(8f, (float)SampleRate * 0.0014f * gsDur);
			_m0Hz = Math.Clamp((1950f + Rand() * 480f) * num2, 1000f, 4800f);
			_m0Q = 8.5f;
			_m0Gain = 0.95f;
			_m1Hz = Math.Clamp((3850f + Rand() * 850f) * num2, 2000f, 8200f);
			_m1Q = 9.5f;
			_m1Gain = 1.2f;
			_m2Hz = Math.Clamp((6200f + Rand() * 1100f) * num2, 3200f, 11000f);
			_m2Q = 7f;
			_m2Gain = 0.85f;
			_bodyHz = Math.Clamp(220f * num2, 120f, 420f);
			_bodyMix = (flag ? 0.42f : 0.12f);
			_hissStartHz = 4600f * num2;
			_hissEndHz = 2800f * num2;
			_hissQ = 3.8f;
			_hissMix = 0.46f;
			break;
		case CreatureAudioClass.IronSpider:
			value = (flag ? 0.3f : 0.27f) * (0.88f + Rand() * 0.24f) * gsDur;
			_impCount = 3;
			_imp0 = 0;
			_imp1 = Ms(22f + Rand() * 14f);
			_imp2 = _imp1 + Ms(18f + Rand() * 12f);
			_imp3 = 0;
			_imp4 = 0;
			_impAmp0 = 0.85f;
			_impAmp1 = 1.15f;
			_impAmp2 = 0.7f;
			_impAmp3 = 0f;
			_impAmp4 = 0f;
			_impDecaySamples = MathF.Max(14f, (float)SampleRate * 0.0032f * gsDur);
			_m0Hz = Math.Clamp((620f + Rand() * 190f) * num2, 320f, 1800f);
			_m0Q = 10.5f;
			_m0Gain = 1.05f;
			_m1Hz = Math.Clamp((1680f + Rand() * 420f) * num2, 850f, 4200f);
			_m1Q = 12f;
			_m1Gain = 1.15f;
			_m2Hz = Math.Clamp((3420f + Rand() * 680f) * num2, 1700f, 7600f);
			_m2Q = 9f;
			_m2Gain = 0.72f;
			_bodyHz = Math.Clamp(105f * num2, 55f, 220f);
			_bodyMix = 0.95f;
			_hissStartHz = 3400f * num2;
			_hissEndHz = 1400f * num2;
			_hissQ = 2.4f;
			_hissMix = 0.72f;
			_servoHz = Math.Clamp((185f + Rand() * 65f) * num2, 95f, 420f);
			_servoMix = 0.36f;
			break;
		default:
			value = (flag ? 0.27f : 0.24f) * (0.88f + Rand() * 0.24f) * gsDur;
			_impCount = ((!flag) ? 1 : 2);
			_imp0 = 0;
			_imp1 = Ms(14f + Rand() * 10f);
			_imp2 = 0;
			_imp3 = 0;
			_imp4 = 0;
			_impAmp0 = 1.15f;
			_impAmp1 = 0.65f;
			_impAmp2 = 0f;
			_impAmp3 = 0f;
			_impAmp4 = 0f;
			_impDecaySamples = MathF.Max(22f, (float)SampleRate * 0.006f * gsDur);
			_m0Hz = Math.Clamp((210f + Rand() * 70f) * num2, 110f, 620f);
			_m0Q = 3.8f;
			_m0Gain = 1.25f;
			_m1Hz = Math.Clamp((560f + Rand() * 140f) * num2, 280f, 1400f);
			_m1Q = 4.6f;
			_m1Gain = 0.82f;
			_m2Hz = Math.Clamp((1250f + Rand() * 280f) * num2, 620f, 3000f);
			_m2Q = 4.2f;
			_m2Gain = 0.45f;
			_bodyHz = Math.Clamp(85f * num2, 48f, 180f);
			_bodyMix = 1.35f;
			_hissStartHz = 440f * num2;
			_hissEndHz = 210f * num2;
			_hissQ = 1.4f;
			_hissMix = 0.44f;
			break;
		}
		TotalSamples = Math.Max(64, (int)MathF.Round(Math.Clamp(value, 0.06f, 1.25f) * (float)SampleRate));
		_invTotal = 1f / (float)TotalSamples;
		_gain = cfg.Gain * Math.Clamp(0.75f + cfg.Intensity * 0.28f, 0.6f, 1.55f);
		int Ms(float ms)
		{
			return Math.Max(0, (int)(ms * 0.001f * (float)SampleRate * gsDur));
		}
		float Rand()
		{
			uint rng = _rng;
			rng ^= rng << 13;
			rng ^= rng >> 17;
			return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
		}
		float RandSigned()
		{
			return Rand() * 2f - 1f;
		}
	}

	private float NextWhite()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
	}

	public void Render(Span<float> buffer)
	{
		int num = _sampleIndex;
		int totalSamples = TotalSamples;
		if (num >= totalSamples)
		{
			buffer.Clear();
			return;
		}
		float invSr = _invSr;
		float invTotal = _invTotal;
		float num2 = 1f / _impDecaySamples;
		float num3 = MathF.PI * 2f * _servoHz * invSr;
		for (int i = 0; i < buffer.Length; i++)
		{
			if (num >= totalSamples)
			{
				buffer[i] = 0f;
				continue;
			}
			float num4 = (float)num * invTotal;
			float num5 = NextWhite();
			float num6 = 0f;
			if (num >= _imp0)
			{
				int num7 = num - _imp0;
				if ((float)num7 < _impDecaySamples * 6f)
				{
					num6 += _impAmp0 * MathF.Exp((float)(-num7) * num2);
				}
			}
			if (_impCount >= 2 && num >= _imp1)
			{
				int num8 = num - _imp1;
				if ((float)num8 < _impDecaySamples * 6f)
				{
					num6 += _impAmp1 * MathF.Exp((float)(-num8) * num2);
				}
			}
			if (_impCount >= 3 && num >= _imp2)
			{
				int num9 = num - _imp2;
				if ((float)num9 < _impDecaySamples * 6f)
				{
					num6 += _impAmp2 * MathF.Exp((float)(-num9) * num2);
				}
			}
			if (_impCount >= 4 && num >= _imp3)
			{
				int num10 = num - _imp3;
				if ((float)num10 < _impDecaySamples * 6f)
				{
					num6 += _impAmp3 * MathF.Exp((float)(-num10) * num2);
				}
			}
			if (_impCount >= 5 && num >= _imp4)
			{
				int num11 = num - _imp4;
				if ((float)num11 < _impDecaySamples * 6f)
				{
					num6 += _impAmp4 * MathF.Exp((float)(-num11) * num2);
				}
			}
			float input = num5 * num6 * 2.2f;
			float num12 = _svfM0.ProcessBandpass(input, _m0Hz, _m0Q, invSr) * _m0Gain;
			float num13 = _svfM1.ProcessBandpass(input, _m1Hz, _m1Q, invSr) * _m1Gain;
			float num14 = _svfM2.ProcessBandpass(input, _m2Hz, _m2Q, invSr) * _m2Gain;
			float num15 = 0f;
			if (_bodyMix > 0.01f)
			{
				float num16 = MathF.Exp((0f - num4) * 8.5f);
				num15 = _svfBody.ProcessLowpass(num5 * (0.6f + num6 * 1.4f), _bodyHz, 1f, invSr) * _bodyMix * num16;
			}
			float num17 = 0f;
			if (_hissMix > 0.01f)
			{
				float y = MathF.Sin(MathF.Min(1f, num4 * 1.8f) * MathF.PI) * (1f - num4 * 0.55f);
				float freqHz = _hissStartHz + (_hissEndHz - _hissStartHz) * num4;
				num17 = _svfHiss.ProcessBandpass(num5, freqHz, _hissQ, invSr) * _hissMix * MathF.Max(0f, y);
			}
			float num18 = 0f;
			if (_servoMix > 0.01f)
			{
				_servoPhase += num3 * (0.85f + 0.35f * (1f - num4));
				if (_servoPhase > MathF.PI * 2f)
				{
					_servoPhase -= MathF.PI * 2f;
				}
				float num19 = MathF.Exp((0f - num4) * 3.8f);
				num18 = (MathF.Sin(_servoPhase) * 0.65f + MathF.Sin(_servoPhase * 2.5f) * 0.35f) * _servoMix * num19;
			}
			float num20 = 1f;
			if (num < 14)
			{
				num20 = (float)num * (1f / 14f);
			}
			else if (num4 > 0.86f)
			{
				num20 = MathF.Max(0f, (1f - num4) * 7.142857f);
			}
			float num21 = (num12 + num13 + num14 + num15 + num17 + num18) * _gain * num20;
			buffer[i] = MathF.Tanh(num21 * 1.28f) * 0.88f;
			num++;
		}
		_sampleIndex = num;
	}
}

internal sealed class ProceduralMeleeHitSynth : IRawSynthSource
{
	public readonly int SampleRate;

	public readonly int TotalSamples;

	public readonly int Variant;

	private readonly float _invSr;

	private readonly float _invTotal;

	private readonly float _gain;

	private readonly bool _isCut;

	private readonly float _thudHz;

	private readonly float _subDropStartHz;

	private readonly float _subDropEndHz;

	private readonly float _subDropMix;

	private readonly float _sliceStartHz;

	private readonly float _sliceEndHz;

	private readonly float _sliceQ;

	private readonly float _sliceMix;

	private readonly float _armorMix;

	private readonly float _slapMix;

	private readonly float _m0W;

	private readonly float _m1W;

	private readonly float _m2W;

	private readonly float _mDecay;

	private float _subPhase;

	private float _m0P;

	private float _m1P;

	private float _m2P;

	private float _mEnv;

	private float _pinkB0;

	private float _pinkB1;

	private float _pinkB2;

	private SvfFilter _svfThud;

	private SvfFilter _svfSlice;

	private SvfFilter _svfSlap;

	private uint _rng;

	private int _sampleIndex;

	public float DurationSeconds => (float)TotalSamples / (float)SampleRate;

	public bool IsFinished => _sampleIndex >= TotalSamples;

	public ProceduralMeleeHitSynth(in MeleeHitSynthConfig cfg, int sampleRate = 44100)
	{
		SampleRate = Math.Clamp(sampleRate, 16000, 96000);
		_invSr = 1f / (float)SampleRate;
		_isCut = cfg.IsCut;
		_rng = cfg.Seed ^ 0x1B873593u;
		if (_rng == 0)
		{
			_rng = 1433901499u;
		}
		Variant = ((cfg.Variant >= 0) ? (cfg.Variant % 4) : (cfg.IsCut ? ((int)(cfg.Seed % 4u)) : 2));
		float gameSpeed = cfg.GameSpeed;
		float num = GameSpeedAcoustics.ClashDurationScale(gameSpeed);
		float num2 = GameSpeedAcoustics.ClashPitchScale(gameSpeed);
		float num3 = (0.88f + Rand() * 0.24f) * num2;
		float baseDur = Variant switch
		{
			1 => 0.155f,
			2 => 0.175f,
			3 => 0.115f,
			_ => 0.130f,
		};
		TotalSamples = Math.Max(64, (int)MathF.Round(Math.Clamp((baseDur + Rand() * 0.035f) * num, 0.05f, 0.85f) * (float)SampleRate));
		_invTotal = 1f / (float)TotalSamples;
		float twoPiInvSr = MathF.PI * 2f * _invSr;

		switch (Variant)
		{
		case 1: // ArmorClangCut: steel lamellar armor bite + crisp thud drop
			_thudHz = Math.Clamp(135f * num3, 55f, 250f);
			_subDropStartHz = Math.Clamp(125f * num3, 60f, 210f);
			_subDropEndHz = Math.Clamp(52f * num3, 30f, 95f);
			_subDropMix = 0.72f;
			_sliceStartHz = Math.Clamp(2600f * num3, 700f, 5200f);
			_sliceEndHz = Math.Clamp(_sliceStartHz * 0.42f, 280f, 2200f);
			_sliceQ = 3.2f;
			_sliceMix = 0.75f;
			_armorMix = 0.62f;
			break;
		case 2: // HeavyBluntCrush: deep chest punch + warm low crunch
			_thudHz = Math.Clamp(95f * num3, 48f, 210f);
			_subDropStartHz = Math.Clamp(105f * num3, 52f, 185f);
			_subDropEndHz = Math.Clamp(38f * num3, 24f, 75f);
			_subDropMix = 0.96f;
			_sliceStartHz = Math.Clamp(920f * num3, 320f, 2400f);
			_sliceEndHz = Math.Clamp(_sliceStartHz * 0.36f, 160f, 1100f);
			_sliceQ = 1.6f;
			_sliceMix = 0.52f;
			_armorMix = 0.12f;
			break;
		case 3: // GrazeRip: angled armored graze + short resonance
			_thudHz = Math.Clamp(145f * num3, 60f, 260f);
			_subDropStartHz = Math.Clamp(140f * num3, 65f, 225f);
			_subDropEndHz = Math.Clamp(56f * num3, 32f, 100f);
			_subDropMix = 0.60f;
			_sliceStartHz = Math.Clamp(3200f * num3, 850f, 5800f);
			_sliceEndHz = Math.Clamp(_sliceStartHz * 0.35f, 300f, 2400f);
			_sliceQ = 4.0f;
			_sliceMix = 0.85f;
			_armorMix = 0.32f;
			break;
		default: // 0: CrispSlice
			_thudHz = Math.Clamp(142f * num3, 55f, 260f);
			_subDropStartHz = Math.Clamp(135f * num3, 60f, 220f);
			_subDropEndHz = Math.Clamp(46f * num3, 28f, 90f);
			_subDropMix = 0.82f;
			_sliceStartHz = Math.Clamp(2950f * num3, 800f, 5600f);
			_sliceEndHz = Math.Clamp(_sliceStartHz * 0.38f, 280f, 2200f);
			_sliceQ = 3.4f;
			_sliceMix = 0.82f;
			_armorMix = 0.08f;
			break;
		}

		_m0W = Math.Clamp((440f + Rand() * 80f) * num3, 200f, 1400f) * twoPiInvSr;
		_m1W = Math.Clamp((910f + Rand() * 180f) * num3, 380f, 2600f) * twoPiInvSr;
		_m2W = Math.Clamp((1640f + Rand() * 320f) * num3, 680f, 4400f) * twoPiInvSr;
		_mDecay = MathF.Exp(-1f / MathF.Max(1f, 0.045f * num * (float)SampleRate));
		AudioGenreProfile gp = AudioGenreProfile.For(cfg.Genre);
		_subDropMix *= gp.HitSubScale;
		_sliceMix *= gp.HitSliceScale;
		_armorMix *= gp.HitArmorScale;
		_slapMix = gp.HitSlapMix;
		_mEnv = _armorMix;
		_gain = cfg.Gain * Math.Clamp(0.68f + cfg.Power * 0.28f, 0.55f, 1.45f);
		float Rand()
		{
			uint rng = _rng;
			rng ^= rng << 13;
			rng ^= rng >> 17;
			return (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 5.9604645E-08f;
		}
	}

	private float NextPink()
	{
		uint rng = _rng;
		rng ^= rng << 13;
		rng ^= rng >> 17;
		float w = (float)((_rng = rng ^ (rng << 5)) & 0xFFFFFF) * 1.1920929E-07f - 1f;
		_pinkB0 = 0.99765f * _pinkB0 + w * 0.099046f;
		_pinkB1 = 0.963f * _pinkB1 + w * 0.2965164f;
		_pinkB2 = 0.57f * _pinkB2 + w * 1.0526913f;
		return (_pinkB0 + _pinkB1 + _pinkB2 + w * 0.1848f) * 0.28f;
	}

	public void Render(Span<float> buffer)
	{
		int num = _sampleIndex;
		int totalSamples = TotalSamples;
		if (num >= totalSamples)
		{
			buffer.Clear();
			return;
		}
		float invSr = _invSr;
		float invTotal = _invTotal;
		float twoPiInvSr = MathF.PI * 2f * invSr;
		for (int i = 0; i < buffer.Length; i++)
		{
			if (num >= totalSamples)
			{
				buffer[i] = 0f;
				continue;
			}
			float frac = (float)num * invTotal;
			float pink = NextPink();

			float subEnv = MathF.Exp((0f - frac) * 9.5f);
			float subHz = _subDropEndHz + (_subDropStartHz - _subDropEndHz) * MathF.Exp((0f - frac) * 14f);
			_subPhase += subHz * twoPiInvSr;
			if (_subPhase > MathF.PI * 2f) _subPhase -= MathF.PI * 2f;
			float subSine = MathF.Sin(_subPhase) * subEnv * _subDropMix;

			float thudNoise = _svfThud.ProcessLowpass(pink * 1.85f, _thudHz, 1.1f, invSr) * MathF.Exp((0f - frac) * 8.5f) * 0.72f;

			float sliceEnv = MathF.Sin(MathF.Min(1f, frac * 2.4f) * MathF.PI * 0.5f) * MathF.Exp((0f - frac) * 7.2f);
			float sliceHz = _sliceStartHz + (_sliceEndHz - _sliceStartHz) * frac;
			float sliceBand = _svfSlice.ProcessBandpass(pink * 1.45f, sliceHz, _sliceQ, invSr) * sliceEnv * _sliceMix;

			float armorRing = 0f;
			if (_mEnv > 0.004f)
			{
				_m0P += _m0W; _m1P += _m1W; _m2P += _m2W;
				if (_m0P > MathF.PI * 2f) _m0P -= MathF.PI * 2f;
				if (_m1P > MathF.PI * 2f) _m1P -= MathF.PI * 2f;
				if (_m2P > MathF.PI * 2f) _m2P -= MathF.PI * 2f;
				armorRing = (MathF.Sin(_m0P) * 0.50f + MathF.Sin(_m1P) * 0.34f + MathF.Sin(_m2P) * 0.16f) * _mEnv * 0.42f;
				_mEnv *= _mDecay;
			}

			float slapBand = 0f;
			if (_slapMix > 0.02f && frac < 0.35f)
			{
				// Classic 80s kung-fu leather/bamboo punch slap (1.45 kHz tight burst over initial 35 ms)
				float slapEnv = MathF.Exp((0f - frac) * 28f);
				slapBand = _svfSlap.ProcessBandpass(pink * 2.1f, 1480f, 2.2f, invSr) * slapEnv * _slapMix;
			}

			float fade = 1f;
			if (num < 14) fade = (float)num * (1f / 14f);
			else if (frac > 0.84f) fade = MathF.Max(0f, (1f - frac) * 6.25f);

			float sum = (subSine + thudNoise + sliceBand + armorRing + slapBand) * _gain * fade;
			buffer[i] = MathF.Tanh(sum * 0.96f) * 0.88f;
			num++;
		}
		_sampleIndex = num;
	}
}

internal static class TownHammerFilter
{
	public static uint WwiseId(string name)
	{
		uint num = 2166136261u;
		if (name == null)
		{
			return num;
		}
		for (int i = 0; i < name.Length; i++)
		{
			num *= 16777619u;
			num ^= (byte)char.ToLowerInvariant(name[i]);
		}
		return num;
	}

	public static readonly uint EvBuildLoopStart = WwiseId("Character_Build_Loop_Start");
	public static readonly uint EvCharacterFarm = WwiseId("Character_Farm");
	public static readonly uint EvUnlockStart = WwiseId("Character_Unlock");
	public static readonly uint EvUnlockFail = WwiseId("Character_Unlock_Fail");
	public static readonly uint EvUnlockSuccess = WwiseId("Character_Unlock_Success");
	public static readonly uint EvLock = WwiseId("Character_Lock");
	public static readonly uint EvStartEmitter = WwiseId("Start_Emitter");
	public static readonly uint EvStopEmitter = WwiseId("Stop_Emitter");
	public static readonly uint EvImpact = WwiseId("Impact");
	public static readonly uint EvAttack = WwiseId("Attack");
	public static readonly uint EvFootsteps = WwiseId("Footsteps");
	public static readonly uint GrpEmitters = WwiseId("Emitters");
	public static readonly uint GrpImpacts = WwiseId("Impacts");
	public static readonly uint GrpWeapons = WwiseId("Weapons");
	public static readonly uint GrpIndoors = WwiseId("Indoors");
	public static readonly uint GrpDoorType = WwiseId("Door_Type");

	private static readonly HashSet<uint> MutedEmitterHashes = new HashSet<uint>
	{
		WwiseId("Auto_Mine"),
		WwiseId("Stone_Processor"),
		WwiseId("Silo_Grind"),
		WwiseId("Loom"),
		WwiseId("Research_bench"),
		WwiseId("Robotics_Bench"),
		WwiseId("Electronics_Bench"),
		WwiseId("Leather_Tanning"),
		WwiseId("Furnace"),
		WwiseId("Medical_Bench"),
		WwiseId("Generator"),
		WwiseId("Water_Well"),
		WwiseId("Water_Tank"),
		WwiseId("Rum_Still"),
		WwiseId("BioFuel"),
		WwiseId("Oven"),
		WwiseId("Battery_Bank"),
		WwiseId("Light_Hum"),
		WwiseId("Ceiling_Fan"),
		WwiseId("Windmill_Large"),
		WwiseId("Windmill_Small")
	};

	private static readonly HashSet<uint> MutedImpactHashes = new HashSet<uint>
	{
		WwiseId("Plate"),
		WwiseId("Ore"),
		WwiseId("Copper"),
		WwiseId("Stone"),
		WwiseId("Dummy"),
		WwiseId("Hammer"),
		WwiseId("Anvil"),
		WwiseId("Build"),
		WwiseId("Smith"),
		WwiseId("Mine"),
		WwiseId("Work_Pick"),
		WwiseId("Farm")
	};

	private static readonly HashSet<uint> MutedWeaponHashes = new HashSet<uint>
	{
		WwiseId("Work_Pick")
	};

	private static readonly Dictionary<uint, string> KnownWwiseNames = BuildKnownWwiseNames();

	private static Dictionary<uint, string> BuildKnownWwiseNames()
	{
		string[] names = new string[]
		{
			"Start_Emitter", "Stop_Emitter", "Impact", "Attack", "Footsteps",
			"Enter_Coast_Day", "Enter_Canyons_Day", "Leave_Jungle", "Enter_Plains_Day",
			"Character_Build_Loop_Start", "Character_Build_Loop_Stop",
			"Character_Medic_Start", "Character_Medic_Stop",
			"Character_Unlock", "Character_Unlock_Fail", "Character_Unlock_Success",
			"Character_Lock", "Character_Loot", "Character_Bed", "Character_Consume",
			"Character_Pick_Up_Ground", "Character_Pick_Up_Person", "Character_Drop_Person",
			"Character_Inspect", "Character_Farm", "Character_Water_Swim_Start",
			"Item_Lift",
			"Reload", "Deflection", "Break", "Door_Open", "Door_Close", "Door_Shut",
			"Enter_Building", "Enter_Building_Big", "Leave_Building",
			"Item_Drop", "Sell_Item", "Turret_Mvt_Start", "Turret_Mvt_Stop",
			"Right_Click", "Left_Click", "Notifications",
			"Weather_Rain_Start", "Weather_Rain_End", "Weather_Wind_Start", "Weather_Wind_End",
			"VO_Get_Hit", "VO_Creature_Passive", "VO_Creature_Take_Damage",
			"VO_Creature_Die", "VO_Creature_Victory", "VO_Creature_Alert",
			"Auto_Mine", "Battery_Bank", "BioFuel", "Ceiling_Fan", "Corpse_Flies",
			"Electronics_Bench", "Fire", "Furnace", "Generator", "Iron_Spider",
			"Leather_Tanning", "Light_Hum", "Loom", "Medical_Bench", "Oven",
			"Research_bench", "Robotics_Bench", "Rum_Still", "Silo_Grind",
			"Stone_Processor", "Sun_Beams", "Water_Tank", "Water_Well",
			"Windmill_Large", "Windmill_Small",
			"Plate", "Ore", "Copper", "Stone", "Dummy",
			"Heavy_Hit", "Light_Hit", "Parry", "HtH_Impacts", "HtH_Impacts_Robot",
			"Work_Pick", "Katanas", "Sabres", "Blunt", "Heavy", "Hackers",
			"Bow", "Turret", "Crossbow", "Harpoon", "Crossbow_Turret", "Harpoon_Turret",
			"HtH_Punch", "HtH_Kick", "HtH_Punch_Robot", "HtH_Kick_Robot",
			"Gorillo_Fhand", "Gorillo_Bhand", "Gorillo_Bite",
			"Metal", "Wicker", "Wood", "Mechanical_Metal", "Gate", "Door"
		};
		var map = new Dictionary<uint, string>(names.Length);
		for (int i = 0; i < names.Length; i++)
		{
			map[WwiseId(names[i])] = names[i];
		}
		return map;
	}

	public static string ResolveHash(uint id)
	{
		if (KnownWwiseNames.TryGetValue(id, out string name))
		{
			return name;
		}
		return "0x" + id.ToString("X8");
	}

	public static bool IsMutedEmitterHash(uint id) => MutedEmitterHashes.Contains(id);

	public static bool IsMutedImpactHash(uint id) => MutedImpactHashes.Contains(id);

	public static bool IsMutedWeaponHash(uint id) => MutedWeaponHashes.Contains(id);

	public static bool IsMutedAnimEvent(string eventName, string overrideState, string overrideValue)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return false;
		}
		if (eventName.Equals("Character_Build_Loop_Start", StringComparison.OrdinalIgnoreCase) ||
		    eventName.Equals("Character_Farm", StringComparison.OrdinalIgnoreCase) ||
		    eventName.IndexOf("hammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    eventName.IndexOf("anvil", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		string ovState = overrideState ?? "";
		string ovVal = overrideValue ?? "";
		if (eventName.Equals("Impact", StringComparison.OrdinalIgnoreCase) && ovState.Equals("Impacts", StringComparison.OrdinalIgnoreCase))
		{
			if (ovVal.Equals("Plate", StringComparison.OrdinalIgnoreCase) ||
			    ovVal.Equals("Ore", StringComparison.OrdinalIgnoreCase) ||
			    ovVal.Equals("Copper", StringComparison.OrdinalIgnoreCase) ||
			    ovVal.Equals("Stone", StringComparison.OrdinalIgnoreCase) ||
			    ovVal.Equals("Dummy", StringComparison.OrdinalIgnoreCase) ||
			    ovVal.IndexOf("hammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("anvil", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("smith", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("mine", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("pick", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("build", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("craft", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		if (eventName.Equals("Attack", StringComparison.OrdinalIgnoreCase) && ovState.Equals("Weapons", StringComparison.OrdinalIgnoreCase))
		{
			if (ovVal.Equals("Work_Pick", StringComparison.OrdinalIgnoreCase) ||
			    ovVal.IndexOf("work_", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("hammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
			    ovVal.IndexOf("pick", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsMutedEmitter(string emitterName)
	{
		if (string.IsNullOrEmpty(emitterName))
		{
			return false;
		}
		if (MutedEmitterHashes.Contains(WwiseId(emitterName)))
		{
			return true;
		}
		if (emitterName.IndexOf("hammer", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("anvil", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("smith", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("forge", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("mine", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("processor", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("loom", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("bench", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("grind", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("plate", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("generator", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("well", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("still", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("drip", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("tank", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("biofuel", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("oven", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("windmill", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("battery", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("light_hum", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("ceiling_fan", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("fan", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("farm", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("craft", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("silo", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("tanning", StringComparison.OrdinalIgnoreCase) >= 0 ||
		    emitterName.IndexOf("furnace", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		return false;
	}

	public static bool IsLockpickEvent(uint id)
	{
		return id == EvUnlockStart || id == EvUnlockFail || id == EvUnlockSuccess || id == EvLock;
	}

	public static bool IsMutedWwisePost(string eventName)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			return false;
		}
		return string.Equals(eventName, "Character_Build_Loop_Start", StringComparison.Ordinal);
	}
}
}
