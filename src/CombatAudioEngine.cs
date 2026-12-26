using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Combat;
using Meitou.Data.World;
using Meitou.Game.Audio;
using Meitou.Modding;
using Meitou.Simulation;

namespace TimeLightCombatAudio
{
internal sealed class LiveVarispeedStream : ISampleStream
{
	private readonly VarispeedProcessor _proc;

	private readonly float _fixedSpeed;

	private readonly bool _ignorePause;

	private readonly bool _isVoice;

	private volatile float _warpSpeed;

	private float _duckEnv;

	private bool _started;

	public bool IsFinished => _proc.IsFinished;

	public float BaseDurationSeconds { get; }

	private static float ComputeTargetDuck(bool isVoice)
	{
		float d = CombatAudioEngine.LiveDuckGain;
		if (d >= 0.999f)
		{
			return 1f;
		}
		return isVoice ? MathF.Max(0.02f, d * 0.5f) : Math.Clamp(d, 0.02f, 1f);
	}

	public LiveVarispeedStream(IRawSynthSource source, bool isVoice, float spawnEffSpeed, int sampleRate, float fixedSpeedOverride = 0f, bool ignorePause = false)
	{
		BaseDurationSeconds = source.DurationSeconds;
		_proc = new VarispeedProcessor(source, isVoice, spawnEffSpeed, sampleRate);
		_fixedSpeed = fixedSpeedOverride;
		_ignorePause = ignorePause;
		_isVoice = isVoice;
		_warpSpeed = fixedSpeedOverride;
		_duckEnv = ComputeTargetDuck(isVoice);
	}

	public void SetDynamicOverrideSpeed(float speed)
	{
		_warpSpeed = speed;
	}

	public void Read(Span<float> buffer)
	{
		float targetEffSpeed = ((_warpSpeed > 0.01f) ? _warpSpeed : ((_fixedSpeed > 0.01f) ? _fixedSpeed : CombatAudioEngine.LiveEffectiveSpeed));
		bool paused = !_ignorePause && CombatAudioEngine.LiveAudioPaused;
		_proc.Render(buffer, targetEffSpeed, paused);
		float targetDuck = ComputeTargetDuck(_isVoice);
		if (!_started && !buffer.IsEmpty)
		{
			_duckEnv = targetDuck;
			_started = true;
		}
		if (targetDuck < 0.999f || _duckEnv < 0.999f)
		{
			for (int i = 0; i < buffer.Length; i++)
			{
				float coeff = ((targetDuck < _duckEnv) ? 0.0045f : 0.00018f);
				_duckEnv += (targetDuck - _duckEnv) * coeff;
				buffer[i] *= _duckEnv;
			}
		}
	}
}

internal sealed class LiveBladeSwingStream : ISampleStream
{
	private readonly LiveBladeSwingSynth _synth;

	public bool IsFinished => _synth.IsFinished;

	public int Archetype => _synth.Archetype;

	public LiveBladeSwingStream(WeaponAcousticProfile weapon, float brightness, float gain, uint seed, float initialVelNorm, float initialEffSpeed, int sampleRate = 44100, int archetype = -1, float pitchBias = 0f, AudioGenre genre = AudioGenre.MartialArts80s)
	{
		_synth = new LiveBladeSwingSynth(weapon, brightness, gain, seed, initialVelNorm, initialEffSpeed, sampleRate, archetype, pitchBias, genre, CombatAudioEngine.LiveDuckGain);
	}

	public void UpdateLiveBlade(float velNorm, float effSpeed)
	{
		_synth.UpdateLiveBlade(velNorm, effSpeed);
	}

	public void Release(bool impactCut)
	{
		_synth.Release(impactCut);
	}

	public void Read(Span<float> buffer)
	{
		_synth.Render(buffer, CombatAudioEngine.LiveAudioPaused, CombatAudioEngine.LiveDuckGain);
	}
}

internal static class CombatAudioEngine
{
	private sealed class WeaponProfileBox
	{
		public WeaponAcousticProfile Profile;

		public string WeaponName;
	}

	private struct ActiveVoice
	{
		public ModStream Stream;

		public LiveVarispeedStream Varispeed;

		public Func<bool> IsFinished;

		public double StartSec;

		public double EndSec;

		public bool Moves;

		public Vector3 CurrentPos;

		public Vector3 Velocity;

		public bool UseLiveSpeed;

		public bool IsTest;

		public double WarpAtSec;

		public float WarpTargetSpeed;

		public LiveBladeSwingStream LiveSwing;

		public ulong OwnerKey;

		public bool InjuryVoice;

		public double LastBladeSample;
	}

	private enum ScheduledKind : byte
	{
		Swing,
		Clash,
		Bolt,
		Voice
	}

	private struct ScheduledSound
	{
		// Only a real flight has an ID. Auditions can run while the game is paused.
		public int? FlightId;

		public double FireAt;

		public ScheduledKind Kind;

		public Vector3 Pos;

		public Vector3 Velocity;

		public bool Moves;

		public WeaponAudioClass WeaponClass;

		public ClashStyle ClashStyle;

		public BoltAudioKind BoltKind;

		public BoltWeightClass BoltWeight;

		public VoiceArchetype VoiceArchetype;

		public BattleVoiceKind VoiceKind;

		public float Power;

		public float SpeedOverride;
	}

	private struct AreaStamp
	{
		public Vector3 Pos;

		public double WallSec;
	}

	public const int SampleRate = 44100;

	public static volatile float LiveEffectiveSpeed = 1f;

	public static volatile bool LiveAudioPaused;

	public static volatile float LiveDuckGain = 1f;

	public static long BackDrawsReduced { get; private set; }

	private static double _pausedSinceSec = -1.0;

	private static ModStreams _streams;

	private static readonly HashSet<string> CombatTechniqueEvents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly ConditionalWeakTable<CharacterSoundProfile, WeaponProfileBox> WeaponCache = new ConditionalWeakTable<CharacterSoundProfile, WeaponProfileBox>();

	private static readonly List<ActiveVoice> ActiveVoicesList = new List<ActiveVoice>(28);

	private static readonly object VoiceLock = new object();

	private static readonly List<ScheduledSound> ScheduledList = new List<ScheduledSound>(24);

	private static readonly AreaStamp[] RecentSwings = new AreaStamp[16];

	private static readonly AreaStamp[] RecentClashes = new AreaStamp[16];

	private static readonly AreaStamp[] RecentBolts = new AreaStamp[16];

	private static readonly AreaStamp[] RecentCreatures = new AreaStamp[16];

	private static int _recentSwingIdx;

	private static int _recentClashIdx;

	private static int _recentBoltIdx;

	private static int _recentCreatureIdx;

	private static double _lastGlobalVoiceSec = -10.0;
	private static double _lastSeriousVoiceSec = -10.0;
	private static BattleVoiceKind _lastSeriousKind;
	private static ulong _lastSeriousOwner;

	private static double _lastReapSec = -1.0;

	private static readonly Dictionary<ulong, double> CharVoiceNextSec = new Dictionary<ulong, double>(64);

	private static int _lastSwingArchetype = -1;

	private static float _lastSwingPitchSigned;

	private static int _lastLiveArchetype = -1;

	private static float _lastLivePitchBias;

	private static int _lastClashVariant = -1;

	private static int _lastHitVariant = -1;

	private static FieldInfo _entryObjectField;

	private static FieldInfo _entryPosField;

	private static FieldInfo _entryProfileField;

	private static FieldInfo _entrySpeedField;

	private delegate bool TryGetWwiseGroupValue(WwisePlayer player, uint group, ulong gameObject, out uint value);

	private static FieldInfo _soundsEntriesField;

	private static FieldInfo _emitterSoundField;

	private static FieldInfo _emitterStartedField;

	private static FieldInfo _worldEmittersDictField;

	private static MethodInfo _worldEmittersStopMethod;

	private sealed class MutedEmitter
	{
		public string Label;
	}

	private static readonly ConditionalWeakTable<object, MutedEmitter> MutedEmitters = new();
	private static WeakReference<WorldEmitters> _sweptWorld;
	public static long EmitterRetries { get; private set; }

	private static TryGetWwiseGroupValue _fnTryGetWwiseSwitch;

	private static readonly object _wwiseTraceLock = new object();

	private static readonly string[] _recentWwiseRing = new string[20];

	private static int _recentWwiseIdx;

	private static uint _seedCounter = 1910744321u;

	public static long TotalSwingsPlayed { get; private set; }

	public static long LiveBladeSwingsPlayed { get; private set; }

	public static long TotalClashSfxPlayed { get; private set; }

	public static long TotalBoltsPlayed { get; private set; }

	public static long TotalVoicesPlayed { get; private set; }

	public static long TotalCreaturesPlayed { get; private set; }

	public static long TownHammersMuted { get; private set; }

	public static long LockpickSoundsFixed { get; private set; }

	public static long SwingsCulledDistance { get; private set; }

	public static long SwingsThrottled { get; private set; }

	public static int ActiveVoiceCount
	{
		get
		{
			lock (VoiceLock)
			{
				return ActiveVoicesList.Count;
			}
		}
	}

	private static void AddActiveVoice(in ActiveVoice voice)
	{
		lock (VoiceLock)
		{
			ActiveVoicesList.Add(voice);
		}
	}

	public static string LastWeaponSwing { get; private set; } = "";

	public static string LastSwingArchetype { get; private set; } = "";

	public static string LastBoltEvent { get; private set; } = "";

	public static string LastVoiceEvent { get; private set; } = "";
	public static string LastInjuryEvent { get; private set; } = "";
	public static long InjuryVoicesPlayed { get; private set; }

	public static string LastCreatureEvent { get; private set; } = "";

	public static string LastHammerMuted { get; private set; } = "";

	public static string LastEventSeen { get; private set; } = "";

	public static string LastError { get; private set; }

	public static bool StreamsBound => _streams != null;

	public static void Initialize(ModContext context, Action<string, Action> tryPatch)
	{
		if (context == null)
		{
			return;
		}
		_streams = context.Streams;
		CombatTechniqueEvents.Clear();
		try
		{
			GameDatabase data = context.Data;
			if (data != null)
			{
				FcsRecordType[] array = new FcsRecordType[2]
				{
					FcsRecordType.CombatTechnique,
					FcsRecordType.AnimalAnimation
				};
				foreach (FcsRecordType type in array)
				{
					foreach (GameRecord item in data.OfType(type))
					{
						foreach (GameReference reference in item.GetReferences("events"))
						{
							GameRecord gameRecord = data.Find(reference.TargetStringId);
							if (gameRecord != null && gameRecord.Type == FcsRecordType.AnimationEvent)
							{
								string text = gameRecord.GetString("event");
								if (!string.IsNullOrEmpty(text) && !text.Equals("Footsteps", StringComparison.OrdinalIgnoreCase))
								{
									CombatTechniqueEvents.Add(text);
								}
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			LastError = "ScanCombatEvents: " + ex.Message;
		}
		CombatTechniqueEvents.Add("Attack");
		CombatTechniqueEvents.Add("Swing");
		CombatTechniqueEvents.Add("Weapon_Swing");
		tryPatch("CharacterSoundProfile.From (weapon acoustics)", delegate
		{
			MethodInfo original = AccessTools.Method(typeof(CharacterSoundProfile), "From") ?? throw new MissingMethodException("CharacterSoundProfile.From");
			context.Harmony.Patch(original, null, new HarmonyMethod(typeof(CombatAudioEngine), "SoundProfileFromPostfix"));
		});
		tryPatch("CharacterSounds.Fire (dynamic sword swings & hammer filter)", delegate
		{
			Type entryType = typeof(CharacterSounds).GetNestedType("Entry", BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMemberException("CharacterSounds.Entry");
			_entryObjectField = entryType.GetField("Object", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_entryPosField = entryType.GetField("Position", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingFieldException("CharacterSounds.Entry.Position");
			_entryProfileField = entryType.GetField("Profile", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingFieldException("CharacterSounds.Entry.Profile");
			_entrySpeedField = entryType.GetField("Speed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo original = AccessTools.Method(typeof(CharacterSounds), "Fire", new Type[4]
			{
				entryType,
				typeof(AnimationSoundEvent),
				typeof(float),
				typeof(bool)
			}) ?? AccessTools.Method(typeof(CharacterSounds), "Fire", new Type[3]
			{
				entryType,
				typeof(AnimationSoundEvent),
				typeof(float)
			}) ?? throw new MissingMethodException("CharacterSounds.Fire(Entry, AnimationSoundEvent, float[, bool])");
			context.Harmony.Patch(original, new HarmonyMethod(typeof(CombatAudioEngine), "CharacterSoundsFirePrefix"));
		});
		tryPatch("ModContext.AddProjectileFeed (arrows, bolts & harpoons)", delegate
		{
			context.AddProjectileFeed(OnProjectileEvents);
		});
		tryPatch("CharacterSounds.Blocked (parry clash audio & animal block foley)", delegate
		{
			_soundsEntriesField = typeof(CharacterSounds).GetField("_entries", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo original = AccessTools.Method(typeof(CharacterSounds), "Blocked", new Type[3]
			{
				typeof(ulong),
				typeof(bool),
				typeof(bool)
			}) ?? throw new MissingMethodException("CharacterSounds.Blocked(ulong,bool,bool)");
			context.Harmony.Patch(original, null, new HarmonyMethod(typeof(CombatAudioEngine), "CharacterSoundsBlockedPostfix"));
		});
		tryPatch("CharacterSounds.SetLoop (always-on build hammer & lockpick mute)", delegate
		{
			Type entryType = typeof(CharacterSounds).GetNestedType("Entry", BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMemberException("CharacterSounds.Entry");
			MethodInfo original = AccessTools.Method(typeof(CharacterSounds), "SetLoop", new Type[3]
			{
				entryType,
				typeof(CharacterLoop),
				typeof(float)
			}) ?? throw new MissingMethodException("CharacterSounds.SetLoop(Entry, CharacterLoop, float)");
			context.Harmony.Patch(original, new HarmonyMethod(typeof(CombatAudioEngine), "CharacterSoundsSetLoopPrefix"));
		});
		tryPatch("WorldEmitters.Start & Update (Hive & town workshop/mine emitter mute)", delegate
		{
			Type emitterType = typeof(WorldEmitters).GetNestedType("Emitter", BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMemberException("WorldEmitters.Emitter");
			_emitterSoundField = emitterType.GetField("Sound", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingFieldException("WorldEmitters.Emitter.Sound");
			_emitterStartedField = emitterType.GetField("Started", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_worldEmittersDictField = typeof(WorldEmitters).GetField("_emitters", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_worldEmittersStopMethod = AccessTools.Method(typeof(WorldEmitters), "Stop", new Type[1] { emitterType });
			MethodInfo startMethod = AccessTools.Method(typeof(WorldEmitters), "Start", new Type[1] { emitterType }) ?? throw new MissingMethodException("WorldEmitters.Start(Emitter)");
			context.Harmony.Patch(startMethod, new HarmonyMethod(typeof(CombatAudioEngine), "WorldEmittersStartPrefix"));
			MethodInfo updateMethod = AccessTools.Method(typeof(WorldEmitters), "Update", new Type[1] { typeof(Vector3) });
			if (updateMethod != null && _worldEmittersDictField != null && _emitterStartedField != null && _worldEmittersStopMethod != null)
			{
				context.Harmony.Patch(updateMethod, new HarmonyMethod(typeof(CombatAudioEngine), "WorldEmittersUpdatePrefix"));
			}
		});
		tryPatch("WwisePlayer.PostNow (airtight Wwise hammer, emitter & lockpick firewall)", delegate
		{
			MethodInfo tryGet = AccessTools.Method(typeof(WwisePlayer), "TryGetGroupValue", new Type[3]
			{
				typeof(uint),
				typeof(ulong),
				typeof(uint).MakeByRefType()
			});
			if (tryGet != null)
			{
				try
				{
					_fnTryGetWwiseSwitch = (TryGetWwiseGroupValue)Delegate.CreateDelegate(typeof(TryGetWwiseGroupValue), tryGet);
				}
				catch (Exception ex)
				{
					Log.Error("WwisePlayer.TryGetGroupValue signature changed, switch lookup disabled: " + ex.Message);
					_fnTryGetWwiseSwitch = null;
				}
			}
			MethodInfo postNow = AccessTools.Method(typeof(WwisePlayer), "PostNow", new Type[5]
			{
				typeof(uint),
				typeof(ulong),
				typeof(double),
				typeof(uint),
				typeof(float)
			}) ?? AccessTools.Method(typeof(WwisePlayer), "PostNow", new Type[4]
			{
				typeof(uint),
				typeof(ulong),
				typeof(double),
				typeof(uint)
			}) ?? throw new MissingMethodException("WwisePlayer.PostNow(uint, ulong, double, uint[, float])");
			context.Harmony.Patch(postNow, new HarmonyMethod(typeof(CombatAudioEngine), "WwisePlayerPostNowPrefix"));
		});
		Log.Info("Dynamic Combat Audio engine ready (API 4 ModContext.Streams + AddProjectileFeed, " + CombatTechniqueEvents.Count + " combat swing event(s) indexed, streams=" + (_streams != null) + ")");
	}

	public static void SoundProfileFromPostfix(CharacterAppearance look, CharacterSoundProfile __result)
	{
		if (look == null || __result == null || __result.Animal)
		{
			return;
		}
		try
		{
			if (look.Parts == null)
			{
				return;
			}
			for (int i = 0; i < look.Parts.Count; i++)
			{
				CharacterPart characterPart = look.Parts[i];
				if (characterPart.Mode == AttachMode.Bone && characterPart.Record != null)
				{
					if (characterPart.Record.Type == FcsRecordType.Crossbow)
					{
						WeaponCache.AddOrUpdate(__result, new WeaponProfileBox
						{
							Profile = new WeaponAcousticProfile(WeaponAudioClass.Unarmed, 3f, 12f, 0f, isRanged: true),
							WeaponName = (characterPart.Record.Name ?? "Crossbow")
						});
						break;
					}
					if (characterPart.Record.Type == FcsRecordType.Weapon)
					{
						WeaponData weaponData = WeaponData.From(characterPart.Record);
						WeaponAudioClass cls = MapWeaponCategory(weaponData.SkillCategory);
						float cut = MathF.Max(0f, weaponData.CutDamageMultiplier);
						float blunt = MathF.Max(0f, weaponData.BluntDamageMultiplier);
						float sharpness = ((cut + blunt > 0.01f) ? Math.Clamp(cut / (cut + blunt), 0f, 1f) : 0.65f);
						float weightKg = ((weaponData.WeightKg > 0.1f) ? weaponData.WeightKg : WeaponAcousticProfile.FromClass(cls).WeightKg);
						float length = ((weaponData.Length > 1) ? ((float)weaponData.Length) : WeaponAcousticProfile.FromClass(cls).Length);
						WeaponSoundFamily fam = WeaponAcousticProfile.ClassifyFamily(cls, weaponData.Name, weightKg, length);
						WeaponCache.AddOrUpdate(__result, new WeaponProfileBox
						{
							Profile = new WeaponAcousticProfile(cls, weightKg, length, sharpness, false, fam),
							WeaponName = (weaponData.Name ?? fam.ToString())
						});
						break;
					}
				}
			}
		}
		catch
		{
		}
	}

	private static WeaponAudioClass MapWeaponCategory(int skillCategory)
	{
		return skillCategory switch
		{
			0 => WeaponAudioClass.Katana,
			1 => WeaponAudioClass.Sabre,
			2 => WeaponAudioClass.Blunt,
			3 => WeaponAudioClass.Heavy,
			4 => WeaponAudioClass.Hacker,
			8 => WeaponAudioClass.Polearm,
			_ => WeaponAudioClass.Unarmed,
		};
	}

	private static bool IsSwingAnimationEvent(AnimationSoundEvent ev)
	{
		if (ev == null || ev.Footstep || string.IsNullOrEmpty(ev.Event))
		{
			return false;
		}
		string text = ev.Event;
		if (CombatTechniqueEvents.Contains(text))
		{
			return true;
		}
		if (text.IndexOf("swing", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("whoosh", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("slash", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("swoosh", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		return false;
	}

	private static bool IsTownHammerEvent(AnimationSoundEvent ev)
	{
		if (ev == null)
		{
			return false;
		}
		return TownHammerFilter.IsMutedAnimEvent(ev.Event, ev.OverrideState, ev.OverrideValue);
	}

	// Always-on Wwise loop firewall: depends ONLY on On + MuteTownHammerAudio / FixLockpickAudio, never DynamicAudioOn.
	public static void CharacterSoundsSetLoopPrefix(ref CharacterLoop loop)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On)
		{
			return;
		}
		if (current.MuteTownHammerAudio && loop == CharacterLoop.Build)
		{
			loop = CharacterLoop.None;
			TownHammersMuted++;
			LastHammerMuted = "Loop:Build";
		}
		else if (current.FixLockpickAudio && loop == CharacterLoop.Unlock)
		{
			loop = CharacterLoop.None;
			LockpickSoundsFixed++;
		}
	}

	public static string GetRecentWwiseSummary()
	{
		lock (_wwiseTraceLock)
		{
			var sb = new System.Text.StringBuilder(256);
			int n = _recentWwiseRing.Length;
			bool first = true;
			for (int i = 0; i < n; i++)
			{
				string s = _recentWwiseRing[(_recentWwiseIdx + i) % n];
				if (string.IsNullOrEmpty(s))
				{
					continue;
				}
				if (!first) sb.Append(", ");
				sb.Append(s);
				first = false;
			}
			return sb.ToString();
		}
	}

	private static void RecordWwiseEvent(string label)
	{
		lock (_wwiseTraceLock)
		{
			_recentWwiseRing[_recentWwiseIdx] = label;
			_recentWwiseIdx = (_recentWwiseIdx + 1) % _recentWwiseRing.Length;
		}
	}

	// Always-on Wwise PostNow firewall: depends ONLY on On + MuteTownHammerAudio / FixLockpickAudio, never DynamicAudioOn.
	public static bool WwisePlayerPostNowPrefix(WwisePlayer __instance, uint eventId, ulong gameObject)
	{
		if (eventId == TownHammerFilter.EvFootsteps || eventId == TownHammerFilter.EvStopEmitter)
		{
			return true;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		bool muteOn = current.On && current.MuteTownHammerAudio;
		bool fixLockOn = current.On && current.FixLockpickAudio;
		try
		{
			if (TownHammerFilter.IsLockpickEvent(eventId))
			{
				string lkName = TownHammerFilter.ResolveHash(eventId);
				RecordWwiseEvent(fixLockOn ? ("MUTE:" + lkName) : lkName);
				if (fixLockOn)
				{
					LockpickSoundsFixed++;
					return false;
				}
				return true;
			}
			if (eventId == TownHammerFilter.EvBuildLoopStart)
			{
				RecordWwiseEvent(muteOn ? "MUTE:Character_Build_Loop_Start" : "Character_Build_Loop_Start");
				if (muteOn)
				{
					TownHammersMuted++;
					LastHammerMuted = "PostNow:Character_Build_Loop_Start";
					return false;
				}
				return true;
			}
			if (eventId == TownHammerFilter.EvCharacterFarm)
			{
				RecordWwiseEvent(muteOn ? "MUTE:Character_Farm" : "Character_Farm");
				if (muteOn)
				{
					TownHammersMuted++;
					LastHammerMuted = "PostNow:Character_Farm";
					return false;
				}
				return true;
			}
			if (eventId == TownHammerFilter.EvStartEmitter)
			{
				uint emVal = 0u;
				bool hasEm = _fnTryGetWwiseSwitch != null && _fnTryGetWwiseSwitch(__instance, TownHammerFilter.GrpEmitters, gameObject, out emVal);
				bool isMuted = hasEm && TownHammerFilter.IsMutedEmitterHash(emVal);
				string emName = hasEm ? TownHammerFilter.ResolveHash(emVal) : "?";
				RecordWwiseEvent((isMuted && muteOn ? "MUTE:" : "") + "Emitter:" + emName);
				if (muteOn && isMuted)
				{
					TownHammersMuted++;
					LastHammerMuted = "PostNow:Emitter:" + emName;
					return false;
				}
				return true;
			}
			if (eventId == TownHammerFilter.EvImpact)
			{
				uint impVal = 0u;
				bool hasImp = _fnTryGetWwiseSwitch != null && _fnTryGetWwiseSwitch(__instance, TownHammerFilter.GrpImpacts, gameObject, out impVal);
				bool isMuted = hasImp && TownHammerFilter.IsMutedImpactHash(impVal);
				string impName = hasImp ? TownHammerFilter.ResolveHash(impVal) : "?";
				RecordWwiseEvent((isMuted && muteOn ? "MUTE:" : "") + "Impact:" + impName);
				if (muteOn && isMuted)
				{
					TownHammersMuted++;
					LastHammerMuted = "PostNow:Impact:" + impName;
					return false;
				}
				return true;
			}
			if (eventId == TownHammerFilter.EvAttack)
			{
				uint wepVal = 0u;
				bool hasWep = _fnTryGetWwiseSwitch != null && _fnTryGetWwiseSwitch(__instance, TownHammerFilter.GrpWeapons, gameObject, out wepVal);
				bool isMuted = hasWep && TownHammerFilter.IsMutedWeaponHash(wepVal);
				if (muteOn && isMuted)
				{
					string wepName = TownHammerFilter.ResolveHash(wepVal);
					RecordWwiseEvent("MUTE:Attack:" + wepName);
					TownHammersMuted++;
					LastHammerMuted = "PostNow:Attack:" + wepName;
					return false;
				}
				return true;
			}
			RecordWwiseEvent(TownHammerFilter.ResolveHash(eventId));
		}
		catch
		{
		}
		return true;
	}

	private static bool ShouldSuppressEmitter(object e, bool retry)
	{
		if (MutedEmitters.TryGetValue(e, out _))
		{
			if (retry) EmitterRetries++;
			return true;
		}
		if (!(_emitterSoundField.GetValue(e) is AmbientSound ambient) ||
			!TownHammerFilter.IsMutedEmitter(ambient.Emitter))
		{
			return false;
		}
		var item = new MutedEmitter { Label = (retry ? "Emitter:" : "EmitterStop:") + ambient.Emitter };
		MutedEmitters.Add(e, item);
		TownHammersMuted++;
		LastHammerMuted = item.Label;
		return true;
	}

	public static bool WorldEmittersStartPrefix(object e)
	{
		if (e == null || _emitterSoundField == null)
		{
			return true;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.MuteTownHammerAudio)
		{
			return true;
		}
		try
		{
			// Never set Started on an object that Wwise did not register.
			return !ShouldSuppressEmitter(e, retry: true);
		}
		catch
		{
		}
		return true;
	}

	public static void WorldEmittersUpdatePrefix(WorldEmitters __instance)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.MuteTownHammerAudio)
		{
			if (_sweptWorld != null)
			{
				_sweptWorld = null;
				MutedEmitters.Clear();
			}
			return;
		}
		// StartPrefix intercepts subsequent starts. Only sweep existing voices on
		// world entry, re-enable, or recovery after an unsuccessful sweep.
		if (__instance == null || (_sweptWorld != null && _sweptWorld.TryGetTarget(out var world) && world == __instance))
		{
			return;
		}
		try
		{
			if (__instance.Started > 0 && _worldEmittersDictField?.GetValue(__instance) is IDictionary dict)
			{
				foreach (object em in dict.Values)
				{
					if (em == null || !(bool)_emitterStartedField.GetValue(em))
					{
						continue;
					}
					if (ShouldSuppressEmitter(em, retry: false))
					{
						_worldEmittersStopMethod.Invoke(__instance, new object[1] { em });
					}
				}
			}
			_sweptWorld = new WeakReference<WorldEmitters>(__instance);
		}
		catch (Exception ex)
		{
			LastError = "Emitter sweep: " + ex.Message;
		}
	}

	public static bool CharacterSoundsFirePrefix(object e, AnimationSoundEvent ev, float d2)
	{
		if (e == null || ev == null)
		{
			return true;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On)
		{
			return true;
		}
		// Always-on town/mining/anvil hammer event filter (even when DynamicAudioOn is off)
		if (IsTownHammerEvent(ev))
		{
			if (current.MuteTownHammerAudio)
			{
				TownHammersMuted++;
				LastHammerMuted = string.IsNullOrEmpty(ev.OverrideValue) ? ev.Event : (ev.Event + ":" + ev.OverrideValue);
				return false;
			}
			return true;
		}
		if (_streams == null || !current.DynamicAudioOn)
		{
			return true;
		}
		try
		{
			if (ev.Footstep || string.IsNullOrEmpty(ev.Event))
			{
				return true;
			}
			if (!(_entryProfileField?.GetValue(e) is CharacterSoundProfile characterSoundProfile))
			{
				return true;
			}
			if (characterSoundProfile.Animal)
			{
				if (current.CreatureAudioOn && current.CreatureAudioVolume > 0.005f && !AudioRuntime.GamePaused)
				{
					string text = ev.Event;
					if (CombatTechniqueEvents.Contains(text) || text.IndexOf("attack", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("bite", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("swing", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("claw", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("hit", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						Vector3 pos = (Vector3)_entryPosField.GetValue(e) + new Vector3(0f, 10f, 0f);
						CreatureAudioClass creature = ResolveCreatureFromName(characterSoundProfile.Voice ?? characterSoundProfile.Weapons);
						PlayCreatureInternal(pos, creature, CreatureActionKind.Attack, 1.05f, AudioRuntime.WallSeconds, bypassCooldown: false);
					}
				}
				return true;
			}
			if (!IsSwingAnimationEvent(ev))
			{
				return true;
			}
			WeaponAcousticProfile weapon;
			string label;
			if (WeaponCache.TryGetValue(characterSoundProfile, out var value))
			{
				weapon = value.Profile;
				label = value.WeaponName;
			}
			else
			{
				weapon = WeaponAcousticProfile.FromWeaponSwitch(characterSoundProfile.Weapons);
				label = (string.IsNullOrEmpty(characterSoundProfile.Weapons) ? weapon.Class.ToString() : characterSoundProfile.Weapons);
			}
			if (weapon.IsRanged)
			{
				return true;
			}
			bool isUnarmed = weapon.Class == WeaponAudioClass.Unarmed;
			Vector3 vector = (Vector3)_entryPosField.GetValue(e);
			float num = ((_entrySpeedField != null) ? ((float)_entrySpeedField.GetValue(e)) : 0f);
			Vector3 vector2 = vector + new Vector3(0f, 12f, 0f);
			LastEventSeen = ev.Event;
			float num2 = Math.Clamp(0.95f + num * 0.008f + (characterSoundProfile.Robot ? 0.08f : 0f), 0.8f, 1.35f);
			double wallSeconds = AudioRuntime.WallSeconds;
			if (AudioRuntime.GamePaused || !current.SwordSwingAudioOn)
			{
				return true;
			}
			bool played = false;
			if (isUnarmed)
			{
				played = PlaySwingInternal(vector2, weapon, "MartialArts", num2 * 1.05f, wallSeconds, bypassCooldown: false);
				return true;
			}
			if (current.ForwardStrikeOnly)
			{
				bool isForwardStroke = AudioRuntime.IsForwardStrikeEvent(vector, ev.Fraction, out var owner);
				if (isForwardStroke)
				{
					if (!AudioRuntime.WasForwardStrikeFiredRecently(vector, wallSeconds, owner))
					{
						played = PlaySwingInternal(vector2, weapon, label, num2, wallSeconds, bypassCooldown: false);
					}
					else if (current.ReplaceVanillaSwings || AudioRuntime.GameSpeed < 0.88f)
					{
						return false;
					}
				}
				else
				{
					BackDrawsReduced++;
					float backScale = current.BackDrawAudioScale;
					if (backScale > 0.02f)
					{
						played = PlaySwingInternal(vector2, weapon, label + " (draw)", num2 * 0.65f, wallSeconds, bypassCooldown: false, 0f, backScale, 0.62f);
					}
					else
					{
						return false;
					}
				}
			}
			else
			{
				played = PlaySwingInternal(vector2, weapon, label, num2, wallSeconds, bypassCooldown: false);
			}
			if (current.BattleVoicesOn && current.BattleVoiceVolume > 0.005f)
			{
				ulong charKey = ((_entryObjectField != null) ? ((ulong)_entryObjectField.GetValue(e)) : 0);
				VoiceArchetype voice = ResolveVoiceFromSoundProfile(characterSoundProfile);
				bool isHeavy = weapon.Class == WeaponAudioClass.Heavy || weapon.Class == WeaponAudioClass.Hacker;
				float effSpd = ResolveEffectiveSpeed(0f);
				float spdDiv = ((effSpd > 1f) ? MathF.Pow(effSpd, 0.48f) : 1f);
				float chance = current.BattleVoiceChance * (isHeavy ? 1.25f : 0.9f) / spdDiv;
				if (Roll01() < chance)
				{
					BattleVoiceKind kind = (((isHeavy && Roll01() < 0.22f) || Roll01() < 0.08f) ? BattleVoiceKind.BattleShout : BattleVoiceKind.AttackEffort);
					float intensity = (isHeavy ? 1.22f : num2);
					PlayBattleVoiceInternal(vector2 + new Vector3(0f, 3f, 0f), voice, charKey, kind, intensity, wallSeconds, bypassCooldown: false);
				}
			}
			if (played && (current.ReplaceVanillaSwings || AudioRuntime.GameSpeed < 0.88f))
			{
				return false;
			}
		}
		catch (Exception ex)
		{
			LastError = "FirePrefix: " + ex.Message;
		}
		return true;
	}

	public static void OnProjectileEvents(IReadOnlyList<ProjectileEvent> events)
	{
		if (events == null || events.Count == 0 || _streams == null)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.DynamicAudioOn || !current.BoltAudioOn || current.BoltAudioVolume <= 0.005f || AudioRuntime.GamePaused)
		{
			return;
		}
		double wallSeconds = AudioRuntime.WallSeconds;
		Vector3 cameraEye = AudioRuntime.CameraEye;
		float simSpd = Math.Clamp((AudioRuntime.GameSpeed > 0.05f) ? AudioRuntime.GameSpeed : 1f, 0.2f, 8f);
		for (int i = 0; i < events.Count; i++)
		{
			try
			{
				ProjectileEvent projectileEvent = events[i];
				if (projectileEvent.Change == ProjectileChange.Landed || projectileEvent.Change == ProjectileChange.Gone)
				{
					for (int j = ScheduledList.Count - 1; j >= 0; --j)
					{
						if (ScheduledList[j].FlightId == projectileEvent.Id)
							ScheduledList.RemoveAt(j);
					}
					if (projectileEvent.Change == ProjectileChange.Gone) continue;
				}
				BoltWeightClass weight = ClassifyBolt(projectileEvent.Mesh, projectileEvent.Speed);
				float speedNorm = Math.Clamp(projectileEvent.Speed / 300f, 0.55f, 1.85f);
				if (projectileEvent.Change == ProjectileChange.Fired)
				{
					// A first snapshot of an already stuck projectile reports Fired and
					// Landed together. A synthetic launch would throttle its landing.
					if (projectileEvent.Speed <= 0f || (i + 1 < events.Count &&
						events[i + 1].Id == projectileEvent.Id && events[i + 1].Change == ProjectileChange.Landed))
						continue;
					PlayBoltInternal(projectileEvent.Position, BoltAudioKind.Launch, weight, speedNorm, wallSeconds, moves: false, Vector3.Zero, bypassCooldown: false);
					if (!current.BoltFlybyOn || !(projectileEvent.Speed > 60f))
					{
						continue;
					}
					Vector3 direction = projectileEvent.Direction;
					float len = direction.Length();
					if (!(len > 0.001f))
					{
						continue;
					}
					direction /= len;
					float proj = Vector3.Dot(cameraEye - projectileEvent.Position, direction);
					float effSpd = projectileEvent.Speed * (current.GameSpeedAudioOn ? simSpd : 1f);
					float tApproach = proj / MathF.Max(20f, effSpd);
					if (tApproach > 0.015f && tApproach < 1.65f)
					{
						float perpDistSq = Vector3.DistanceSquared(projectileEvent.Position + direction * proj, cameraEye);
						float maxPerp = ((weight == BoltWeightClass.HeavyHarpoon) ? 280f : 210f);
						if (perpDistSq <= maxPerp * maxPerp)
						{
							float s = ResolveEffectiveSpeed(0f);
							float leadSec = 0.095f * GameSpeedAcoustics.BoltDurationScale(s);
							double fireAt = wallSeconds + Math.Max(0.0, tApproach - leadSec);
							Vector3 pos = projectileEvent.Position + direction * MathF.Max(0f, proj - effSpd * leadSec);
							ScheduledList.Add(new ScheduledSound
							{
								FlightId = projectileEvent.Id,
								FireAt = fireAt,
								Kind = ScheduledKind.Bolt,
								Pos = pos,
								Velocity = direction * projectileEvent.Speed,
								Moves = true,
								BoltKind = BoltAudioKind.Flyby,
								BoltWeight = weight,
								Power = speedNorm,
								SpeedOverride = 0f
							});
						}
					}
					continue;
				}
				if (projectileEvent.Change == ProjectileChange.Landed)
				{
					PlayBoltInternal(projectileEvent.Position, BoltAudioKind.Landed, weight, speedNorm, wallSeconds, moves: false, Vector3.Zero, bypassCooldown: false);
				}
			}
			catch (Exception ex)
			{
				LastError = "OnProjectileEvents: " + ex.Message;
			}
		}
	}

	private static BoltWeightClass ClassifyBolt(string mesh, float speed)
	{
		if (!string.IsNullOrEmpty(mesh))
		{
			if (mesh.IndexOf("harpoon", StringComparison.OrdinalIgnoreCase) >= 0 || mesh.IndexOf("turret", StringComparison.OrdinalIgnoreCase) >= 0 || mesh.IndexOf("heavy", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return BoltWeightClass.HeavyHarpoon;
			}
			if (mesh.IndexOf("toothpick", StringComparison.OrdinalIgnoreCase) >= 0 || mesh.IndexOf("light", StringComparison.OrdinalIgnoreCase) >= 0 || mesh.IndexOf("arrow", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return BoltWeightClass.LightArrow;
			}
		}
		if (speed >= 420f)
		{
			return BoltWeightClass.HeavyHarpoon;
		}
		if (speed > 0f && speed <= 245f)
		{
			return BoltWeightClass.LightArrow;
		}
		return BoltWeightClass.CrossbowBolt;
	}

	public static void PlayBoltHit(Vector3 pos, bool armoredOrRobot, float power, double nowSec, bool bypassCooldown = false)
	{
		if (_streams != null)
		{
			CombatAudioSettingsData current = AudioConfig.Current;
			if (current.On && current.DynamicAudioOn && current.BoltAudioOn && !(current.BoltAudioVolume <= 0.005f))
			{
				BoltAudioKind kind = (armoredOrRobot ? BoltAudioKind.ArmorDeflect : BoltAudioKind.FleshImpact);
				BoltWeightClass weight = ((!(power >= 1.45f)) ? BoltWeightClass.CrossbowBolt : BoltWeightClass.HeavyHarpoon);
				PlayBoltInternal(pos, kind, weight, Math.Clamp(power, 0.7f, 1.7f), nowSec, moves: false, Vector3.Zero, bypassCooldown);
			}
		}
	}

	public static VoiceArchetype ResolveVoiceFromSoundProfile(CharacterSoundProfile profile)
	{
		if (profile == null)
		{
			return VoiceArchetype.HumanMale;
		}
		if (profile.Robot)
		{
			return VoiceArchetype.Robot;
		}
		string text = profile.Voice ?? "";
		if (text.IndexOf("Robot", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return VoiceArchetype.Robot;
		}
		if (text.IndexOf("Hive", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return VoiceArchetype.Hive;
		}
		bool isShek = text.IndexOf("Shek", StringComparison.OrdinalIgnoreCase) >= 0;
		bool isFemale = text.IndexOf("Female", StringComparison.OrdinalIgnoreCase) >= 0;
		if (isShek)
		{
			return isFemale ? VoiceArchetype.ShekFemale : VoiceArchetype.ShekMale;
		}
		return isFemale ? VoiceArchetype.HumanFemale : VoiceArchetype.HumanMale;
	}

	public static bool TryResolveVoiceFromSnapshot(CharacterSnapshot ch, out VoiceArchetype voice)
	{
		voice = VoiceArchetype.HumanMale;
		if (ch == null || ch.Animal)
		{
			return false;
		}
		CharacterAppearance appearance = ch.Appearance;
		if (appearance != null && appearance.Race != null)
		{
			if (appearance.Animal != null)
			{
				return false;
			}
			int sounds = appearance.Race.GetInt("sounds");
			switch (sounds)
			{
			case 3:
				voice = VoiceArchetype.Robot;
				return true;
			case 2:
				voice = VoiceArchetype.Hive;
				return true;
			default:
			{
				bool female = appearance.Female;
				if (sounds == 1)
				{
					voice = (female ? VoiceArchetype.ShekFemale : VoiceArchetype.ShekMale);
					return true;
				}
				voice = (female ? VoiceArchetype.HumanFemale : VoiceArchetype.HumanMale);
				return true;
			}
			}
		}
		BodyStatus? body = ch.Body;
		if (!body.HasValue || !body.GetValueOrDefault().NeedsRobotAid)
		{
			body = ch.Body;
			if (!body.HasValue || !body.GetValueOrDefault().NeedsRepairs)
			{
				return false;
			}
		}
		voice = VoiceArchetype.Robot;
		return true;
	}

	private static float ResolveEffectiveSpeed(float speedOverride)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (speedOverride > 0.01f)
		{
			return GameSpeedAcoustics.EffectiveSpeed(speedOverride, enabled: true, MathF.Max(0.5f, current.GameSpeedAudioStrength));
		}
		return GameSpeedAcoustics.EffectiveSpeed((AudioRuntime.GameSpeed > 0.05f) ? AudioRuntime.GameSpeed : 1f, current.GameSpeedAudioOn, current.GameSpeedAudioStrength);
	}

	public static void TryPlayCharacterBattleVoice(Vector3 pos, VoiceArchetype voice, ulong charKey, BattleVoiceKind kind, float intensity, double nowSec, float chanceScale = 1f, InjuryTone tone = InjuryTone.Neutral, float raceColor = 0f)
	{
		if (_streams == null || AudioRuntime.GamePaused)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (current.On && current.DynamicAudioOn && current.BattleVoicesOn && !(current.BattleVoiceVolume <= 0.005f))
		{
			float effSpd = ResolveEffectiveSpeed(0f);
			float spdDiv = effSpd > 1f && kind < BattleVoiceKind.Knockout ? MathF.Pow(effSpd, 0.48f) : 1f;
			if (Roll01() < current.BattleVoiceChance * chanceScale / spdDiv)
			{
				PlayBattleVoiceInternal(pos, voice, charKey, kind, intensity, nowSec, bypassCooldown: false, tone: tone, raceColor: raceColor);
			}
		}
	}

	public static bool PlayTestVoice(Vector3 pos, VoiceArchetype voice, BattleVoiceKind kind, double nowSec, float speedOverride = 0f)
	{
		if (_streams == null)
		{
			return false;
		}
		return PlayBattleVoiceInternal(pos, voice, NextSeed(), kind, 1.18f, nowSec, bypassCooldown: true, speedOverride);
	}

	public static CreatureAudioClass ResolveCreatureFromName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return CreatureAudioClass.Bonedog;
		}
		if (name.IndexOf("IronSpider", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Iron Spider", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Security", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Cleanser", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return CreatureAudioClass.IronSpider;
		}
		if (name.IndexOf("Spider", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Skimmer", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return CreatureAudioClass.SkinSpider;
		}
		if (name.IndexOf("Beak", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Gutter", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Duck", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Raptor", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return CreatureAudioClass.BeakThing;
		}
		if (name.IndexOf("Bull", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Gar", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Goat", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Pack", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Leviathan", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return CreatureAudioClass.HornedBeast;
		}
		if (name.IndexOf("Gorillo", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Cage", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Turtle", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Crab", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return CreatureAudioClass.Gorillo;
		}
		return CreatureAudioClass.Bonedog;
	}

	public static bool TryResolveCreatureFromSnapshot(CharacterSnapshot ch, out CreatureAudioClass creature)
	{
		creature = CreatureAudioClass.Bonedog;
		if (ch == null)
		{
			return false;
		}
		CharacterAppearance appearance = ch.Appearance;
		if (appearance != null && appearance.Animal != null && appearance.Race != null)
		{
			string text = CharacterSounds.CreatureName(appearance.Race.GetInt("sounds"));
			creature = ResolveCreatureFromName(text + " " + appearance.Race.Name + " " + ch.Name);
			return true;
		}
		if (ch.Animal)
		{
			creature = ResolveCreatureFromName(ch.RecordId + " " + ch.Name);
			return true;
		}
		return false;
	}

	public static void PlayCreatureImpact(Vector3 pos, CreatureAudioClass creature, float intensity, double nowSec)
	{
		if (_streams != null && !AudioRuntime.GamePaused)
		{
			CombatAudioSettingsData current = AudioConfig.Current;
			if (current.On && current.DynamicAudioOn && current.CreatureAudioOn && !(current.CreatureAudioVolume <= 0.005f))
			{
				PlayCreatureInternal(pos, creature, CreatureActionKind.Impact, intensity, nowSec, bypassCooldown: false);
			}
		}
	}

	public static bool PlayTestCreature(Vector3 pos, CreatureAudioClass creature, CreatureActionKind action, double nowSec, float speedOverride = 0f)
	{
		if (_streams == null)
		{
			return false;
		}
		return PlayCreatureInternal(pos, creature, action, 1.2f, nowSec, bypassCooldown: true, speedOverride);
	}

	private static bool PlayCreatureInternal(Vector3 pos, CreatureAudioClass creature, CreatureActionKind action, float intensity, double nowSec, bool bypassCooldown, float speedOverride = 0f)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (current.CreatureAudioVolume <= 0.005f)
		{
			return false;
		}
		float reach = ((creature == CreatureAudioClass.HornedBeast) ? MathF.Min(480f, current.AudioReach * 1.15f) : current.AudioReach);
		float worldDist = 0f;
		bool isNearSquad = true;
		if (!bypassCooldown && (!AudioRuntime.IsCombatAudioInFocus(pos, reach, out worldDist, out isNearSquad) || _streams.HeardDistanceSquared(pos) > reach * reach))
		{
			return false;
		}
		float effSpd = ResolveEffectiveSpeed(speedOverride);
		double cooldownSec = (double)MathF.Max(35f, current.SwingCooldownMs * 0.9f) * 0.001 / (double)MathF.Pow(MathF.Max(0.25f, effSpd), 0.5f);
		if (!isNearSquad)
		{
			cooldownSec *= 1.6;
		}
		if (!bypassCooldown && IsAreaThrottled(RecentCreatures, pos, nowSec, cooldownSec))
		{
			return false;
		}
		if (ActiveVoiceCount >= current.MaxAudioVoices)
		{
			return false;
		}
		uint seed = NextSeed();
		float gain = Math.Clamp(current.CreatureAudioVolume, 0.05f, 2.2f);
		ProceduralCreatureCombatSynth source = new ProceduralCreatureCombatSynth(new CreatureSynthConfig(creature, action, intensity, gain, seed, effSpd));
		float fixedSpeedOverride = ((speedOverride > 0.01f) ? effSpd : 0f);
		LiveVarispeedStream stream = new LiveVarispeedStream(source, isVoice: false, effSpd, 44100, fixedSpeedOverride, bypassCooldown);
		float distAttenDb = bypassCooldown ? 0f : -Math.Clamp(worldDist / MathF.Max(40f, reach) * 6.5f, 0f, 6.5f);
		float squadTrimDb = (bypassCooldown || isNearSquad) ? 0f : -2.5f;
		float volumeDb = current.AudioVolumeDb + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd);
		ModStream modStream = _streams.Play(stream, 44100, pos, volumeDb, reach);
		if (modStream == null)
		{
			return false;
		}
		StampArea(RecentCreatures, ref _recentCreatureIdx, pos, nowSec);
		AddActiveVoice(new ActiveVoice
		{
			Stream = modStream,
			Varispeed = stream,
			IsFinished = () => stream.IsFinished,
			StartSec = nowSec,
			EndSec = nowSec + Math.Max(4.5, (double)stream.BaseDurationSeconds * 8.0),
			IsTest = bypassCooldown
		});
		TotalCreaturesPlayed++;
		LastCreatureEvent = creature.ToString() + ":" + action;
		return true;
	}

	private static bool PlayBattleVoiceInternal(Vector3 pos, VoiceArchetype voice, ulong charKey, BattleVoiceKind kind, float intensity, double nowSec, bool bypassCooldown, float speedOverride = 0f, InjuryTone tone = InjuryTone.Neutral, float raceColor = 0f)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (current.BattleVoiceVolume <= 0.005f)
		{
			return false;
		}
		float reach = MathF.Min(current.AudioReach, 380f);
		float worldDist = 0f;
		bool isNearSquad = true;
		if (!bypassCooldown && (!AudioRuntime.IsCombatAudioInFocus(pos, reach, out worldDist, out isNearSquad) || _streams.HeardDistanceSquared(pos) > reach * reach))
		{
			return false;
		}
		float effSpd = ResolveEffectiveSpeed(speedOverride);
		if (!bypassCooldown)
		{
			double globalCd = (double)current.BattleVoiceCooldownMs * 0.001 / (double)MathF.Pow(MathF.Max(0.4f, effSpd), 0.35f);
			if (!isNearSquad)
			{
				globalCd *= 1.6;
			}
			// A last cry may replace this character's grunt or KO. Limit simultaneous
			// casualties across the scene independently of routine attack efforts.
			if (kind >= BattleVoiceKind.Knockout)
			{
				bool escalated = _lastSeriousOwner == charKey && kind > _lastSeriousKind;
				if (!escalated && nowSec - _lastSeriousVoiceSec < Math.Max(0.20, globalCd * 0.55)) return false;
			}
			else if (nowSec - _lastGlobalVoiceSec < globalCd)
			{
				return false;
			}
			if (kind < BattleVoiceKind.Knockout && CharVoiceNextSec.TryGetValue(charKey, out var nextAt) && nowSec < nextAt)
			{
				return false;
			}
		}
		int priorOwnerInjuryCount = 0;
		if (!bypassCooldown && kind >= BattleVoiceKind.Knockout)
		{
			lock (VoiceLock)
			{
				for (int i = 0; i < ActiveVoicesList.Count; i++)
				{
					var previous = ActiveVoicesList[i];
					if (previous.InjuryVoice && previous.OwnerKey == charKey) priorOwnerInjuryCount++;
				}
			}
		}
		if (ActiveVoiceCount - priorOwnerInjuryCount >= current.MaxAudioVoices)
		{
			return false;
		}
		float characterPitch = CharacterPitchFromKey(charKey);
		uint seed = NextSeed();
		float gain = Math.Clamp(current.BattleVoiceVolume, 0.05f, 2.2f);
		ProceduralBattleVoiceSynth source = new ProceduralBattleVoiceSynth(new BattleVoiceConfig(voice, kind, intensity, characterPitch, gain, seed, effSpd, tone, raceColor));
		float fixedSpeedOverride = ((speedOverride > 0.01f) ? effSpd : 0f);
		LiveVarispeedStream stream = new LiveVarispeedStream(source, isVoice: true, effSpd, 44100, fixedSpeedOverride, bypassCooldown);
		float distAttenDb = bypassCooldown ? 0f : -Math.Clamp(worldDist / MathF.Max(40f, reach) * 6.5f, 0f, 6.5f);
		float squadTrimDb = (bypassCooldown || isNearSquad) ? 0f : -2.5f;
		float volumeDb = current.AudioVolumeDb + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd);
		ModStream modStream = _streams.Play(stream, 44100, pos, volumeDb, reach);
		if (modStream == null)
		{
			return false;
		}
		if (!bypassCooldown)
		{
			_lastGlobalVoiceSec = nowSec;
			if (kind >= BattleVoiceKind.Knockout)
			{
				_lastSeriousVoiceSec = nowSec;
				_lastSeriousOwner = charKey;
				_lastSeriousKind = kind;
				lock (VoiceLock)
				{
					for (int i = ActiveVoicesList.Count - 1; i >= 0; i--)
					{
						var previous = ActiveVoicesList[i];
						if (!previous.InjuryVoice || previous.OwnerKey != charKey) continue;
						_streams.Stop(previous.Stream, 0.024f);
						ActiveVoicesList.RemoveAt(i);
					}
				}
			}
			if (kind >= BattleVoiceKind.HitPain)
			{
				InjuryVoicesPlayed++;
				LastInjuryEvent = voice + ":" + kind + ":" + tone;
			}
			if (CharVoiceNextSec.Count > 256)
			{
				CharVoiceNextSec.Clear();
			}
			double charCd = ((kind is BattleVoiceKind.HitPain or BattleVoiceKind.HeavyPain) ? 0.95 : 1.55) / (double)MathF.Pow(MathF.Max(0.25f, effSpd), 0.65f);
			CharVoiceNextSec[charKey] = nowSec + charCd;
		}
		AddActiveVoice(new ActiveVoice
		{
			Stream = modStream,
			Varispeed = stream,
			IsFinished = () => stream.IsFinished,
			StartSec = nowSec,
			EndSec = nowSec + Math.Max(4.5, (double)stream.BaseDurationSeconds * 7.0),
			IsTest = bypassCooldown,
			OwnerKey = charKey,
			InjuryVoice = !bypassCooldown && kind >= BattleVoiceKind.HitPain
		});
		TotalVoicesPlayed++;
		LastVoiceEvent = voice.ToString() + ":" + kind;
		return true;
	}

	private static float CharacterPitchFromKey(ulong key)
	{
		if (key == 0L)
		{
			return 1f;
		}
		long h = (long)(key ^ (key >> 33)) * -49064778989728563L;
		float norm = (float)(ulong)((h ^ (h >>> 33)) & 0xFFFF) * 1.5258789E-05f;
		return 0.87f + norm * 0.26f;
	}

	private static float Roll01()
	{
		return (float)(NextSeed() & 0xFFFFFF) * 5.9604645E-08f;
	}

	public static void CharacterSoundsBlockedPostfix(CharacterSounds __instance, ulong key, bool attackerUnarmed, bool attackerRobot)
	{
		if (__instance == null || _streams == null || AudioRuntime.GamePaused)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.DynamicAudioOn)
		{
			return;
		}
		try
		{
			if (!(_soundsEntriesField?.GetValue(__instance) is IDictionary dictionary) || !dictionary.Contains(key))
			{
				return;
			}
			object entryObj = dictionary[key];
			if (entryObj == null)
			{
				return;
			}
			CharacterSoundProfile profile = _entryProfileField?.GetValue(entryObj) as CharacterSoundProfile;
			Vector3 pos = (Vector3)_entryPosField.GetValue(entryObj) + new Vector3(0f, 12f, 0f);
			double wallSeconds = AudioRuntime.WallSeconds;
			if (AudioRuntime.TryConsumeRecentAnimalBlock(pos, wallSeconds, out CreatureAudioClass attackerCreature))
			{
				if (current.CreatureAudioOn)
				{
					PlayCreatureInternal(pos, attackerCreature, CreatureActionKind.Impact, 1.05f, wallSeconds, bypassCooldown: false);
				}
				return;
			}
			if (profile != null && profile.Animal)
			{
				if (current.CreatureAudioOn)
				{
					PlayCreatureInternal(pos, ResolveCreatureFromName(profile.Voice ?? profile.Weapons), CreatureActionKind.Impact, 1f, wallSeconds, bypassCooldown: false);
				}
				return;
			}
			if (attackerUnarmed || !current.ClashAudioOn)
			{
				return;
			}
			WeaponSoundFamily defenderFam = WeaponSoundFamily.Katana;
			if (profile != null && WeaponCache.TryGetValue(profile, out var defBox))
			{
				defenderFam = defBox.Profile.Family;
			}
			else if (profile != null)
			{
				defenderFam = WeaponAcousticProfile.FromWeaponSwitch(profile.Weapons).Family;
			}
			PlayClash(pos, attackerRobot ? ClashStyle.RobotArc : ClashStyle.SwordParry, 1.15f, wallSeconds, bypassCooldown: false, 0f, defenderFam);
			if (current.BattleVoicesOn && profile != null)
			{
				ulong charKey = ((_entryObjectField != null) ? ((ulong)_entryObjectField.GetValue(entryObj)) : key);
				VoiceArchetype voice = ResolveVoiceFromSoundProfile(profile);
				TryPlayCharacterBattleVoice(pos + new Vector3(0f, 3f, 0f), voice, charKey, BattleVoiceKind.ParryStrain, 1.1f, wallSeconds, 0.65f);
			}
		}
		catch (Exception ex)
		{
			LastError = "BlockedPostfix: " + ex.Message;
		}
	}

	public static void PlayMeleeHit(Vector3 pos, bool isCut, float power, double nowSec)
	{
		if (_streams == null || AudioRuntime.GamePaused)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.DynamicAudioOn || !current.ClashAudioOn || current.ClashAudioVolume <= 0.005f)
		{
			return;
		}
		try
		{
			float audioReach = MathF.Min(current.AudioReach, 340f);
			if (!AudioRuntime.IsCombatAudioInFocus(pos, audioReach, out float worldDist, out bool isNearSquad) || _streams.HeardDistanceSquared(pos) > current.AudioReach * current.AudioReach)
			{
				return;
			}
			float effSpd = ResolveEffectiveSpeed(0f);
			double cooldownSec = (double)MathF.Max(30f, current.ClashCooldownMs * 0.75f) * 0.001 / (double)MathF.Pow(MathF.Max(0.25f, effSpd), 0.5f);
			if (!isNearSquad)
			{
				cooldownSec *= 1.6;
			}
			if (IsAreaThrottled(RecentClashes, pos, nowSec, cooldownSec) || ActiveVoiceCount >= current.MaxAudioVoices)
			{
				return;
			}
			CutOffNearbyLiveSwings(pos);
			uint seed = NextSeed();
			int hv = 2;
			if (isCut)
			{
				hv = (int)(seed % 4u);
				if (hv == _lastHitVariant)
				{
					hv = (hv + 1 + (int)((seed >> 8) % 3u)) % 4;
				}
				_lastHitVariant = hv;
			}
			float gain = Math.Clamp(current.ClashAudioVolume * 0.78f, 0.05f, 2f);
			AudioGenre genre = AudioGenreProfile.Parse(current.AudioGenre);
			ProceduralMeleeHitSynth source = new ProceduralMeleeHitSynth(new MeleeHitSynthConfig(isCut, power, gain, seed, effSpd, hv, genre));
			LiveVarispeedStream stream = new LiveVarispeedStream(source, isVoice: false, effSpd, 44100);
			float distAttenDb = -Math.Clamp(worldDist / MathF.Max(40f, audioReach) * 6.5f, 0f, 6.5f);
			float squadTrimDb = isNearSquad ? 0f : -2.5f;
			float volumeDb = current.AudioVolumeDb + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd);
			ModStream modStream = _streams.Play(stream, 44100, pos, volumeDb, audioReach);
			if (modStream != null)
			{
				StampArea(RecentClashes, ref _recentClashIdx, pos, nowSec);
				AddActiveVoice(new ActiveVoice
				{
					Stream = modStream,
					Varispeed = stream,
					IsFinished = () => stream.IsFinished,
					StartSec = nowSec,
					EndSec = nowSec + Math.Max(4.0, (double)stream.BaseDurationSeconds * 7.0),
					IsTest = false
				});
				TotalClashSfxPlayed++;
			}
		}
		catch (Exception ex)
		{
			LastError = "PlayMeleeHit: " + ex.Message;
		}
	}

	public static void PlayClash(Vector3 pos, ClashStyle style, float power, double nowSec, bool bypassCooldown = false, float speedOverride = 0f, WeaponSoundFamily weaponFamily = WeaponSoundFamily.Katana)
	{
		if (_streams == null)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || (!bypassCooldown && !current.DynamicAudioOn) || !current.ClashAudioOn || current.ClashAudioVolume <= 0.005f || (!bypassCooldown && AudioRuntime.GamePaused))
		{
			return;
		}
		try
		{
			float audioReach = current.AudioReach;
			float clashReach = MathF.Min(audioReach, 340f);
			float worldDist = 0f;
			bool isNearSquad = true;
			if (!bypassCooldown && (!AudioRuntime.IsCombatAudioInFocus(pos, clashReach, out worldDist, out isNearSquad) || _streams.HeardDistanceSquared(pos) > audioReach * audioReach))
			{
				return;
			}
			float effSpd = ResolveEffectiveSpeed(speedOverride);
			double cooldownSec = (double)MathF.Max(40f, current.ClashCooldownMs) * 0.001 / (double)MathF.Pow(MathF.Max(0.4f, effSpd), 0.5f);
			if (!isNearSquad)
			{
				cooldownSec *= 1.6;
			}
			if ((!bypassCooldown && IsAreaThrottled(RecentClashes, pos, nowSec, cooldownSec)) || ActiveVoiceCount >= current.MaxAudioVoices)
			{
				return;
			}
			if (!bypassCooldown)
			{
				CutOffNearbyLiveSwings(pos);
			}
			uint seed = NextSeed();
			int cv = (int)(seed % 5u);
			if (cv == _lastClashVariant)
			{
				cv = (cv + 1 + (int)((seed >> 8) % 4u)) % 5;
			}
			_lastClashVariant = cv;
			float gain = Math.Clamp(current.ClashAudioVolume * 0.94f, 0.1f, 2.0f);
			AudioGenre genre = AudioGenreProfile.Parse(current.AudioGenre);
			ProceduralClashSynth source = new ProceduralClashSynth(new ClashSynthConfig(style, power, current.SwingBrightness, gain, seed, effSpd, cv, genre, weaponFamily));
			float fixedSpeedOverride = ((speedOverride > 0.01f) ? effSpd : 0f);
			LiveVarispeedStream stream = new LiveVarispeedStream(source, isVoice: false, effSpd, 44100, fixedSpeedOverride, bypassCooldown);
			float distAttenDb = bypassCooldown ? 0f : -Math.Clamp(worldDist / MathF.Max(40f, clashReach) * 7.5f, 0f, 7.5f);
			float squadTrimDb = (bypassCooldown || isNearSquad) ? 0f : -2.5f;
			float volumeDb = Math.Clamp(current.AudioVolumeDb - 1.5f + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd), -26f, 4f);
			ModStream modStream = _streams.Play(stream, 44100, pos, volumeDb, clashReach);
			if (modStream != null)
			{
				StampArea(RecentClashes, ref _recentClashIdx, pos, nowSec);
				AddActiveVoice(new ActiveVoice
				{
					Stream = modStream,
					Varispeed = stream,
					IsFinished = () => stream.IsFinished,
					StartSec = nowSec,
					EndSec = nowSec + Math.Max(5.0, (double)stream.BaseDurationSeconds * 8.0),
					IsTest = bypassCooldown
				});
				TotalClashSfxPlayed++;
			}
		}
		catch (Exception ex)
		{
			LastError = "PlayClash: " + ex.Message;
		}
	}

	public static bool PlayTestSwing(Vector3 pos, WeaponAudioClass cls, double nowSec, float speedOverride = 0f)
	{
		if (_streams == null)
		{
			return false;
		}
		WeaponAcousticProfile weapon = WeaponAcousticProfile.FromClass(cls);
		return PlaySwingInternal(pos, weapon, cls.ToString() + " (test)", 1.12f, nowSec, bypassCooldown: true, speedOverride);
	}

	public static bool PlayTestSwing(Vector3 pos, WeaponAcousticProfile weapon, string label, double nowSec, float speedOverride = 0f)
	{
		if (_streams == null)
		{
			return false;
		}
		return PlaySwingInternal(pos, weapon, (string.IsNullOrEmpty(label) ? weapon.Family.ToString() : label) + " (test)", 1.12f, nowSec, bypassCooldown: true, speedOverride);
	}

	public static bool PlaySpeedAudition(Vector3 center, Vector3 camRight, Vector3 camForward, float testSpeed, double nowSec)
	{
		if (_streams == null)
		{
			return false;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On)
		{
			return false;
		}
		float spd = Math.Clamp(testSpeed, 0.15f, 10f);
		float durScale = 1f / MathF.Pow(spd, 0.78f);
		bool result = PlayTestSwing(center - camRight * 8f, WeaponAudioClass.Katana, nowSec, spd);
		ScheduledList.Add(new ScheduledSound
		{
			FireAt = nowSec + 0.13 * (double)durScale,
			Kind = ScheduledKind.Clash,
			Pos = center,
			ClashStyle = ClashStyle.HeavyClash,
			Power = 1.3f,
			SpeedOverride = spd
		});
		ScheduledList.Add(new ScheduledSound
		{
			FireAt = nowSec + 0.19 * (double)durScale,
			Kind = ScheduledKind.Voice,
			Pos = center + camRight * 6f,
			VoiceArchetype = VoiceArchetype.HumanMale,
			VoiceKind = BattleVoiceKind.AttackEffort,
			Power = 1.18f,
			SpeedOverride = spd
		});
		ScheduledList.Add(new ScheduledSound
		{
			FireAt = nowSec + 0.38 * (double)durScale,
			Kind = ScheduledKind.Bolt,
			Pos = center - camRight * 26f,
			Velocity = camRight * (320f * spd),
			Moves = true,
			BoltKind = BoltAudioKind.Flyby,
			BoltWeight = BoltWeightClass.CrossbowBolt,
			Power = 1.05f,
			SpeedOverride = spd
		});
		return result;
	}

	public static bool PlayMidSoundWarpAudition(Vector3 center, Vector3 camRight, double nowSec)
	{
		if (_streams == null)
		{
			return false;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || ActiveVoiceCount >= current.MaxAudioVoices)
		{
			return false;
		}
		float audioReach = current.AudioReach;
		ProceduralClashSynth source = new ProceduralClashSynth(new ClashSynthConfig(ClashStyle.HeavyClash, 1.45f, current.SwingBrightness, Math.Clamp(current.ClashAudioVolume, 0.2f, 2f), NextSeed()));
		LiveVarispeedStream stream = new LiveVarispeedStream(source, isVoice: false, 1f, 44100, 1f, ignorePause: true);
		ModStream modStream = _streams.Play(stream, 44100, center, current.AudioVolumeDb + 1f, audioReach);
		if (modStream == null)
		{
			return false;
		}
		AddActiveVoice(new ActiveVoice
		{
			Stream = modStream,
			Varispeed = stream,
			IsFinished = () => stream.IsFinished,
			StartSec = nowSec,
			EndSec = nowSec + 6.0,
			IsTest = true,
			WarpAtSec = nowSec + 0.065,
			WarpTargetSpeed = 0.25f
		});
		TotalClashSfxPlayed++;
		return true;
	}

	public static bool PlayTestBoltSequence(Vector3 center, Vector3 camRight, Vector3 camForward, BoltWeightClass weight, bool deflect, double nowSec)
	{
		if (_streams == null)
		{
			return false;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On)
		{
			return false;
		}
		float spd = weight switch
		{
			BoltWeightClass.HeavyHarpoon => 460f,
			BoltWeightClass.LightArrow => 240f,
			_ => 320f,
		};
		float speedNorm = spd / 300f;
		Vector3 pos = center - camRight * 45f;
		Vector3 pos2 = center + camRight * 45f;
		Vector3 velocity = camRight * spd;
		bool result = PlayBoltInternal(pos, BoltAudioKind.Launch, weight, speedNorm, nowSec, moves: false, Vector3.Zero, bypassCooldown: true);
		ScheduledList.Add(new ScheduledSound
		{
			FireAt = nowSec + 0.09,
			Kind = ScheduledKind.Bolt,
			Pos = center - camRight * 26f,
			Velocity = velocity,
			Moves = true,
			BoltKind = BoltAudioKind.Flyby,
			BoltWeight = weight,
			Power = speedNorm
		});
		ScheduledList.Add(new ScheduledSound
		{
			FireAt = nowSec + 0.27,
			Kind = ScheduledKind.Bolt,
			Pos = pos2,
			Velocity = Vector3.Zero,
			Moves = false,
			BoltKind = (deflect ? BoltAudioKind.ArmorDeflect : BoltAudioKind.Landed),
			BoltWeight = weight,
			Power = speedNorm
		});
		return result;
	}

	public static void ScheduleTestDuelAudio(double nowSec, Vector3 center, Vector3 camRight, Vector3 camForward)
	{
		if (_streams == null)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On)
		{
			return;
		}
		float[] times = new float[5] { 0f, 0.24f, 0.5f, 0.74f, 1.02f };
		float[] offsets = new float[5] { -7f, 5f, -3f, 8f, 0f };
		WeaponAudioClass[] weapons = new WeaponAudioClass[5]
		{
			WeaponAudioClass.Katana,
			WeaponAudioClass.Sabre,
			WeaponAudioClass.Hacker,
			WeaponAudioClass.Heavy,
			WeaponAudioClass.Katana
		};
		ClashStyle[] clashes = new ClashStyle[5]
		{
			ClashStyle.SwordParry,
			ClashStyle.HeavyClash,
			ClashStyle.SwordParry,
			ClashStyle.HeavyClash,
			ClashStyle.RobotArc
		};
		for (int i = 0; i < times.Length; i++)
		{
			Vector3 pos = center + camRight * offsets[i] + new Vector3(0f, (i % 2 == 0) ? 1.5f : (-1f), 0f);
			float swingAt = MathF.Max(0f, times[i] - 0.075f);
			if (current.SwordSwingAudioOn)
			{
				ScheduledList.Add(new ScheduledSound
				{
					FireAt = nowSec + (double)swingAt,
					Kind = ScheduledKind.Swing,
					Pos = pos,
					WeaponClass = weapons[i],
					Power = ((i == 4) ? 1.45f : 1.1f)
				});
			}
			if (current.ClashAudioOn)
			{
				ScheduledList.Add(new ScheduledSound
				{
					FireAt = nowSec + (double)times[i],
					Kind = ScheduledKind.Clash,
					Pos = pos,
					ClashStyle = clashes[i],
					Power = ((i == 4) ? 1.55f : 1.15f)
				});
			}
		}
	}

	public static void UpdateLiveClock(double nowSec)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		bool gamePaused = AudioRuntime.GamePaused;
		float simSpd = ((AudioRuntime.GameSpeed > 0.04f) ? AudioRuntime.GameSpeed : 1f);
		LiveEffectiveSpeed = GameSpeedAcoustics.EffectiveSpeed(simSpd, current.GameSpeedAudioOn, current.GameSpeedAudioStrength);
		LiveAudioPaused = gamePaused && current.GameSpeedAudioOn;
		LiveDuckGain = ((current.TtsDuckingOn && AudioRuntime.TtsSpeaking) ? MathF.Pow(10f, Math.Clamp(current.TtsDuckingDb, -30f, 0f) / 20f) : 1f);
	}

	public static void ReapAndStep(double nowSec)
	{
		if (_streams == null)
		{
			return;
		}
		float dt = ((_lastReapSec > 0.0) ? ((float)Math.Clamp(nowSec - _lastReapSec, 0.0, 0.1)) : 0.016f);
		_lastReapSec = nowSec;
		CombatAudioSettingsData current = AudioConfig.Current;
		UpdateLiveClock(nowSec);
		bool gamePaused = AudioRuntime.GamePaused;
		float simSpd = ((AudioRuntime.GameSpeed > 0.04f) ? AudioRuntime.GameSpeed : 1f);
		if (gamePaused)
		{
			if (_pausedSinceSec < 0.0)
			{
				_pausedSinceSec = nowSec;
			}
		}
		else
		{
			_pausedSinceSec = -1.0;
		}
		bool reapPaused = gamePaused && _pausedSinceSec >= 0.0 && nowSec - _pausedSinceSec > 3.0;
		float moveSpd = (gamePaused ? 0f : simSpd);
		bool gameSpeedAudioOn = current.GameSpeedAudioOn;
		for (int i = ScheduledList.Count - 1; i >= 0; i--)
		{
			ScheduledSound scheduledSound = ScheduledList[i];
			if (scheduledSound.FlightId.HasValue && (gamePaused || !current.On ||
				!current.DynamicAudioOn || !current.BoltAudioOn || !current.BoltFlybyOn))
			{
				ScheduledList.RemoveAt(i);
				continue;
			}
			if (!(nowSec < scheduledSound.FireAt))
			{
				ScheduledList.RemoveAt(i);
				if (scheduledSound.Kind == ScheduledKind.Swing)
				{
					PlayTestSwing(scheduledSound.Pos, scheduledSound.WeaponClass, nowSec, scheduledSound.SpeedOverride);
				}
				else if (scheduledSound.Kind == ScheduledKind.Clash)
				{
					PlayClash(scheduledSound.Pos, scheduledSound.ClashStyle, scheduledSound.Power, nowSec, bypassCooldown: true, scheduledSound.SpeedOverride);
				}
				else if (scheduledSound.Kind == ScheduledKind.Voice)
				{
					PlayTestVoice(scheduledSound.Pos, scheduledSound.VoiceArchetype, scheduledSound.VoiceKind, nowSec, scheduledSound.SpeedOverride);
				}
				else if (scheduledSound.Kind == ScheduledKind.Bolt)
				{
					PlayBoltInternal(scheduledSound.Pos, scheduledSound.BoltKind, scheduledSound.BoltWeight, scheduledSound.Power, nowSec, scheduledSound.Moves, scheduledSound.Velocity, bypassCooldown: !scheduledSound.FlightId.HasValue, scheduledSound.SpeedOverride);
				}
			}
		}
		lock (VoiceLock)
		{
			for (int i = ActiveVoicesList.Count - 1; i >= 0; i--)
			{
				ActiveVoice value = ActiveVoicesList[i];
				if (!value.Stream.Alive)
				{
					ActiveVoicesList.RemoveAt(i);
				}
				else
				{
					if (value.WarpAtSec > 0.0 && nowSec >= value.WarpAtSec && value.Varispeed != null)
					{
						value.Varispeed.SetDynamicOverrideSpeed(value.WarpTargetSpeed);
						value.WarpAtSec = 0.0;
						ActiveVoicesList[i] = value;
					}
					// Missing poses, culled actors and an empty snapshot can all skip
					// the normal release path. Allow a short gap between valid samples.
					if (value.LiveSwing != null && (!current.SwordSwingAudioOn ||
						(!gamePaused && nowSec - value.LastBladeSample > 0.12)))
						value.LiveSwing.Release(impactCut: false);
					if (nowSec >= value.EndSec || value.IsFinished() ||
						(!value.IsTest && (reapPaused || !current.On || !current.DynamicAudioOn)))
					{
						try
						{
							_streams.Stop(value.Stream, 0.015f);
						}
						catch
						{
						}
						ActiveVoicesList.RemoveAt(i);
					}
					else if (value.Moves)
					{
						float m = ((value.UseLiveSpeed && gameSpeedAudioOn) ? moveSpd : 1f);
						if (m > 0.001f)
						{
							value.CurrentPos += value.Velocity * (dt * m);
							ActiveVoicesList[i] = value;
							try
							{
								_streams.Move(value.Stream, value.CurrentPos);
							}
							catch
							{
							}
						}
					}
				}
			}
		}
	}

	public static void StopAll()
	{
		ScheduledList.Clear();
		CharVoiceNextSec.Clear();
		_lastSeriousVoiceSec = _lastGlobalVoiceSec = -10.0;
		InjuryVoices.Reset();
		lock (VoiceLock)
		{
			if (_streams == null)
			{
				ActiveVoicesList.Clear();
				return;
			}
			for (int i = ActiveVoicesList.Count - 1; i >= 0; i--)
			{
				try
				{
					_streams.Stop(ActiveVoicesList[i].Stream, 0.02f);
				}
				catch
				{
				}
			}
			ActiveVoicesList.Clear();
		}
	}

	public static bool StartLiveBladeSwing(ulong ownerKey, Vector3 bladeTip, WeaponAcousticProfile weapon, string label, float velNorm, double nowSec)
	{
		if (_streams == null || AudioRuntime.GamePaused)
		{
			return false;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.DynamicAudioOn || !current.SwordSwingAudioOn || current.SwingVolume <= 0.005f)
		{
			return false;
		}
		float audioReach = MathF.Min(current.AudioReach, 340f);
		if (!AudioRuntime.IsCombatAudioInFocus(bladeTip, audioReach, out float worldDist, out bool isNearSquad) || _streams.HeardDistanceSquared(bladeTip) > current.AudioReach * current.AudioReach)
		{
			SwingsCulledDistance++;
			return false;
		}
		float effSpd = ResolveEffectiveSpeed(0f);
		double cooldownSec = (double)MathF.Max(35f, current.SwingCooldownMs * 0.7f) * 0.001 / (double)MathF.Pow(MathF.Max(0.25f, effSpd), 0.5f);
		if (!isNearSquad)
		{
			cooldownSec *= 1.6;
		}
		lock (VoiceLock)
		{
			for (int i = 0; i < ActiveVoicesList.Count; i++)
			{
				ActiveVoice existing = ActiveVoicesList[i];
				if (existing.OwnerKey == ownerKey && existing.LiveSwing != null && existing.Stream.Alive)
				{
					existing.LiveSwing.Release(impactCut: false);
				}
			}
			if (IsAreaThrottled(RecentSwings, bladeTip, nowSec, cooldownSec) || ActiveVoicesList.Count >= current.MaxAudioVoices)
			{
				SwingsThrottled++;
				return false;
			}
		}
		uint seed = NextSeed();
		int arch = (int)(seed % 6u);
		if (arch == _lastLiveArchetype)
		{
			arch = (arch + 1 + (int)((seed >> 8) % 5u)) % 6;
		}
		float jitterSigned = (((seed >> 16) & 255u) / 255f * 2f - 1f) * 0.14f;
		float pitchBias = Math.Clamp((0f - _lastLivePitchBias) * 0.65f + jitterSigned * Math.Clamp(current.SwingVariation, 0.25f, 1.5f), -0.18f, 0.18f);
		float gain = Math.Clamp(current.SwingVolume, 0.02f, 2.2f);
		float bright = Math.Clamp(current.SwingBrightness, 0.35f, 1.8f);
		AudioGenre genre = AudioGenreProfile.Parse(current.AudioGenre);
		LiveBladeSwingStream stream = new LiveBladeSwingStream(weapon, bright, gain, seed, velNorm, effSpd, 44100, arch, pitchBias, genre);
		_lastLiveArchetype = stream.Archetype;
		_lastLivePitchBias = pitchBias;
		float distAttenDb = -Math.Clamp(worldDist / MathF.Max(40f, audioReach) * 7.0f, 0f, 7.0f);
		float squadTrimDb = isNearSquad ? 0f : -2.5f;
		float volumeDb = current.AudioVolumeDb + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd);
		ModStream modStream = _streams.Play(stream, 44100, bladeTip, volumeDb, audioReach);
		if (modStream == null)
		{
			return false;
		}
		lock (VoiceLock)
		{
			StampArea(RecentSwings, ref _recentSwingIdx, bladeTip, nowSec);
			ActiveVoicesList.Add(new ActiveVoice
			{
				Stream = modStream,
				CurrentPos = bladeTip,
				IsFinished = () => stream.IsFinished,
				StartSec = nowSec,
				EndSec = nowSec + 12.0,
				IsTest = false,
				LiveSwing = stream,
				OwnerKey = ownerKey,
				LastBladeSample = nowSec
			});
		}
		TotalSwingsPlayed++;
		LiveBladeSwingsPlayed++;
		LastWeaponSwing = label;
		LastSwingArchetype = "Live:" + LiveBladeSwingSynth.ArchetypeNames[stream.Archetype];
		return true;
	}

	public static bool UpdateLiveBladeSwing(ulong ownerKey, Vector3 bladeTip, float velNorm, double nowSec)
	{
		if (_streams == null || AudioRuntime.GamePaused)
		{
			return false;
		}
		lock (VoiceLock)
		{
			for (int i = ActiveVoicesList.Count - 1; i >= 0; i--)
			{
				ActiveVoice v = ActiveVoicesList[i];
				if (v.OwnerKey == ownerKey && v.LiveSwing != null && v.Stream.Alive)
				{
					v.LiveSwing.UpdateLiveBlade(velNorm, LiveEffectiveSpeed);
					v.LastBladeSample = nowSec;
					v.CurrentPos = bladeTip;
					ActiveVoicesList[i] = v;
					try
					{
						_streams.Move(v.Stream, bladeTip);
					}
					catch
					{
					}
					return true;
				}
			}
		}
		return false;
	}

	public static void ReleaseLiveBladeSwing(ulong ownerKey, bool impactCut)
	{
		lock (VoiceLock)
		{
			for (int i = ActiveVoicesList.Count - 1; i >= 0; i--)
			{
				ActiveVoice v = ActiveVoicesList[i];
				if (v.OwnerKey == ownerKey && v.LiveSwing != null)
				{
					v.LiveSwing.Release(impactCut);
				}
			}
		}
	}

	public static void CutOffNearbyLiveSwings(Vector3 impactPos)
	{
		lock (VoiceLock)
		{
			for (int i = ActiveVoicesList.Count - 1; i >= 0; i--)
			{
				ActiveVoice v = ActiveVoicesList[i];
				if (v.LiveSwing != null && Vector3.DistanceSquared(v.CurrentPos, impactPos) <= 676f)
				{
					v.LiveSwing.Release(impactCut: true);
				}
			}
		}
	}

	public static bool PlayForwardStrikeSwing(Vector3 pos, WeaponAcousticProfile weapon, string label, float energy, double nowSec)
	{
		if (_streams == null || AudioRuntime.GamePaused)
		{
			return false;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.DynamicAudioOn || !current.SwordSwingAudioOn)
		{
			return false;
		}
		return PlaySwingInternal(pos, weapon, label, energy, nowSec, bypassCooldown: false);
	}

	private static bool PlaySwingInternal(Vector3 pos, WeaponAcousticProfile weapon, string label, float energy, double nowSec, bool bypassCooldown, float speedOverride = 0f, float volumeScale = 1f, float brightnessScale = 1f)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (current.SwingVolume <= 0.005f || volumeScale <= 0.005f)
		{
			return false;
		}
		float audioReach = MathF.Min(current.AudioReach, 340f);
		float worldDist = 0f;
		bool isNearSquad = true;
		if (!bypassCooldown && (!AudioRuntime.IsCombatAudioInFocus(pos, audioReach, out worldDist, out isNearSquad) || _streams.HeardDistanceSquared(pos) > current.AudioReach * current.AudioReach))
		{
			SwingsCulledDistance++;
			return false;
		}
		float effSpd = ResolveEffectiveSpeed(speedOverride);
		double cooldownSec = (double)current.SwingCooldownMs * 0.001 / (double)MathF.Pow(MathF.Max(0.4f, effSpd), 0.5f);
		if (!isNearSquad)
		{
			cooldownSec *= 1.6;
		}
		if (!bypassCooldown && IsAreaThrottled(RecentSwings, pos, nowSec, cooldownSec))
		{
			SwingsThrottled++;
			return false;
		}
		if (ActiveVoiceCount >= current.MaxAudioVoices)
		{
			SwingsThrottled++;
			return false;
		}
		uint seed = NextSeed();
		int arch = (int)(seed % 5);
		if (arch == _lastSwingArchetype)
		{
			arch = (arch + 1 + (int)((seed >> 8) % 4)) % 5;
		}
		float pitchBias = (0f - _lastSwingPitchSigned) * 0.75f;
		float gain = Math.Clamp(current.SwingVolume * volumeScale, 0.02f, 2.2f);
		float bright = Math.Clamp(current.SwingBrightness * brightnessScale, 0.35f, 1.8f);
		AudioGenre genre = AudioGenreProfile.Parse(current.AudioGenre);
		ProceduralSwingSynth synth = new ProceduralSwingSynth(new SwingSynthConfig(weapon, energy, bright, gain, seed, current.SwingVariation, arch, pitchBias, effSpd, genre));
		float fixedSpeedOverride = ((speedOverride > 0.01f) ? effSpd : 0f);
		LiveVarispeedStream stream = new LiveVarispeedStream(synth, isVoice: false, effSpd, 44100, fixedSpeedOverride, bypassCooldown);
		float distAttenDb = bypassCooldown ? 0f : -Math.Clamp(worldDist / MathF.Max(40f, audioReach) * 7.0f, 0f, 7.0f);
		float squadTrimDb = (bypassCooldown || isNearSquad) ? 0f : -2.5f;
		float volumeDb = current.AudioVolumeDb + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd);
		ModStream modStream = _streams.Play(stream, 44100, pos, volumeDb, audioReach);
		if (modStream == null)
		{
			return false;
		}
		_lastSwingArchetype = (int)synth.Archetype;
		_lastSwingPitchSigned = synth.PitchOffsetSigned;
		StampArea(RecentSwings, ref _recentSwingIdx, pos, nowSec);
		AddActiveVoice(new ActiveVoice
		{
			Stream = modStream,
			Varispeed = stream,
			IsFinished = () => stream.IsFinished,
			StartSec = nowSec,
			EndSec = nowSec + Math.Max(4.5, (double)stream.BaseDurationSeconds * 8.0),
			IsTest = bypassCooldown
		});
		TotalSwingsPlayed++;
		LastWeaponSwing = label;
		LastSwingArchetype = synth.Archetype.ToString();
		return true;
	}

	private static bool PlayBoltInternal(Vector3 pos, BoltAudioKind kind, BoltWeightClass weight, float speedNorm, double nowSec, bool moves, Vector3 vel, bool bypassCooldown, float speedOverride = 0f)
	{
		CombatAudioSettingsData current = AudioConfig.Current;
		if (current.BoltAudioVolume <= 0.005f)
		{
			return false;
		}
		float reach = ((weight == BoltWeightClass.HeavyHarpoon) ? MathF.Min(520f, current.AudioReach * 1.2f) : MathF.Min(current.AudioReach, 380f));
		float worldDist = 0f;
		bool isNearSquad = true;
		if (!bypassCooldown && (!AudioRuntime.IsCombatAudioInFocus(pos, reach, out worldDist, out isNearSquad) || _streams.HeardDistanceSquared(pos) > reach * reach))
		{
			return false;
		}
		float effSpd = ResolveEffectiveSpeed(speedOverride);
		double cooldownSec = (double)MathF.Max(25f, current.SwingCooldownMs * 0.55f) * 0.001 / (double)MathF.Pow(MathF.Max(0.25f, effSpd), 0.5f);
		if (!isNearSquad)
		{
			cooldownSec *= 1.6;
		}
		if (!bypassCooldown && IsAreaThrottled(RecentBolts, pos, nowSec, cooldownSec))
		{
			return false;
		}
		if (ActiveVoiceCount >= current.MaxAudioVoices)
		{
			return false;
		}
		uint seed = NextSeed();
		float gain = Math.Clamp(current.BoltAudioVolume, 0.05f, 2.2f);
		ProceduralBoltSynth source = new ProceduralBoltSynth(new BoltSynthConfig(kind, weight, speedNorm, current.SwingBrightness, gain, seed, effSpd));
		float fixedSpeedOverride = ((speedOverride > 0.01f) ? effSpd : 0f);
		LiveVarispeedStream stream = new LiveVarispeedStream(source, isVoice: false, effSpd, 44100, fixedSpeedOverride, bypassCooldown);
		float distAttenDb = bypassCooldown ? 0f : -Math.Clamp(worldDist / MathF.Max(40f, reach) * 6.5f, 0f, 6.5f);
		float squadTrimDb = (bypassCooldown || isNearSquad) ? 0f : -2.5f;
		float volumeDb = current.AudioVolumeDb + distAttenDb + squadTrimDb + GameSpeedAcoustics.HighSpeedVolumeTrimDb(effSpd);
		ModStream modStream = _streams.Play(stream, 44100, pos, volumeDb, reach);
		if (modStream == null)
		{
			return false;
		}
		StampArea(RecentBolts, ref _recentBoltIdx, pos, nowSec);
		AddActiveVoice(new ActiveVoice
		{
			Stream = modStream,
			Varispeed = stream,
			IsFinished = () => stream.IsFinished,
			StartSec = nowSec,
			EndSec = nowSec + Math.Max(4.5, (double)stream.BaseDurationSeconds * 8.0),
			Moves = moves,
			CurrentPos = pos,
			Velocity = vel,
			UseLiveSpeed = (speedOverride <= 0.01f),
			IsTest = bypassCooldown
		});
		TotalBoltsPlayed++;
		LastBoltEvent = weight.ToString() + ":" + kind;
		return true;
	}

	private static bool IsAreaThrottled(AreaStamp[] ring, Vector3 pos, double nowSec, double cooldownSec)
	{
		if (cooldownSec <= 0.002)
		{
			return false;
		}
		for (int i = 0; i < ring.Length; i++)
		{
			if (!(ring[i].WallSec <= 0.0) && nowSec - ring[i].WallSec < cooldownSec && Vector3.DistanceSquared(ring[i].Pos, pos) < 784f)
			{
				return true;
			}
		}
		return false;
	}

	private static void StampArea(AreaStamp[] ring, ref int idx, Vector3 pos, double nowSec)
	{
		ring[idx] = new AreaStamp
		{
			Pos = pos,
			WallSec = nowSec
		};
		idx = (idx + 1) % ring.Length;
	}

	private static uint NextSeed()
	{
		uint seedCounter = _seedCounter;
		seedCounter ^= seedCounter << 13;
		seedCounter ^= seedCounter >> 17;
		seedCounter ^= seedCounter << 5;
		_seedCounter = ((seedCounter == 0) ? 1370092321u : seedCounter);
		return _seedCounter;
	}
}
}
