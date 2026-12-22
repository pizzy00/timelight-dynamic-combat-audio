using System;
using System.Diagnostics;
using System.IO;
using TimeLightCombatAudio;

namespace TimeLightCombatAudio
{
internal static class Log
{
	public static void Info(string s) => Console.WriteLine("[INFO] " + s);
	public static void Error(string s) => Console.Error.WriteLine("[ERR] " + s);
}
}

internal static partial class Program
{
	private static int _passed;
	private static int _failed;

	private static void Check(string name, bool cond, string detail = "")
	{
		if (cond)
		{
			_passed++;
			Console.WriteLine("  PASS: " + name);
		}
		else
		{
			_failed++;
			Console.Error.WriteLine("  FAIL: " + name + (string.IsNullOrEmpty(detail) ? "" : " (" + detail + ")"));
		}
	}

	private static bool SynthHealthy(IRawSynthSource src, bool isVoice, float speed, out float peakOut, out double rmsOut)
	{
		var vp = new VarispeedProcessor(src, isVoice, speed, 44100);
		var buf = new float[256];
		float peak = 0f;
		double sumSq = 0.0;
		int total = 0;
		while (!vp.IsFinished && total < 44100 * 3)
		{
			vp.Render(buf, speed, paused: false);
			for (int i = 0; i < buf.Length; i++)
			{
				if (!float.IsFinite(buf[i]))
				{
					peakOut = float.NaN;
					rmsOut = double.NaN;
					return false;
				}
				float a = MathF.Abs(buf[i]);
				peak = MathF.Max(peak, a);
				sumSq += (double)buf[i] * buf[i];
			}
			total += buf.Length;
		}
		peakOut = peak;
		rmsOut = Math.Sqrt(sumSq / Math.Max(1, total));
		return peak > 0.04f && peak <= 1.0f;
	}

	public static int Main()
	{
		Console.WriteLine("=== TimeLight Dynamic Combat Audio Unit & DSP Checks ===");
		CheckInjuries();
		long revision = AudioConfig.Revision;
		Check("Reject non-finite gain, pitch and overflow without changing the mix",
			!AudioConfig.ApplyKeyValue("volumeDb", "NaN") &&
			!AudioConfig.ApplyKeyValue("swingbrightness", "Infinity") &&
			!AudioConfig.ApplyKeyValue("ttsduckdb", "-1e100") && AudioConfig.Revision == revision);
		Check("Preset and style typos keep the current settings",
			!AudioConfig.ApplyKeyValue("preset", "oops") && !AudioConfig.ApplyKeyValue("style", "oops") &&
			AudioConfig.Revision == revision && AudioGenreProfile.IsKnown("80s") &&
			Array.TrueForAll(AudioConfig.GenreNames, AudioGenreProfile.IsKnown));

		// 1. Presets + clamp + firewall_only guarantee
		foreach (string p in AudioConfig.PresetNames)
		{
			var d = AudioConfig.BuildPreset(p);
			Check("Preset " + p + " valid", d != null && d.Preset == p);
		}
		var fw = AudioConfig.BuildPreset("firewall_only");
		Check("firewall_only keeps On=true, MuteTownHammerAudio=true, FixLockpickAudio=true with DynamicAudioOn=false",
			fw.On && !fw.DynamicAudioOn && fw.MuteTownHammerAudio && fw.FixLockpickAudio);

		// 2. Default settings guard
		var def = AudioConfig.BuildPreset("combat_balanced");
		var duelPreset = AudioConfig.BuildPreset("cinematic_duel");
		var subPreset = AudioConfig.BuildPreset("subtle_immersive");
		Check("combat_balanced defaults match hardened hs6000 settings",
			def.On && def.DynamicAudioOn &&
			def.BackDrawAudioScale == 0f &&
			def.FixLockpickAudio && def.MuteTownHammerAudio &&
			def.OnCameraAndSquadAudioOnly && def.TtsDuckingOn &&
			def.AudioVolumeDb <= -5.5f && def.ClashCooldownMs >= 120f && def.SwingCooldownMs >= 100f);
		Check("All combat presets default to forward-strikes-only with silent back-draws and 80s_martial_arts genre",
			def.ForwardStrikeOnly && def.BackDrawAudioScale == 0f && def.AudioGenre == "80s_martial_arts" &&
			duelPreset.ForwardStrikeOnly && duelPreset.BackDrawAudioScale == 0f && duelPreset.AudioGenre == "80s_martial_arts" &&
			subPreset.ForwardStrikeOnly && subPreset.BackDrawAudioScale == 0f && subPreset.AudioGenre == "80s_martial_arts");

		// 3. Config JSON round-trip + genre persistence
		string tmpCfg = Path.Combine(Path.GetTempPath(), "tl_combat_audio_check.json");
		AudioConfig.ApplyPreset("cinematic_duel");
		AudioConfig.ApplyGenre("90s_american_ninja");
		AudioConfig.SaveFile(tmpCfg);
		AudioConfig.ApplyPreset("firewall_only");
		AudioConfig.ApplyGenre("80s_martial_arts");
		bool loaded = AudioConfig.TryLoadFile(tmpCfg, "test");
		Check("Config JSON round-trip preserves AudioGenre", loaded && AudioConfig.Current.Preset == "cinematic_duel" && AudioConfig.Current.AudioGenre == "90s_american_ninja" && MathF.Abs(AudioConfig.Current.AudioVolumeDb - (-3f)) < 0.01f);
		AudioConfig.ApplyGenre("80s_martial_arts");
		try { File.Delete(tmpCfg); } catch { }

		// 4. All Weapon Swing classes across speeds
		bool allSwingsOk = true;
		foreach (WeaponAudioClass wc in new[] { WeaponAudioClass.Katana, WeaponAudioClass.Sabre, WeaponAudioClass.Heavy, WeaponAudioClass.Hacker, WeaponAudioClass.Polearm, WeaponAudioClass.Blunt })
		{
			foreach (float spd in new[] { 0.25f, 1.0f, 2.0f })
			{
				var synth = new ProceduralSwingSynth(new SwingSynthConfig(WeaponAcousticProfile.FromClass(wc), 1.05f, 0.95f, 0.85f, 101u + (uint)wc, 1.15f, -1, 0f, spd), 44100);
				if (!SynthHealthy(synth, false, spd, out float pk, out _))
				{
					allSwingsOk = false;
					Console.Error.WriteLine($"  Swing failed: {wc} @ {spd}x peak={pk}");
				}
			}
		}
		Check("All 6 weapon swing classes finite & audible at 0.25x, 1.0x, 2.0x", allSwingsOk);

		// 5. All Clash styles + warm timbre / smooth decay check
		bool allClashesOk = true;
		foreach (ClashStyle cs in new[] { ClashStyle.SwordParry, ClashStyle.HeavyClash, ClashStyle.ArmorGlint, ClashStyle.RobotArc })
		{
			foreach (float spd in new[] { 0.25f, 1.0f, 2.0f })
			{
				var synth = new ProceduralClashSynth(new ClashSynthConfig(cs, 1.2f, 0.95f, 1.0f, 202u + (uint)cs, spd), 44100);
				if (!SynthHealthy(synth, false, spd, out float pk, out _))
				{
					allClashesOk = false;
					Console.Error.WriteLine($"  Clash failed: {cs} @ {spd}x peak={pk}");
				}
			}
		}
		Check("All 4 clash styles finite & audible at 0.25x, 1.0x, 2.0x", allClashesOk);

		// Warm clash decay envelope check (SwordParry has higher initial body than tail, bounded peak)
		{
			var parry = new ProceduralClashSynth(new ClashSynthConfig(ClashStyle.SwordParry, 1.1f, 0.95f, 1.0f, 777u, 1.0f), 44100);
			var full = new float[parry.TotalSamples];
			parry.Render(full);
			int half = full.Length / 2;
			double headRms = 0.0, tailRms = 0.0;
			for (int i = 0; i < half; i++) headRms += full[i] * full[i];
			for (int i = half; i < full.Length; i++) tailRms += full[i] * full[i];
			headRms = Math.Sqrt(headRms / half);
			tailRms = Math.Sqrt(tailRms / (full.Length - half));
			Check("Warm SwordParry decays naturally without bell sustain or static spike",
				parry.DurationSeconds >= 0.16f && headRms > tailRms * 1.8 && tailRms > 0.002,
				$"dur={parry.DurationSeconds:F3}s headRms={headRms:F4} tailRms={tailRms:F4}");
		}

		// 6. Bolts, Battle Voices, Creatures, MeleeHit, and Pause Freeze
		bool extraSynthsOk = true;
		foreach (BoltAudioKind bk in new[] { BoltAudioKind.Launch, BoltAudioKind.Flyby, BoltAudioKind.Landed, BoltAudioKind.ArmorDeflect, BoltAudioKind.FleshImpact })
		{
			if (!SynthHealthy(new ProceduralBoltSynth(new BoltSynthConfig(bk, BoltWeightClass.CrossbowBolt, 1.0f, 0.95f, 0.95f, 303u + (uint)bk, 1.0f), 44100), false, 1.0f, out _, out _))
				extraSynthsOk = false;
		}
		foreach (VoiceArchetype va in new[] { VoiceArchetype.HumanMale, VoiceArchetype.HumanFemale, VoiceArchetype.ShekMale, VoiceArchetype.ShekFemale, VoiceArchetype.Hive, VoiceArchetype.Robot })
		{
			if (!SynthHealthy(new ProceduralBattleVoiceSynth(new BattleVoiceConfig(va, BattleVoiceKind.AttackEffort, 1.0f, 1.0f, 0.85f, 404u + (uint)va, 1.0f), 44100), true, 1.0f, out _, out _))
				extraSynthsOk = false;
		}
		foreach (CreatureAudioClass ca in new[] { CreatureAudioClass.Bonedog, CreatureAudioClass.BeakThing, CreatureAudioClass.HornedBeast, CreatureAudioClass.SkinSpider, CreatureAudioClass.IronSpider, CreatureAudioClass.Gorillo })
		{
			if (!SynthHealthy(new ProceduralCreatureCombatSynth(new CreatureSynthConfig(ca, CreatureActionKind.Attack, 1.1f, 0.95f, 505u + (uint)ca, 1.0f), 44100), false, 1.0f, out _, out _))
				extraSynthsOk = false;
		}
		if (!SynthHealthy(new ProceduralMeleeHitSynth(new MeleeHitSynthConfig(true, 1.1f, 0.9f, 606u, 1.0f), 44100), false, 1.0f, out _, out _) ||
		    !SynthHealthy(new ProceduralMeleeHitSynth(new MeleeHitSynthConfig(false, 1.1f, 0.9f, 607u, 1.0f), 44100), false, 1.0f, out _, out _))
		{
			extraSynthsOk = false;
		}
		Check("Bolts, all 6 battle voices, all 6 creature foleys, and cut/blunt melee hits finite & audible", extraSynthsOk);

		// Pause freeze check
		{
			var vp = new VarispeedProcessor(new ProceduralClashSynth(new ClashSynthConfig(ClashStyle.HeavyClash, 1.2f, 0.95f, 1.0f, 888u, 1f), 44100), false, 1.0f, 44100);
			var pBuf = new float[2048];
			for (int k = 0; k < 4; k++) vp.Render(pBuf, 1.0f, paused: true);
			float tailPeak = 0f;
			vp.Render(pBuf, 1.0f, paused: true);
			for (int i = 0; i < pBuf.Length; i++) tailPeak = MathF.Max(tailPeak, MathF.Abs(pBuf[i]));
			Check("VarispeedProcessor smoothly mutes to zero on game pause", tailPeak < 0.001f, $"tailPeak={tailPeak:F6}");
		}

		// 7. TownHammerFilter & 100% lockpick firewall guards
		Check("TownHammerFilter mutes all 4 lockpick events, Hive Robotics, workshops, mines, dummies, and build loops",
			TownHammerFilter.IsLockpickEvent(TownHammerFilter.WwiseId("Character_Unlock")) &&
			TownHammerFilter.IsLockpickEvent(TownHammerFilter.WwiseId("Character_Unlock_Fail")) &&
			TownHammerFilter.IsLockpickEvent(TownHammerFilter.WwiseId("Character_Unlock_Success")) &&
			TownHammerFilter.IsLockpickEvent(TownHammerFilter.WwiseId("Character_Lock")) &&
			!TownHammerFilter.IsLockpickEvent(TownHammerFilter.WwiseId("Door_Open")) &&
			TownHammerFilter.IsMutedEmitter("Research_bench") &&
			TownHammerFilter.IsMutedEmitter("Robotics_Bench") &&
			TownHammerFilter.IsMutedEmitter("Electronics_Bench") &&
			TownHammerFilter.IsMutedEmitter("Auto_Mine") &&
			TownHammerFilter.IsMutedEmitter("Stone_Processor") &&
			TownHammerFilter.IsMutedEmitter("Loom") &&
			TownHammerFilter.IsMutedEmitter("Furnace") &&
			TownHammerFilter.IsMutedEmitter("Water_Well") &&
			TownHammerFilter.IsMutedEmitterHash(TownHammerFilter.WwiseId("Water_Well")) &&
			TownHammerFilter.IsMutedEmitter("Water_Tank") &&
			TownHammerFilter.IsMutedEmitterHash(TownHammerFilter.WwiseId("Water_Tank")) &&
			TownHammerFilter.IsMutedEmitter("Rum_Still") &&
			TownHammerFilter.IsMutedEmitterHash(TownHammerFilter.WwiseId("Rum_Still")) &&
			TownHammerFilter.IsMutedEmitter("BioFuel") &&
			TownHammerFilter.IsMutedEmitter("Oven") &&
			TownHammerFilter.IsMutedEmitter("Windmill_Large") &&
			TownHammerFilter.IsMutedEmitterHash(TownHammerFilter.WwiseId("Windmill_Large")) &&
			TownHammerFilter.IsMutedEmitter("Windmill_Small") &&
			TownHammerFilter.IsMutedEmitter("Ceiling_Fan") &&
			TownHammerFilter.IsMutedEmitter("Battery_Bank") &&
			TownHammerFilter.IsMutedEmitter("Light_Hum") &&
			TownHammerFilter.IsMutedAnimEvent("Character_Farm", "", "") &&
			TownHammerFilter.IsMutedAnimEvent("Impact", "Impacts", "Plate") &&
			TownHammerFilter.IsMutedAnimEvent("Impact", "Impacts", "Dummy") &&
			TownHammerFilter.IsMutedAnimEvent("Attack", "Weapons", "Work_Pick") &&
			TownHammerFilter.IsMutedWwisePost("Character_Build_Loop_Start"));

		Check("TownHammerFilter preserves natural ambience and combat events",
			!TownHammerFilter.IsMutedEmitter("Fire") &&
			!TownHammerFilter.IsMutedEmitter("Corpse_Flies") &&
			!TownHammerFilter.IsMutedEmitter("Sun_Beams") &&
			!TownHammerFilter.IsMutedEmitter("Iron_Spider") &&
			!TownHammerFilter.IsMutedAnimEvent("Attack", "", "") &&
			!TownHammerFilter.IsMutedAnimEvent("Impact", "Impacts", "Parry") &&
			!TownHammerFilter.IsMutedWwisePost("Impact"));

		// 7b. LiveBladeSwingSynth continuous velocity tracking, impact cutoff, and slow-mo pitch drop
		{
			var live = new LiveBladeSwingSynth(WeaponAcousticProfile.FromClass(WeaponAudioClass.Katana), 0.95f, 0.90f, 1234u, 0.25f, 1.0f, 44100);
			var buf = new float[512];
			float peakLive = 0f;
			bool liveFinite = true;
			live.UpdateLiveBlade(1.10f, 1.0f);
			for (int b = 0; b < 8; b++)
			{
				live.Render(buf, paused: false, duckGain: 1.0f);
				for (int i = 0; i < buf.Length; i++)
				{
					if (!float.IsFinite(buf[i])) { liveFinite = false; break; }
					peakLive = MathF.Max(peakLive, MathF.Abs(buf[i]));
				}
			}
			live.Release(impactCut: false);
			for (int b = 0; b < 32 && !live.IsFinished; b++) live.Render(buf, paused: false, duckGain: 1.0f);
			Check("LiveBladeSwingSynth tracks velocity and finishes cleanly on natural release",
				liveFinite && peakLive > 0.04f && peakLive <= 1.0f && live.IsFinished, $"finite={liveFinite} peak={peakLive:F4} fin={live.IsFinished}");

			var cutSynth = new LiveBladeSwingSynth(WeaponAcousticProfile.FromClass(WeaponAudioClass.Sabre), 0.95f, 0.90f, 2234u, 1.15f, 1.0f, 44100);
			cutSynth.Render(buf, paused: false, duckGain: 1.0f);
			cutSynth.Release(impactCut: true);
			for (int b = 0; b < 8 && !cutSynth.IsFinished; b++) cutSynth.Render(buf, paused: false, duckGain: 1.0f);
			Check("LiveBladeSwingSynth cuts off cleanly within ~90 ms on impactCut=true",
				cutSynth.IsFinished, $"fin={cutSynth.IsFinished}");

			static int CountZcr(float effSpd)
			{
				var s = new LiveBladeSwingSynth(WeaponAcousticProfile.FromClass(WeaponAudioClass.Katana), 0.95f, 0.90f, 555u, 1.05f, effSpd, 44100, 0, 0f);
				var x = new float[8192];
				s.Render(x, paused: false, duckGain: 1.0f);
				int zcr = 0;
				for (int i = 1; i < x.Length; i++) if ((x[i] >= 0f) != (x[i - 1] >= 0f)) zcr++;
				return zcr;
			}
			int zcr1x = CountZcr(1.0f);
			int zcr025x = CountZcr(0.25f);
			int zcr015x = CountZcr(0.15f);
			Check("LiveBladeSwingSynth slow-mo 0.25x and 0.15x drop spectral pitch cleanly below 1.0x",
				zcr025x < zcr1x * 0.72 && zcr015x < zcr1x * 0.55, $"zcr1x={zcr1x} zcr025x={zcr025x} zcr015x={zcr015x}");

			bool allLiveArchOk = true;
			for (int arch = 0; arch < 6; arch++)
			{
				foreach (float spd in new[] { 0.15f, 0.25f, 1.0f })
				{
					var ls = new LiveBladeSwingSynth(WeaponAcousticProfile.FromClass(WeaponAudioClass.Katana), 0.95f, 0.90f, 1000u + (uint)arch, 1.05f, spd, 44100, arch, 0f);
					var x = new float[16384];
					ls.Render(x, paused: false, duckGain: 1.0f);
					float pk = 0f;
					double sumSq = 0.0;
					for (int i = 0; i < x.Length; i++)
					{
						if (!float.IsFinite(x[i])) { allLiveArchOk = false; break; }
						pk = MathF.Max(pk, MathF.Abs(x[i]));
						sumSq += x[i] * x[i];
					}
					double rms = Math.Sqrt(sumSq / x.Length);
					double crest = pk / Math.Max(1e-6, rms);
					if (pk < 0.03f || pk > 1.0f || crest < 2.6)
					{
						allLiveArchOk = false;
						Console.Error.WriteLine($"  Live arch={arch}@{spd}x pk={pk:F3} rms={rms:F4} crest={crest:F2}");
					}
				}
			}
			Check("All 6 LiveBladeSwingSynth archetypes finite, audible & non-static across 0.15x/0.25x/1.0x", allLiveArchOk);

			bool allVarOk = true;
			for (int v = 0; v < 5; v++)
			{
				foreach (float spd in new[] { 0.15f, 0.25f, 1.0f })
				{
					if (!SynthHealthy(new ProceduralClashSynth(new ClashSynthConfig(ClashStyle.SwordParry, 1.15f, 0.95f, 1.0f, 400u + (uint)v, spd, v), 44100), false, spd, out _, out _))
						allVarOk = false;
				}
			}
			for (int v = 0; v < 4; v++)
			{
				foreach (float spd in new[] { 0.15f, 0.25f, 1.0f })
				{
					if (!SynthHealthy(new ProceduralMeleeHitSynth(new MeleeHitSynthConfig(v != 2, 1.1f, 0.95f, 700u + (uint)v, spd, v), 44100), false, spd, out _, out _))
						allVarOk = false;
				}
			}
			Check("All 5 clash variants and 4 hit variants healthy through Varispeed at 0.15x/0.25x/1.0x", allVarOk);

			// 7c. All 5 AudioGenres x all 13 WeaponSoundFamily types (swings, weapon clashes, and genre hits)
			bool allGenreWeaponsOk = true;
			foreach (AudioGenre g in Enum.GetValues<AudioGenre>())
			{
				foreach (WeaponSoundFamily fam in Enum.GetValues<WeaponSoundFamily>())
				{
					var w = WeaponAcousticProfile.FromFamily(fam);
					var pSw = new ProceduralSwingSynth(new SwingSynthConfig(w, 1.05f, 0.95f, 0.90f, 3001u + (uint)fam + (uint)g * 31u, 1.1f, -1, 0f, 1.0f, g), 44100);
					if (!SynthHealthy(pSw, false, 1.0f, out _, out _)) allGenreWeaponsOk = false;

					foreach (float spd in new[] { 0.15f, 1.0f })
					{
						var ls = new LiveBladeSwingSynth(w, 0.95f, 0.90f, 4001u + (uint)fam, 1.0f, spd, 44100, -1, 0f, g);
						var x = new float[8192];
						ls.Render(x, paused: false, duckGain: 1.0f);
						float pk = 0f;
						for (int i = 0; i < x.Length; i++)
						{
							if (!float.IsFinite(x[i])) { allGenreWeaponsOk = false; break; }
							pk = MathF.Max(pk, MathF.Abs(x[i]));
						}
						if (pk < 0.02f || pk > 1.0f) allGenreWeaponsOk = false;
					}

					var cl = new ProceduralClashSynth(new ClashSynthConfig(ClashStyle.SwordParry, 1.15f, 0.95f, 1.0f, 5001u + (uint)fam, 1.0f, -1, g, fam), 44100);
					if (!SynthHealthy(cl, false, 1.0f, out _, out _)) allGenreWeaponsOk = false;
				}
				var ht = new ProceduralMeleeHitSynth(new MeleeHitSynthConfig(true, 1.1f, 0.95f, 6001u + (uint)g, 1.0f, 0, g), 44100);
				if (!SynthHealthy(ht, false, 1.0f, out _, out _)) allGenreWeaponsOk = false;
			}
			Check("All 5 audio genres x 13 weapon families healthy across swings, clashes, and hits", allGenreWeaponsOk);
		}

		// 8. LiveBladeSwingSynth sample-0 TTS ducking + -16 dB default & -30 dB clamp check
		{
			var defCfg = new CombatAudioSettingsData();
			bool cfgOk = MathF.Abs(defCfg.TtsDuckingDb - (-16f)) < 0.01f;
			defCfg.TtsDuckingDb = -30f;
			defCfg.Clamp();
			cfgOk = cfgOk && MathF.Abs(defCfg.TtsDuckingDb - (-30f)) < 0.01f;
			defCfg.TtsDuckingDb = -45f;
			defCfg.Clamp();
			cfgOk = cfgOk && MathF.Abs(defCfg.TtsDuckingDb - (-30f)) < 0.01f;
			Check("TtsDuckingDb defaults to -16 dB and supports full [-30, 0] dB clamp", cfgOk);

			const float duck16 = 0.158489f;
			var wKat = WeaponAcousticProfile.FromFamily(WeaponSoundFamily.Katana);
			var unducked = new LiveBladeSwingSynth(wKat, 0.95f, 0.90f, 8881u, 1.0f, 1.0f, 44100, 2, 0f, AudioGenre.MartialArts80s, 1.0f);
			var ducked = new LiveBladeSwingSynth(wKat, 0.95f, 0.90f, 8881u, 1.0f, 1.0f, 44100, 2, 0f, AudioGenre.MartialArts80s, duck16);
			var bufA = new float[2048];
			var bufB = new float[2048];
			unducked.Render(bufA, paused: false, duckGain: 1.0f);
			ducked.Render(bufB, paused: false, duckGain: duck16);
			var lateDuck = new LiveBladeSwingSynth(wKat, 0.95f, 0.90f, 8881u, 1.0f, 1.0f, 44100, 2, 0f, AudioGenre.MartialArts80s, 1f);
			var bufC = new float[2048];
			lateDuck.Render(bufC, paused: false, duckGain: duck16);
			Check("Speech arriving before the first render ducks the whole first buffer", bufB.AsSpan().SequenceEqual(bufC));
			Check("Identify biome transitions without muting them",
				TownHammerFilter.ResolveHash(0x89A4EB91) == "Enter_Coast_Day" &&
				TownHammerFilter.ResolveHash(0x4A6012A0) == "Enter_Canyons_Day" &&
				TownHammerFilter.ResolveHash(0xBDAE8EFE) == "Leave_Jungle" &&
				TownHammerFilter.ResolveHash(0xBB579D78) == "Enter_Plains_Day" &&
				!TownHammerFilter.IsMutedEmitterHash(0x89A4EB91));
			float pkA = 0f, pkB = 0f;
			for (int i = 0; i < bufA.Length; i++)
			{
				pkA = MathF.Max(pkA, MathF.Abs(bufA[i]));
				pkB = MathF.Max(pkB, MathF.Abs(bufB[i]));
			}
			Check("LiveBladeSwingSynth ducks from sample 0 without initial transient blast", pkA > 0.05f && pkB <= pkA * 0.22f, $"pkA={pkA:F3}, pkB={pkB:F3}");
		}

		// 9. 10-voice concurrent DSP performance guard (< 50 ms for 1 second of 44.1 kHz audio)
		{
			var voices = new VarispeedProcessor[10];
			for (int v = 0; v < 10; v++)
			{
				voices[v] = new VarispeedProcessor(new ProceduralClashSynth(new ClashSynthConfig(ClashStyle.HeavyClash, 1.2f, 0.95f, 1.0f, 900u + (uint)v, 1.0f), 44100), false, 1.0f, 44100);
			}
			var tmp = new float[512];
			voices[0].Render(tmp, 1.0f, false); // JIT warmup
			var sw = Stopwatch.StartNew();
			for (int block = 0; block < 86; block++)
			{
				for (int v = 0; v < 10; v++)
				{
					voices[v].Render(tmp, 1.0f, false);
				}
			}
			sw.Stop();
			Console.WriteLine($"  PERF: 10 concurrent voices x 1s (44.1 kHz) rendered in {sw.Elapsed.TotalMilliseconds:F2} ms");
			Check("10 concurrent DSP voices render 1s audio well under 50 ms", sw.Elapsed.TotalMilliseconds < 50.0, $"ms={sw.Elapsed.TotalMilliseconds:F2}");
		}

		Console.WriteLine($"=== Summary: {_passed} passed, {_failed} failed ===");
		return _failed == 0 ? 0 : 1;
	}
}
