using System;
using System.Collections.Generic;
using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;

namespace TimeLightCombatAudio;

// Host thread only. Neither the host hit list nor its mutable snapshots may be retained.
internal static class InjuryVoices
{
	private readonly record struct Health(int Limbs, bool Dead, bool Out);
	private readonly record struct Contact(long Tick, double At, float Damage, InjuryTone Tone, bool WasOut);
	private static Dictionary<CharacterId, Health> _previous = new(64), _current = new(64);
	private static readonly Dictionary<CharacterId, Contact> Pending = new(16);
	private static readonly List<CharacterId> Expired = new(16);
	private static long _lastTick = -1;

	internal static void Reset()
	{
		_previous.Clear();
		_current.Clear();
		Pending.Clear();
		_lastTick = -1;
	}

	private static bool Enabled()
	{
		var cfg = AudioConfig.Current;
		return cfg.On && cfg.DynamicAudioOn && cfg.BattleVoicesOn && cfg.BattleVoiceVolume > 0.005f
			&& cfg.BattleVoiceChance > 0f && !AudioRuntime.GamePaused;
	}

	internal static void Record(in CombatHit hit, double now)
	{
		if (!hit.VictimWasAlive || !Enabled()) return;
		var packet = hit.Damage;
		float damage = (packet.Cut + packet.Blunt + packet.Pierce) * packet.Scale;
		if (!(damage > 0f) || !float.IsFinite(damage)) return;
		InjuryTone tone = packet.Pierce > MathF.Max(packet.Cut, packet.Blunt) ? InjuryTone.Piercing
			: packet.Blunt > packet.Cut ? InjuryTone.Blunt : InjuryTone.Cut;
		// Several contacts can arrive before the corresponding health snapshot.
		if (Pending.TryGetValue(hit.Victim, out var last) && now - last.At < 0.35)
		{
			if (last.Damage > damage) { tone = last.Tone; damage = last.Damage; }
			Pending[hit.Victim] = new Contact(Math.Max(last.Tick, hit.Tick), last.At, damage, tone, last.WasOut);
		}
		else Pending[hit.Victim] = new Contact(hit.Tick, now, damage, tone, hit.VictimWasIncapacitated);
	}

	internal static BattleVoiceKind? NewLimbInjury(int before, int after)
	{
		if (before == after) return null;
		bool crushed = false;
		for (int bits = 0; bits < 8; bits += 2)
		{
			// A prosthetic being equipped or removed is silent.
			if (((before >> bits) & 3) != (int)LimbState.Original) continue;
			var part = (LimbState)((after >> bits) & 3);
			if (part == LimbState.Stump) return BattleVoiceKind.LimbLost;
			if (part == LimbState.Crushed) crushed = true;
		}
		return crushed ? BattleVoiceKind.LimbCrushed : null;
	}

	private static BattleVoiceKind? Resolve(bool seen, Health old, Health current, bool hit, Contact contact)
	{
		if (seen && old.Dead) return null;
		if (current.Dead) return seen || hit ? BattleVoiceKind.Death : null;
		if ((seen && old.Out) || (hit && contact.WasOut)) return null;
		if (seen && NewLimbInjury(old.Limbs, current.Limbs) is { } injury) return injury;
		if (!hit) return null;
		if (current.Out) return BattleVoiceKind.Knockout;
		return contact.Damage >= 18f ? BattleVoiceKind.HeavyPain :
			contact.Damage >= 4f ? BattleVoiceKind.HitPain : null;
	}

	// Keep subraces within their engine voice family, with a small stable
	// resonance and cadence difference independent of display language.
	internal static float RaceColor(string raceId)
	{
		if (string.IsNullOrEmpty(raceId)) return 0f;
		uint hash = 2166136261u;
		foreach (char c in raceId) hash = unchecked((hash ^ c) * 16777619u);
		return ((hash ^ (hash >> 16)) & 65535u) / 32767.5f - 1f;
	}

	internal static void Update(WorldSnapshot snapshot, double now)
	{
		if (snapshot?.Characters == null || !Enabled())
		{
			if (_lastTick >= 0 || Pending.Count > 0) Reset();
			return;
		}
		if (snapshot.Tick < _lastTick) Reset();
		if (_lastTick == snapshot.Tick) return;
		_lastTick = snapshot.Tick;
		var chars = snapshot.Characters;
		float reach = MathF.Min(380f, AudioConfig.Current.AudioReach);
		float trackSq = (reach + 24f) * (reach + 24f);
		_current.Clear();
		// Keep one reaction per published batch. Prefer the most serious audible
		// outcome, then the closest victim. All impact effects remain independent.
		BattleVoiceKind best = default;
		Vector3 position = default;
		VoiceArchetype voice = default;
		CharacterId id = default;
		string raceId = null;
		Contact selected = default;
		float nearest = float.MaxValue;
		for (int i = 0; i < chars.Count; i++)
		{
			var ch = chars[i];
			if (ch == null || ch.Animal || Vector3.DistanceSquared(ch.Position, AudioRuntime.CameraEye) > trackSq ||
				ch.Body is not { } body) continue;
			var state = new Health(ch.LimbBits, body.Dead, body.Unconscious && !body.PlayingDead);
			_current[ch.Id] = state;
			bool seen = _previous.TryGetValue(ch.Id, out var old);
			// The engine increments its tick after combat, before publishing.
			Contact contact = default;
			bool hit = Pending.Count != 0 && Pending.TryGetValue(ch.Id, out contact) && contact.Tick < snapshot.Tick;
			if (hit)
			{
				Pending.Remove(ch.Id);
				hit = now - contact.At <= 0.35;
			}
			if (Resolve(seen, old, state, hit, contact) is not { } kind || kind < best) continue;
			Vector3 pos = ch.Position + new Vector3(0, 14.2f, 0);
			if (!AudioRuntime.IsCombatAudioInFocus(pos, reach, out float distance, out _) ||
				(kind == best && distance >= nearest) ||
				!CombatAudioEngine.TryResolveVoiceFromSnapshot(ch, out var who)) continue;
			best = kind;
			position = pos;
			voice = who;
			id = ch.Id;
			raceId = ch.Appearance?.Race?.StringId;
			nearest = distance;
			selected = hit ? contact : default;
		}
		(_previous, _current) = (_current, _previous);
		if (Pending.Count > 0)
		{
			Expired.Clear();
			foreach (var pair in Pending)
				if (pair.Value.Tick < snapshot.Tick || now - pair.Value.At > 0.35) Expired.Add(pair.Key);
			foreach (var key in Expired) Pending.Remove(key);
		}
		if (nearest == float.MaxValue) return;
		ulong keyId = ((ulong)(uint)id.Slot << 32) | (uint)id.Generation;
		float intensity = Math.Clamp(0.76f + selected.Damage / 40f, 0.78f, 1.65f);
		if (best >= BattleVoiceKind.Knockout) intensity = MathF.Max(intensity, 1.26f);
		float chance = best == BattleVoiceKind.HitPain ? 0.95f : best == BattleVoiceKind.HeavyPain ? 1.45f : 2.5f;
		CombatAudioEngine.TryPlayCharacterBattleVoice(position, voice, keyId, best, intensity, now, chance, selected.Tone, RaceColor(raceId));
	}
}
