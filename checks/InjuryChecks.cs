using System;
using System.Collections.Generic;
using System.IO;
using TimeLightCombatAudio;

internal static partial class Program
{
	private static void CheckInjuries()
	{
		string export = Environment.GetEnvironmentVariable("DCA_INJURY_PREVIEWS");
		if (!string.IsNullOrEmpty(export)) Directory.CreateDirectory(export);
		bool healthy = true, speed = true, varied = true, repeat = true, material = true;
		var distinct = new HashSet<ulong>();
		float highest = 0f;
		double quietest = 1, loudest = 0;
		foreach (var race in Enum.GetValues<VoiceArchetype>())
		{
			foreach (var kind in Enum.GetValues<BattleVoiceKind>())
			{
				if (kind < BattleVoiceKind.HitPain) continue;
				ulong Render(uint seed, InjuryTone tone, int block, bool save = false)
				{
					var cfg = new BattleVoiceConfig(race, kind, 1.24f, 1f, 0.85f, seed, 1f, tone);
					var synth = new ProceduralBattleVoiceSynth(cfg);
					var samples = new float[synth.TotalSamples];
					for (int at = 0; at < samples.Length; at += block)
						synth.Render(samples.AsSpan(at, Math.Min(block, samples.Length - at)));
					ulong hash = 14695981039346656037UL;
					double sum = 0;
					foreach (float v in samples)
					{
						hash = unchecked((hash ^ (uint)BitConverter.SingleToInt32Bits(v)) * 1099511628211UL);
						sum += v * v;
						highest = MathF.Max(highest, MathF.Abs(v));
					}
					double rms = Math.Sqrt(sum / samples.Length);
					quietest = Math.Min(quietest, rms);
					loudest = Math.Max(loudest, rms);
					healthy &= synth.IsFinished && float.IsFinite(highest) && highest <= 0.861f && rms > 0.008 &&
						MathF.Abs(samples[0]) < 0.001f && MathF.Abs(samples[^1]) < 0.001f;
					if (save && !string.IsNullOrEmpty(export))
					{
						using var file = new BinaryWriter(File.Create(Path.Combine(export, $"{race}-{kind}.pcm")));
						foreach (var v in samples) file.Write((short)(v * 32767));
					}
					return hash;
				}
				ulong first = Render(12873, InjuryTone.Cut, 192);
				distinct.Add(first);
				repeat &= first == Render(12873, InjuryTone.Cut, 511);
				varied &= first != Render(300512, InjuryTone.Cut, 256);
				material &= first != Render(12873, InjuryTone.Blunt, 256) && first != Render(12873, InjuryTone.Piercing, 256);
				if (!string.IsNullOrEmpty(export))
					Render(3571u + 7381u * (uint)race + 47153u * (uint)kind, kind == BattleVoiceKind.LimbCrushed ? InjuryTone.Blunt : InjuryTone.Cut, 256, true);
				foreach (float scale in new[] { 0.25f, 1f, 5f })
				{
					var cfg = new BattleVoiceConfig(race, kind, 1.24f, 1f, 0.85f, 47315u, scale);
					speed &= SynthHealthy(new ProceduralBattleVoiceSynth(cfg), true, scale, out _, out _);
				}
			}
		}
		Console.WriteLine($"Injury audio peak {highest:F3}, RMS range {quietest:F4} to {loudest:F4}");
		Check("Six distinct reactions for each of six voice profiles", distinct.Count == 36);
		Check("Finite injury waveforms with clean endpoints and headroom", healthy);
		Check("Injury audio identical across mixer buffer sizes", repeat);
		Check("Different seeds change each injury performance", varied);
		Check("Cut, blunt and piercing delivery affect each injury", material);
		Check("Injury playback at 0.25x, 1x and 5x", speed);
	}
}
