using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.Gameplay.Combat;
using Meitou.Game;
using Meitou.Game.Host;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Rendering.Particles;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Session;

namespace TimeLightCombatAudio
{
internal static class AudioRuntime
{
	private struct AnimalBlockStamp
	{
		public Vector3 Pos;

		public double WallSec;

		public CreatureAudioClass Creature;
	}

	private struct AttackTechInfo
	{
		public bool IsAttack;

		public int BlowCount;

		public float Launch0;

		public float Launch1;

		public float Launch2;

		public float Strike0;

		public float Strike1;

		public float Strike2;

		public float Stop0;

		public float Stop1;

		public float Stop2;
	}

	private struct FighterStrikeState
	{
		public int LastDef;

		public float LastFrac;

		public byte FiredMask;

		public int SeenFrame;

		public bool HasPrevBlade;

		public Vector3 PrevR;

		public double PrevWallSec;

		public float PeakSpeed;

		public bool LiveSwingActive;

		public int LiveSwingBlow;
	}

	private struct ForwardStrikeStamp
	{
		public ulong Owner;
		public Vector3 Pos;

		public double WallSec;
	}

	private sealed class CachedAppearanceWeapon
	{
		public WeaponAcousticProfile Profile;

		public string Name;
	}

	private static object _attackInfoForLib;

	private static AttackTechInfo[] _defAttackInfo;

	private static readonly Dictionary<ulong, FighterStrikeState> _fighterStates = new Dictionary<ulong, FighterStrikeState>(64);

	private static readonly ConditionalWeakTable<CharacterAppearance, CachedAppearanceWeapon> _appearanceWeapons = new ConditionalWeakTable<CharacterAppearance, CachedAppearanceWeapon>();

	private static readonly ForwardStrikeStamp[] _recentForwardStrikes = new ForwardStrikeStamp[24];

	private static int _recentForwardIdx;

	private static int _strikeScanFrame;

	private static double _lastStrikeScanSec;

	private static double _lastSpeedUpdateSec;

	private static float _measuredScanHz;

	private static ModContext _modContext;

	private static WorldSession _audioSession;

	private static long _lastTtsPollTicks;

	private static readonly SpeechSignal Speaker = new("active", 18);
	private static readonly SpeechSignal Portrait = new("on", 18);
	private static readonly SpeechSignal Dialog = new("active", 35, requireExpiry: true);

	private static double _ttsHoldUntilSec;

	public static bool TtsSpeaking { get; private set; }

	public static long ForwardStrikesFired { get; private set; }

	public static long BackDrawsBlocked3D { get; private set; }

	private static readonly Stopwatch Clock = Stopwatch.StartNew();

	private static long _lastStatusTicks;

	private static long _frameCount;

	private static Matrix4x4 _frameVp = Matrix4x4.Identity;

	private static Vector3 _frameEye = Vector3.Zero;

	private static Vector3 _frameRight = Vector3.UnitX;

	private static Vector3 _frameUp = Vector3.UnitY;

	private static Vector3 _frameForward = -Vector3.UnitZ;

	private static bool _framePrepared;

	private static object _lastHost;

	private static Type _gameHostType;

	private static FieldInfo _wfrHostField;

	private static FieldInfo _hostSessionField;

	private static FieldInfo _hostCameraField;

	private static FieldInfo _hostAnimLibField;

	private static FieldInfo _hostSceneField;

	private static FieldInfo _sceneDbField;

	private static bool _hostFieldsBound;

	private static readonly AnimalBlockStamp[] _animalBlocks = new AnimalBlockStamp[24];

	private static int _animalBlockIdx;

	private static readonly object _blockLock = new object();

	public static double WallSeconds => Clock.Elapsed.TotalSeconds;

	public static Vector3 CameraEye => _frameEye;

	public static float GameSpeed { get; private set; } = 1f;

	public static float TargetGameSpeed { get; private set; } = 1f;

	public static bool GamePaused { get; private set; }

	private static readonly Vector3[] _squadPositions = new Vector3[64];

	private static int _squadPositionCount;

	public static long AudioCulledOffFocus { get; private set; }

	public static long CombatHitsHandled { get; private set; }

	public static long AnimalBlocksHandled { get; private set; }

	public static string LastError { get; private set; }

	public static void ApplyPatches(ModContext context, Action<string, Action> tryPatch)
	{
		_modContext = context;
		Harmony harmony = context.Harmony;
		tryPatch("ParticleRenderer.Prepare (camera frustum & 120Hz blade tracking)", delegate
		{
			MethodInfo original = AccessTools.Method(typeof(ParticleRenderer), "Prepare") ?? throw new MissingMethodException("ParticleRenderer.Prepare");
			harmony.Patch(original, null, new HarmonyMethod(typeof(AudioRuntime), "ParticlePreparePostfix"));
		});
		tryPatch("GameHost.DrawFrame (clock, squad, strikes & live control)", delegate
		{
			_gameHostType = AccessTools.TypeByName("Meitou.Game.GameHost") ?? throw new MissingMemberException("Meitou.Game.GameHost");
			Type runnerType = AccessTools.TypeByName("Meitou.Game.Host.WorldFrameRunner");
			MethodInfo original = AccessTools.Method(_gameHostType, "DrawFrame", new Type[2] { typeof(int), typeof(int) })
				?? ((runnerType != null) ? AccessTools.Method(runnerType, "DrawFrame", new Type[2] { typeof(int), typeof(int) }) : null)
				?? throw new MissingMethodException("GameHost.DrawFrame(int,int)");
			harmony.Patch(original, null, new HarmonyMethod(typeof(AudioRuntime), "DrawFramePostfix"));
		});
		tryPatch("CombatSystem.Sound (animal block detector)", delegate
		{
			MethodInfo original = AccessTools.Method(typeof(CombatSystem), "Sound") ?? throw new MissingMethodException("CombatSystem.Sound");
			harmony.Patch(original, null, new HarmonyMethod(typeof(AudioRuntime), "CombatSoundPostfix"));
		});
	}

	private static bool IsRobotRace(RaceData race)
	{
		if (race == null)
		{
			return false;
		}
		if (race.HealStat == StatsEnumerated.Robotics)
		{
			return true;
		}
		string text = race.Name + " " + race.StringId;
		return text.IndexOf("skeleton", StringComparison.OrdinalIgnoreCase) >= 0 ||
		       text.IndexOf("robot", StringComparison.OrdinalIgnoreCase) >= 0 ||
		       text.IndexOf("iron spider", StringComparison.OrdinalIgnoreCase) >= 0 ||
		       text.IndexOf("security spider", StringComparison.OrdinalIgnoreCase) >= 0 ||
		       text.IndexOf("cleanser", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static bool IsOrganicAnimal(CharacterCold cold)
	{
		if (cold == null || cold.Animal == null)
		{
			return false;
		}
		return !IsRobotRace(cold.Race);
	}

	public static void CombatSoundPostfix(World world, SoundKind kind, int subject, int other, Vector3 at)
	{
		if (kind != SoundKind.Blocked || world == null)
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
			if (other < 0)
			{
				return;
			}
			CharacterCold cold = world.Characters.Cold(other);
			if (!IsOrganicAnimal(cold))
			{
				return;
			}
			CreatureAudioClass creature = CombatAudioEngine.ResolveCreatureFromName(cold.Race?.Name + " " + cold.Race?.StringId);
			double wallNow = Clock.Elapsed.TotalSeconds;
			lock (_blockLock)
			{
				_animalBlocks[_animalBlockIdx] = new AnimalBlockStamp
				{
					Pos = at,
					WallSec = wallNow,
					Creature = creature
				};
				_animalBlockIdx = (_animalBlockIdx + 1) % _animalBlocks.Length;
			}
		}
		catch
		{
		}
	}

	public static bool TryConsumeRecentAnimalBlock(Vector3 pos, double nowSec, out CreatureAudioClass creature)
	{
		creature = CreatureAudioClass.Bonedog;
		lock (_blockLock)
		{
			for (int i = 0; i < _animalBlocks.Length; i++)
			{
				AnimalBlockStamp stamp = _animalBlocks[i];
				if (stamp.WallSec <= 0.0 || nowSec - stamp.WallSec > 0.3)
				{
					continue;
				}
				float dx = stamp.Pos.X - pos.X;
				float dz = stamp.Pos.Z - pos.Z;
				if (dx * dx + dz * dz <= 196f)
				{
					creature = stamp.Creature;
					_animalBlocks[i].WallSec = 0.0;
					AnimalBlocksHandled++;
					return true;
				}
			}
		}
		return false;
	}

	public static void ParticlePreparePostfix(Matrix4x4 viewProjectionMatrix, Matrix4x4 view, Vector3 eye, float screenPixels)
	{
		if (screenPixels < 400000f)
		{
			return;
		}
		_frameVp = viewProjectionMatrix;
		_frameEye = eye;
		_frameRight = new Vector3(view.M11, view.M21, view.M31);
		_frameUp = new Vector3(view.M12, view.M22, view.M32);
		_frameForward = new Vector3(0f - view.M13, 0f - view.M23, 0f - view.M33);
		if (_frameRight.LengthSquared() > 0.0001f)
		{
			_frameRight = Vector3.Normalize(_frameRight);
		}
		if (_frameUp.LengthSquared() > 0.0001f)
		{
			_frameUp = Vector3.Normalize(_frameUp);
		}
		if (_frameForward.LengthSquared() > 0.0001f)
		{
			_frameForward = Vector3.Normalize(_frameForward);
		}
		_framePrepared = true;
		double wallNow = Clock.Elapsed.TotalSeconds;
		if (_lastHost != null && wallNow - _lastStrikeScanSec >= 0.008)
		{
			double dt = ((_lastStrikeScanSec > 0.0) ? (wallNow - _lastStrikeScanSec) : 0.016);
			if (dt > 0.004 && dt < 0.25)
			{
				float hz = 1f / (float)dt;
				_measuredScanHz = ((_measuredScanHz > 1f) ? (_measuredScanHz * 0.90f + hz * 0.10f) : hz);
			}
			UpdateGameSpeed(_lastHost, wallNow);
			UpdateForwardStrikes(_lastHost, wallNow);
		}
	}

	private static object UnwrapHost(object inst)
	{
		if (inst == null || _gameHostType == null)
		{
			return null;
		}
		if (_gameHostType.IsInstanceOfType(inst))
		{
			return inst;
		}
		if (_wfrHostField == null)
		{
			foreach (FieldInfo f in AccessTools.GetDeclaredFields(inst.GetType()))
			{
				if (f.FieldType == _gameHostType)
				{
					_wfrHostField = f;
					break;
				}
			}
		}
		return _wfrHostField?.GetValue(inst);
	}

	private static void EnsureHostFields()
	{
		if (_hostFieldsBound || _gameHostType == null)
		{
			return;
		}
		_hostFieldsBound = true;
		_hostSessionField = AccessTools.Field(_gameHostType, "Session");
		_hostCameraField = AccessTools.Field(_gameHostType, "Camera");
		_hostAnimLibField = AccessTools.Field(_gameHostType, "AnimationLibrary");
		_hostSceneField = AccessTools.Field(_gameHostType, "Scene");
		if (_hostSceneField != null)
		{
			_sceneDbField = AccessTools.Field(_hostSceneField.FieldType, "Database");
		}
	}

	private static WorldSession GetSession(object host)
	{
		if (host == null) return null;
		EnsureHostFields();
		return _hostSessionField?.GetValue(host) as WorldSession;
	}

	private static WorldCamera GetCamera(object host)
	{
		if (host == null) return null;
		EnsureHostFields();
		return _hostCameraField?.GetValue(host) as WorldCamera;
	}

	private static AnimationLibrary GetAnimLibrary(object host)
	{
		if (host == null) return null;
		EnsureHostFields();
		return _hostAnimLibField?.GetValue(host) as AnimationLibrary;
	}

	private static GameDatabase GetDatabase(object host)
	{
		if (host == null) return null;
		EnsureHostFields();
		object scene = _hostSceneField?.GetValue(host);
		return (scene != null && _sceneDbField != null) ? (_sceneDbField.GetValue(scene) as GameDatabase) : null;
	}

	public static bool IsForwardStrikeEvent(Vector3 pos, float evFraction, out ulong? owner)
	{
		owner = null;
		try
		{
			IReadOnlyList<CharacterSnapshot> chars = GetSession(_lastHost)?.CurrentSnapshot?.Characters;
			AttackTechInfo[] infos = _defAttackInfo;
			if (chars == null || infos == null)
			{
				return evFraction >= 0.25f && evFraction <= 0.72f;
			}
			float bestD2 = 64f;
			CharacterSnapshot best = null;
			for (int i = 0; i < chars.Count; i++)
			{
				CharacterSnapshot sc = chars[i];
				if (sc != null && !sc.Animal && !sc.Down)
				{
					float dx = sc.Position.X - pos.X;
					float dz = sc.Position.Z - pos.Z;
					float d2 = dx * dx + dz * dz;
					if (d2 < bestD2)
					{
						bestD2 = d2;
						best = sc;
					}
				}
			}
			if (best == null || !best.Attacking)
			{
				return false;
			}
			owner = ((ulong)(uint)best.Id.Slot << 32) | (uint)best.Id.Generation;
			for (int j = 0; j < best.Animations.Count; j++)
			{
				AnimationLayer layer = best.Animations[j];
				if ((uint)layer.Definition >= (uint)infos.Length || layer.Weight < 0.15f || layer.Length <= 0.01f)
				{
					continue;
				}
				AttackTechInfo info = infos[layer.Definition];
				if (!info.IsAttack)
				{
					continue;
				}
				float frac = Math.Clamp(layer.Time / layer.Length, 0f, 1f);
				float testFrac = ((evFraction > 0.01f) ? evFraction : frac);
				for (int b = 0; b < info.BlowCount; b++)
				{
					float launch = ((b == 0) ? info.Launch0 : ((b == 1) ? info.Launch1 : info.Launch2));
					float strikeP = ((b == 0) ? info.Strike0 : ((b == 1) ? info.Strike1 : info.Strike2));
					if (testFrac >= launch && testFrac <= strikeP + 0.04f)
					{
						return true;
					}
				}
			}
			return false;
		}
		catch
		{
			return evFraction >= 0.25f && evFraction <= 0.72f;
		}
	}

	public static bool WasForwardStrikeFiredRecently(Vector3 pos, double nowSec, ulong? owner = null)
	{
		double window = 0.18 / Math.Clamp((double)GameSpeed, 0.22, 2.0);
		for (int i = 0; i < _recentForwardStrikes.Length; i++)
		{
			ForwardStrikeStamp st = _recentForwardStrikes[i];
			if (st.WallSec > 0.0 && nowSec - st.WallSec < window &&
				(owner.HasValue ? st.Owner == owner.Value : Vector3.DistanceSquared(st.Pos, pos) < 100f))
			{
				return true;
			}
		}
		return false;
	}

	private static void EnsureAttackTechIndex(object host)
	{
		if (host == null)
		{
			return;
		}
		AnimationLibrary lib = GetAnimLibrary(host);
		GameDatabase db = GetDatabase(host);
		if (lib == null || db == null || _attackInfoForLib == lib)
		{
			return;
		}
		try
		{
			Dictionary<string, CombatTechnique> dict = new Dictionary<string, CombatTechnique>(StringComparer.Ordinal);
			foreach (GameRecord rec in db.OfType(FcsRecordType.CombatTechnique))
			{
				CombatTechnique ct = CombatTechnique.From(rec);
				if (ct != null)
				{
					dict[ct.StringId] = ct;
				}
			}
			int count = lib.Definitions.Count;
			AttackTechInfo[] arr = new AttackTechInfo[count];
			for (int i = 0; i < count; i++)
			{
				if (!dict.TryGetValue(lib.Definitions[i].Id, out var tech) || tech == null)
				{
					continue;
				}
				if (tech.IsBlock || tech.IsDodge || tech.IsStumbleDodge || tech.IsProne || tech.Animal != 0 || tech.Blows <= 0 || tech.Kinds == WeaponKinds.Unarmed)
				{
					continue;
				}
				int blows = Math.Min(tech.Blows, 3);
				AttackTechInfo info = new AttackTechInfo
				{
					IsAttack = true,
					BlowCount = blows
				};
				float hesProg = ((tech.NumFrames > 1f && tech.HesitatePoint > 0f) ? Math.Clamp(tech.HesitatePoint / tech.NumFrames, 0f, 0.85f) : 0f);
				for (int b = 0; b < blows; b++)
				{
					float strikeP = Math.Clamp(tech.StrikeProgress(b + 1), 0.12f, 0.92f);
					float stopP = Math.Clamp(tech.StopProgress(b + 1), strikeP, 0.98f);
					float minStart = ((b == 0 && hesProg > 0.02f && hesProg < strikeP) ? hesProg : MathF.Max(0.08f, strikeP - 0.12f));
					float launchP = Math.Clamp(MathF.Max(minStart, strikeP - 0.11f), 0.08f, MathF.Max(0.09f, strikeP - 0.01f));
					if (b == 0) { info.Launch0 = launchP; info.Strike0 = strikeP; info.Stop0 = stopP; }
					else if (b == 1) { info.Launch1 = launchP; info.Strike1 = strikeP; info.Stop1 = stopP; }
					else { info.Launch2 = launchP; info.Strike2 = strikeP; info.Stop2 = stopP; }
				}
				arr[i] = info;
			}
			_defAttackInfo = arr;
			_attackInfoForLib = lib;
		}
		catch (Exception ex)
		{
			LastError = "EnsureAttackTechIndex: " + ex.Message;
		}
	}

	private static CachedAppearanceWeapon ResolveWeaponFromAppearance(CharacterAppearance look)
	{
		if (look == null)
		{
			return null;
		}
		if (_appearanceWeapons.TryGetValue(look, out var cached))
		{
			return cached;
		}
		CachedAppearanceWeapon entry = new CachedAppearanceWeapon
		{
			Profile = new WeaponAcousticProfile(WeaponAudioClass.Unarmed, 1f, 5f, 0f),
			Name = "Unarmed"
		};
		try
		{
			if (look.Parts != null)
			{
				for (int i = 0; i < look.Parts.Count; i++)
				{
					CharacterPart part = look.Parts[i];
					if (part.Mode != AttachMode.Bone || part.Record == null)
					{
						continue;
					}
					if (part.Record.Type == FcsRecordType.Crossbow)
					{
						entry.Profile = new WeaponAcousticProfile(WeaponAudioClass.Unarmed, 3f, 12f, 0f, isRanged: true);
						entry.Name = part.Record.Name ?? "Crossbow";
						break;
					}
					if (part.Record.Type == FcsRecordType.Weapon)
					{
						WeaponData wd = WeaponData.From(part.Record);
						WeaponAudioClass cls = wd.SkillCategory switch
						{
							0 => WeaponAudioClass.Katana,
							1 => WeaponAudioClass.Sabre,
							2 => WeaponAudioClass.Blunt,
							3 => WeaponAudioClass.Heavy,
							4 => WeaponAudioClass.Hacker,
							8 => WeaponAudioClass.Polearm,
							_ => WeaponAudioClass.Unarmed
						};
						float cut = MathF.Max(0f, wd.CutDamageMultiplier);
						float blunt = MathF.Max(0f, wd.BluntDamageMultiplier);
						float sharp = ((cut + blunt > 0.01f) ? Math.Clamp(cut / (cut + blunt), 0f, 1f) : 0.65f);
						float wt = ((wd.WeightKg > 0.1f) ? wd.WeightKg : WeaponAcousticProfile.FromClass(cls).WeightKg);
						float len = ((wd.Length > 1) ? ((float)wd.Length) : WeaponAcousticProfile.FromClass(cls).Length);
						WeaponSoundFamily fam = WeaponAcousticProfile.ClassifyFamily(cls, wd.Name, wt, len);
						entry.Profile = new WeaponAcousticProfile(cls, wt, len, sharp, false, fam);
						entry.Name = wd.Name ?? fam.ToString();
						break;
					}
				}
			}
		}
		catch
		{
		}
		_appearanceWeapons.AddOrUpdate(look, entry);
		return entry;
	}

	private static void UpdateForwardStrikes(object host, double nowSec)
	{
		CombatAudioSettingsData cfg = AudioConfig.Current;
		if (!cfg.On || !cfg.DynamicAudioOn || !cfg.SwordSwingAudioOn || GamePaused || host == null)
		{
			return;
		}
		bool forwardOnly = cfg.ForwardStrikeOnly;
		EnsureAttackTechIndex(host);
		AttackTechInfo[] infos = _defAttackInfo;
		IReadOnlyList<CharacterSnapshot> chars = GetSession(host)?.CurrentSnapshot?.Characters;
		if (infos == null || chars == null)
		{
			return;
		}
		_strikeScanFrame++;
		_lastStrikeScanSec = nowSec;
		float maxReachSq = cfg.AudioReach * cfg.AudioReach;
		float simSpeed = Math.Clamp((GameSpeed > 0.05f) ? GameSpeed : 1f, 0.15f, 6f);
		float minSpeed = 16f;
		float minAng = 1.25f;
		for (int i = 0; i < chars.Count; i++)
		{
			CharacterSnapshot c = chars[i];
			if (c == null)
			{
				continue;
			}
			ulong key = ((ulong)(uint)c.Id.Slot << 32) | (uint)c.Id.Generation;
			if (c.Animal || c.Down || !c.WeaponDrawn || c.RangedDrawn || !c.Attacking)
			{
				if (_fighterStates.TryGetValue(key, out FighterStrikeState idleSt) && (idleSt.LiveSwingActive || idleSt.HasPrevBlade))
				{
					if (idleSt.LiveSwingActive)
					{
						CombatAudioEngine.ReleaseLiveBladeSwing(key, impactCut: false);
					}
					idleSt.LiveSwingActive = false;
					idleSt.LiveSwingBlow = -1;
					idleSt.HasPrevBlade = false;
					idleSt.PeakSpeed = 0f;
					_fighterStates[key] = idleSt;
				}
				continue;
			}
			float dx = c.Position.X - _frameEye.X;
			float dz = c.Position.Z - _frameEye.Z;
			if (dx * dx + dz * dz > maxReachSq)
			{
				continue;
			}
			int bestDef = -1;
			float bestFrac = 0f;
			float bestW = 0.14f;
			for (int l = 0; l < c.Animations.Count; l++)
			{
				AnimationLayer layer = c.Animations[l];
				if ((uint)layer.Definition >= (uint)infos.Length || layer.Length <= 0.01f || layer.Weight <= bestW)
				{
					continue;
				}
				if (infos[layer.Definition].IsAttack)
				{
					bestW = layer.Weight;
					bestDef = layer.Definition;
					bestFrac = Math.Clamp(layer.Time / layer.Length, 0f, 1f);
				}
			}
			if (bestDef < 0)
			{
				continue;
			}
			if (!_fighterStates.TryGetValue(key, out FighterStrikeState st))
			{
				st = new FighterStrikeState { LastDef = -1, LiveSwingBlow = -1 };
			}
			bool resetAnim = st.LastDef != bestDef || bestFrac < st.LastFrac - 0.18f;
			float prevFrac = resetAnim ? 0f : st.LastFrac;
			if (resetAnim)
			{
				if (st.LiveSwingActive)
				{
					CombatAudioEngine.ReleaseLiveBladeSwing(key, impactCut: false);
				}
				st.LastDef = bestDef;
				st.FiredMask = 0;
				st.PeakSpeed = 0f;
				st.LiveSwingActive = false;
				st.LiveSwingBlow = -1;
			}
			CachedAppearanceWeapon w = ResolveWeaponFromAppearance(c.Appearance);
			AttackTechInfo info = infos[bestDef];
			bool hasWeapon = w != null && !w.Profile.IsRanged && w.Profile.Class != WeaponAudioClass.Unarmed;

			// Sample EXACT 3D world-space blade hilt & tip directly from drawn weapon mesh at up to 120 Hz
			bool hasBladeSample = false;
			bool isPullBack = false;
			Vector3 bladeTip = c.Position + new Vector3(0f, 12.2f, 0f);
			Vector3 rNow = Vector3.Zero;
			float curSpeed = 0f;
			float curAngSpeed = 0f;
			if (hasWeapon && _modContext != null)
			{
				float tipY = Math.Clamp(w.Profile.Length * 0.40f, 5.2f, 14.5f);
				Vector3? tipOpt = _modContext.DrawnAt(EffectAnchor.Weapon(c.Id, new Vector3(0f, tipY, 0f)));
				Vector3? hiltOpt = _modContext.DrawnAt(EffectAnchor.Weapon(c.Id, new Vector3(0f, 1.0f, 0f)));
				if (tipOpt.HasValue && hiltOpt.HasValue)
				{
					bladeTip = tipOpt.Value;
					Vector3 torso = c.Position + new Vector3(0f, 12.2f, 0f);
					Vector3 pivot = Vector3.Lerp(torso, hiltOpt.Value, 0.45f);
					rNow = bladeTip - pivot;
					if (rNow.LengthSquared() > 9.0f)
					{
						hasBladeSample = true;
						double wallDt = nowSec - st.PrevWallSec;
						if (st.HasPrevBlade && wallDt > 0.0005 && wallDt < 0.25)
						{
							float simDt = (float)(wallDt * simSpeed);
							if (simDt > 0.001f)
							{
								float rPrevLen = st.PrevR.Length();
								float rNowLen = rNow.Length();
								float rProd = MathF.Max(1.0f, rPrevLen * rNowLen);
								float cosA = Math.Clamp(Vector3.Dot(st.PrevR, rNow) / rProd, -1f, 1f);
								float dTheta = MathF.Acos(cosA);
								curAngSpeed = dTheta / simDt;
								Vector3 tipDelta = rNow - st.PrevR;
								float tipDeltaLen = tipDelta.Length();
								float chordSpeed = tipDeltaLen / simDt;
								float arcSpeed = dTheta * 0.5f * (rPrevLen + rNowLen) / simDt;
								curSpeed = MathF.Max(chordSpeed, arcSpeed);

								// Reject backward wind-up / pull-back strokes retreating away from opponent
								// Velocity needs every sample. Direction is only consumed by
								// an active swing or a blow that has reached its launch point.
								if (forwardOnly && tipDeltaLen > 0.01f &&
									(st.LiveSwingActive ||
									 ((st.FiredMask & 1) == 0 && bestFrac >= info.Launch0) ||
									 (info.BlowCount > 1 && (st.FiredMask & 2) == 0 && bestFrac >= info.Launch1) ||
									 (info.BlowCount > 2 && (st.FiredMask & 4) == 0 && bestFrac >= info.Launch2)))
								{
									float bestOppSq = 2304f;
									Vector3 toEnemy = Vector3.Zero;
									bool hasOpponent = false;
									for (int o = 0; o < chars.Count; o++)
									{
										CharacterSnapshot opp = chars[o];
										if (opp == null || opp.Down || opp.Id.Equals(c.Id) ||
											(c.IsPlayer && opp.IsPlayer) || (c.Faction > 0 && c.Faction == opp.Faction))
										{
											continue;
										}
										float odx = opp.Position.X - c.Position.X;
										float odz = opp.Position.Z - c.Position.Z;
										float odSq = odx * odx + odz * odz;
										if (odSq > 0.25f && odSq < bestOppSq)
										{
											bestOppSq = odSq;
											toEnemy = new Vector3(odx, 0f, odz);
											hasOpponent = true;
										}
									}
									if (hasOpponent)
									{
										toEnemy = Vector3.Normalize(toEnemy);
										float fwdDot = tipDelta.X * toEnemy.X + tipDelta.Z * toEnemy.Z;
										float bladeFwd = rNow.X * toEnemy.X + rNow.Z * toEnemy.Z;
										if ((fwdDot < -0.22f * tipDeltaLen && tipDelta.Y > -0.30f * tipDeltaLen) ||
										    (bladeFwd < -0.5f && tipDelta.Y > 0.22f * tipDeltaLen))
										{
											isPullBack = true;
										}
									}
								}
							}
						}
					}
				}
			}

			if (st.LiveSwingActive)
			{
				int lb = st.LiveSwingBlow;
				float lbStrike = ((lb == 0) ? info.Strike0 : ((lb == 1) ? info.Strike1 : info.Strike2));
				float lbStop = ((lb == 0) ? info.Stop0 : ((lb == 1) ? info.Stop1 : info.Stop2));
				float liveEndFrac = forwardOnly ? MathF.Min(lbStop, lbStrike + 0.07f) : 0.96f;
				if (curSpeed > st.PeakSpeed)
				{
					st.PeakSpeed = curSpeed;
				}
				bool decelRelease = st.PeakSpeed > minSpeed && curSpeed < st.PeakSpeed * 0.42f;
				bool keepLive = hasBladeSample && !(forwardOnly && isPullBack) && !decelRelease && bestFrac <= liveEndFrac + 0.02f && curSpeed >= minSpeed * 0.35f;
				if (keepLive)
				{
					float velNorm = Math.Clamp(curSpeed / 48f, 0.15f, 1.65f);
					st.LiveSwingActive = CombatAudioEngine.UpdateLiveBladeSwing(key, bladeTip, velNorm, nowSec);
				}
				else
				{
					CombatAudioEngine.ReleaseLiveBladeSwing(key, impactCut: false);
					st.LiveSwingActive = false;
					st.LiveSwingBlow = -1;
				}
			}

			if (hasWeapon)
			{
				float fracStep = MathF.Max(0f, bestFrac - prevFrac);
				for (int b = 0; b < info.BlowCount; b++)
				{
					byte bit = (byte)(1 << b);
					if ((st.FiredMask & bit) != 0)
					{
						continue;
					}
					float launch = ((b == 0) ? info.Launch0 : ((b == 1) ? info.Launch1 : info.Launch2));
					float strikeP = ((b == 0) ? info.Strike0 : ((b == 1) ? info.Strike1 : info.Strike2));
					float stop = ((b == 0) ? info.Stop0 : ((b == 1) ? info.Stop1 : info.Stop2));
					bool inWindow = forwardOnly
						? (bestFrac >= launch && bestFrac <= strikeP + 0.02f)
						: (bestFrac >= 0.04f && bestFrac <= 0.96f);
					bool crossedWindow = forwardOnly
						? (bestFrac >= launch && prevFrac <= strikeP + 0.06f)
						: (bestFrac >= 0.04f && prevFrac <= 0.96f);
					bool launched = false;
					if (hasBladeSample)
					{
						if (forwardOnly && isPullBack && inWindow)
						{
							BackDrawsBlocked3D++;
							continue;
						}
						bool onsetFast = st.HasPrevBlade && inWindow && !(forwardOnly && isPullBack) && curSpeed >= minSpeed && curAngSpeed >= minAng;
						bool leapfrogged = crossedWindow && (!forwardOnly || bestFrac >= strikeP) && (fracStep > 0.16f || !st.HasPrevBlade || bestFrac > stop + 0.08f);
						if (onsetFast)
						{
							float initVel = Math.Clamp(curSpeed / 48f, 0.35f, 1.50f);
							launched = CombatAudioEngine.StartLiveBladeSwing(key, bladeTip, w.Profile, w.Name, initVel, nowSec);
							if (launched)
							{
								st.LiveSwingActive = true;
								st.LiveSwingBlow = b;
								st.PeakSpeed = curSpeed;
							}
						}
						else if (leapfrogged && !(forwardOnly && isPullBack))
						{
							float energy = Math.Clamp((curSpeed > 1f ? curSpeed : 48f) / 48f, 0.75f, 1.45f);
							launched = CombatAudioEngine.PlayForwardStrikeSwing(bladeTip, w.Profile, w.Name, energy, nowSec);
						}
					}
					else if (crossedWindow)
					{
						Vector3 wPos = c.Position + new Vector3(0f, 12.2f, 0f);
						launched = CombatAudioEngine.PlayForwardStrikeSwing(wPos, w.Profile, w.Name, 1.05f, nowSec);
					}
					if (launched)
					{
						st.FiredMask |= bit;
						_recentForwardStrikes[_recentForwardIdx] = new ForwardStrikeStamp { Owner = key, Pos = c.Position, WallSec = nowSec };
						_recentForwardIdx = (_recentForwardIdx + 1) % _recentForwardStrikes.Length;
						ForwardStrikesFired++;
					}
				}
			}
			if (hasBladeSample)
			{
				st.HasPrevBlade = true;
				st.PrevR = rNow;
				st.PrevWallSec = nowSec;
			}
			else
			{
				st.HasPrevBlade = false;
			}
			st.LastFrac = bestFrac;
			st.SeenFrame = _strikeScanFrame;
			_fighterStates[key] = st;
		}
		if (_fighterStates.Count != 0 && (_strikeScanFrame & 63) == 0)
		{
			List<ulong> stale = null;
			foreach (var kv in _fighterStates)
			{
				if (_strikeScanFrame - kv.Value.SeenFrame > 180)
				{
					(stale ??= new List<ulong>(16)).Add(kv.Key);
				}
			}
			if (stale != null)
			{
				for (int s = 0; s < stale.Count; s++)
				{
					CombatAudioEngine.ReleaseLiveBladeSwing(stale[s], impactCut: false);
					_fighterStates.Remove(stale[s]);
				}
			}
		}
	}

	// Each source owns its own read failure, last successful timestamp and expiry.
	private sealed class SpeechSignal
	{
		private readonly string _flag;
		private readonly double _maxAge;
		private readonly bool _requireExpiry;
		private string _path;
		private DateTime _mtime;
		private bool _active;
		private double _until;

		public SpeechSignal(string flag, double maxAge, bool requireExpiry = false)
		{
			_flag = flag;
			_maxAge = maxAge;
			_requireExpiry = requireExpiry;
		}

		public bool Read(string path, DateTime now, double unix)
		{
			try
			{
				DateTime mtime = File.GetLastWriteTimeUtc(path);
				double age = (now - mtime).TotalSeconds;
				if (age > _maxAge || age < -2)
				{
					_path = null;
					return false;
				}
				if (path != _path || mtime != _mtime)
				{
					using var doc = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8));
					var root = doc.RootElement;
					if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(_flag, out var flag) ||
						(flag.ValueKind != JsonValueKind.True && flag.ValueKind != JsonValueKind.False))
						return false;
					bool active = flag.GetBoolean();
					double until = 0;
					if (active && _requireExpiry && (!root.TryGetProperty("until", out var expiry) ||
						expiry.ValueKind != JsonValueKind.Number || !expiry.TryGetDouble(out until) ||
						!double.IsFinite(until) || until <= 0)) return false;
					_active = active;
					_until = until;
					_mtime = mtime;
					_path = path;
				}
				return _active && (!_requireExpiry || unix <= _until + 0.15);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
			{
				// Retry unchanged files on the next poll. The aggregate hold covers brief gaps.
				_path = null;
				return false;
			}
		}
	}

	private static void PollTtsSpeaking(double wallNow)
	{
		long ticks = Stopwatch.GetTimestamp();
		if (ticks - _lastTtsPollTicks < Stopwatch.Frequency / 20) return;
		_lastTtsPollTicks = ticks;
		DateTimeOffset now = DateTimeOffset.UtcNow;
		double unix = now.ToUnixTimeMilliseconds() * 0.001;
		string root = Path.GetDirectoryName(AudioConfig.LiveConfigPath) ?? "";
		bool speaker = Speaker.Read(Path.Combine(root, "lipsync", "active_speaker.json"), now.UtcDateTime, unix);
		bool portrait = Portrait.Read(Path.Combine(root, "lipsync", "live_portrait.json"), now.UtcDateTime, unix);
		bool dialog = Dialog.Read(Path.Combine(root, "timelight_tts_duck.json"), now.UtcDateTime, unix);
		if (speaker || portrait || dialog) _ttsHoldUntilSec = wallNow + 0.45;
		TtsSpeaking = wallNow < _ttsHoldUntilSec;
	}

	private static void RefreshSquadPositions(object host)
	{
		IReadOnlyList<CharacterSnapshot> chars = GetSession(host)?.CurrentSnapshot?.Characters;
		if (chars == null)
		{
			_squadPositionCount = 0;
			return;
		}
		int count = 0;
		for (int i = 0; i < chars.Count && count < _squadPositions.Length; i++)
		{
			CharacterSnapshot c = chars[i];
			if (c != null && c.IsPlayer && !c.Down)
			{
				_squadPositions[count++] = c.Position;
			}
		}
		_squadPositionCount = count;
	}

	public static bool IsCombatAudioInFocus(Vector3 pos, float maxReach, out float worldDist, out bool isNearPlayerSquad)
	{
		isNearPlayerSquad = false;
		float dSq = Vector3.DistanceSquared(pos, _frameEye);
		worldDist = MathF.Sqrt(dSq);
		if (dSq > maxReach * maxReach)
		{
			AudioCulledOffFocus++;
			return false;
		}
		CombatAudioSettingsData cfg = AudioConfig.Current;
		// 1. Living player squad vicinity (within 18.5 m of squad and 32 m of camera)
		float squadCamReach = MathF.Min(maxReach, 320f);
		if (dSq <= squadCamReach * squadCamReach)
		{
			int n = _squadPositionCount;
			for (int i = 0; i < n; i++)
			{
				Vector3 sp = _squadPositions[i];
				float dx = pos.X - sp.X;
				float dz = pos.Z - sp.Z;
				if (dx * dx + dz * dz <= 185f * 185f)
				{
					isNearPlayerSquad = true;
					return true;
				}
			}
		}
		if (cfg.PlayerSquadCombatOnly)
		{
			AudioCulledOffFocus++;
			return false;
		}
		if (!cfg.OnCameraAndSquadAudioOnly)
		{
			return true;
		}
		// 2. Center-camera frustum focus for non-squad NPC fights (within 34 m)
		float camReach = MathF.Min(maxReach, 340f);
		if (_framePrepared && dSq <= camReach * camReach)
		{
			Vector4 clip = Vector4.Transform(new Vector4(pos, 1f), _frameVp);
			if (clip.W > 0.1f)
			{
				float invW = 1f / clip.W;
				if (MathF.Abs(clip.X * invW) <= 1.04f && MathF.Abs(clip.Y * invW) <= 1.04f)
				{
					return true;
				}
			}
		}
		// 3. Immediate camera vicinity (9.5 m)
		if (dSq <= 95f * 95f)
		{
			return true;
		}
		AudioCulledOffFocus++;
		return false;
	}

	private static void UpdateGameSpeed(object host, double nowSec)
	{
		try
		{
			var session = GetSession(host ?? _lastHost);
			if (!ReferenceEquals(session, _audioSession))
			{
				if (_audioSession != null) CombatAudioEngine.StopAll();
				InjuryVoices.Reset();
				_audioSession = session;
				_fighterStates.Clear();
				Array.Clear(_recentForwardStrikes);
				_squadPositionCount = 0;
			}
			SimulationClock simClock = session?.Simulation;
			if (simClock != null)
			{
				if (GamePaused = simClock.IsPaused || simClock.Speed <= 0.001)
				{
					TargetGameSpeed = 0f;
					GameSpeed = 0f;
				}
				else
				{
					float target = (float)Math.Clamp(simClock.Speed, 0.1, 20.0);
					float achieved = (float)simClock.AchievedSpeed;
					float eff = ((achieved > 0.05f && achieved < target * 0.96f)
						? achieved
						: ((achieved > 0.05f && achieved <= target * 1.25f) ? achieved : target));
					float dt = ((_lastSpeedUpdateSec > 0.0) ? ((float)Math.Clamp(nowSec - _lastSpeedUpdateSec, 0.002, 0.1)) : 0.016f);
					_lastSpeedUpdateSec = nowSec;
					if (MathF.Abs(target - TargetGameSpeed) > 0.05f)
					{
						TargetGameSpeed = target;
						GameSpeed = target;
					}
					else
					{
						float tau = ((eff < GameSpeed) ? 0.032f : 0.065f);
						float alpha = 1f - MathF.Exp((0f - dt) / tau);
						GameSpeed += (eff - GameSpeed) * alpha;
					}
				}
			}
			PollTtsSpeaking(nowSec);
			CombatAudioEngine.UpdateLiveClock(nowSec);
		}
		catch
		{
		}
	}

	public static void DrawFramePostfix(object __instance)
	{
		_frameCount++;
		object host = UnwrapHost(__instance);
		if (host != null)
		{
			_lastHost = host;
		}
		double wallNow = Clock.Elapsed.TotalSeconds;
		UpdateGameSpeed(host ?? _lastHost, wallNow);
		RefreshSquadPositions(host ?? _lastHost);
		InjuryVoices.Update(GetSession(host ?? _lastHost)?.CurrentSnapshot, wallNow);
		if (wallNow - _lastStrikeScanSec > 0.045)
		{
			UpdateForwardStrikes(host ?? _lastHost, wallNow);
		}
		CombatAudioEngine.ReapAndStep(wallNow);
		string cmd = AudioConfig.PollLiveUpdates();
		if (!string.IsNullOrEmpty(cmd))
		{
			HandleRemoteCommand(cmd);
		}
		long timestamp = Stopwatch.GetTimestamp();
		if (timestamp - _lastStatusTicks >= Stopwatch.Frequency / 4)
		{
			_lastStatusTicks = timestamp;
			WriteLiveStatusFile();
		}
	}

	public static void OnCombatHits(IReadOnlyList<CombatHit> hits)
	{
		if (hits == null || hits.Count == 0)
		{
			return;
		}
		CombatAudioSettingsData current = AudioConfig.Current;
		if (!current.On || !current.DynamicAudioOn)
		{
			return;
		}
		double wallSeconds = Clock.Elapsed.TotalSeconds;
		IReadOnlyList<CharacterSnapshot> chars = GetSession(_lastHost)?.CurrentSnapshot?.Characters;
		for (int i = 0; i < hits.Count; i++)
		{
			CombatHit hit = hits[i];
			InjuryVoices.Record(hit, wallSeconds);
			if (hit.Source == CombatHitSource.Projectile)
			{
				float scale = MathF.Max(0f, hit.Damage.Scale);
				float dmg = (hit.Damage.Cut + hit.Damage.Blunt + hit.Damage.Pierce) * scale;
				float absorbed = hit.Absorbed.Cut + hit.Absorbed.Blunt + hit.Absorbed.Pierce;
				Vector3 pos = hit.VictimPosition + new Vector3(0f, 12.2f, 0f);
				float power = Math.Clamp(0.8f + (dmg + absorbed) / 55f, 0.7f, 1.95f);
				CombatAudioEngine.PlayBoltHit(pos, absorbed >= 10f, power, wallSeconds);
			}
			else
			{
				if (hit.Source != CombatHitSource.Melee)
				{
					continue;
				}
				CombatHitsHandled++;
				float scale = MathF.Max(0f, hit.Damage.Scale);
				float dmg = (hit.Damage.Cut + hit.Damage.Blunt + hit.Damage.Pierce) * scale;
				float absorbed = hit.Absorbed.Cut + hit.Absorbed.Blunt + hit.Absorbed.Pierce;
				Vector3 pos = hit.VictimPosition + new Vector3(0f, 12.2f, 0f);
				float power = Math.Clamp(0.75f + (dmg + absorbed) / 48f, 0.7f, 2.2f);
				bool victimRobot = false;
				bool attackerAnimal = false;
				bool victimAnimal = false;
				CharacterSnapshot victimSnap = null;
				CharacterSnapshot attackerSnap = null;
				if (chars != null)
				{
					for (int k = 0; k < chars.Count; k++)
					{
						CharacterSnapshot ch = chars[k];
						if (ch == null) continue;
						bool isVictim = ch.Id.Equals(hit.Victim);
						bool isAttacker = ch.Id.Equals(hit.Attacker);
						if (!isVictim && !isAttacker) continue;
						bool isRobot = false;
						BodyStatus? body = ch.Body;
						// A human with a damaged prosthetic still has a human voice and body.
						if (!ch.Animal && ch.Appearance?.Race is { } race)
						{
							isRobot = race.GetInt("sounds") == 3;
						}
						else if (body.HasValue && (body.GetValueOrDefault().NeedsRobotAid || body.GetValueOrDefault().NeedsRepairs))
						{
							isRobot = true;
						}
						else
						{
							string text = ch.RecordId + " " + ch.Name;
							if (text.IndexOf("skeleton", StringComparison.OrdinalIgnoreCase) >= 0 ||
							    text.IndexOf("robot", StringComparison.OrdinalIgnoreCase) >= 0 ||
							    text.IndexOf("iron spider", StringComparison.OrdinalIgnoreCase) >= 0 ||
							    text.IndexOf("security spider", StringComparison.OrdinalIgnoreCase) >= 0 ||
							    text.IndexOf("cleanser", StringComparison.OrdinalIgnoreCase) >= 0)
							{
								isRobot = true;
							}
						}
						if (isVictim)
						{
							victimSnap = ch;
							victimRobot = isRobot;
							if (ch.Animal && !isRobot) victimAnimal = true;
						}
						if (isAttacker)
						{
							attackerSnap = ch;
							if (ch.Animal && !isRobot) attackerAnimal = true;
						}
						if (victimSnap != null && attackerSnap != null) break;
					}
				}
				if (current.CreatureAudioOn)
				{
					if (attackerSnap != null && CombatAudioEngine.TryResolveCreatureFromSnapshot(attackerSnap, out var atkCreature))
					{
						CombatAudioEngine.PlayCreatureImpact(pos, atkCreature, power, wallSeconds);
					}
					else if (victimSnap != null && CombatAudioEngine.TryResolveCreatureFromSnapshot(victimSnap, out var vicCreature))
					{
						CombatAudioEngine.PlayCreatureImpact(pos, vicCreature, power * 0.9f, wallSeconds);
					}
				}
				if (attackerAnimal || victimAnimal)
				{
					continue;
				}
				WeaponSoundFamily atkFam = ResolveWeaponFromAppearance(attackerSnap?.Appearance)?.Profile.Family ?? WeaponSoundFamily.Katana;
				if (victimRobot && dmg + absorbed >= 6f)
				{
					CombatAudioEngine.PlayClash(pos, ClashStyle.RobotArc, power * 1.15f, wallSeconds, bypassCooldown: false, 0f, atkFam);
				}
				else if (absorbed >= current.ArmorMinAbsorb)
				{
					float armorPower = Math.Clamp(0.65f + absorbed / 38f, 0.65f, 1.75f);
					CombatAudioEngine.PlayClash(pos, ClashStyle.ArmorGlint, armorPower, wallSeconds, bypassCooldown: false, 0f, atkFam);
				}
				else if (dmg >= 3f)
				{
					bool isCut = hit.Damage.Cut >= hit.Damage.Blunt;
					CombatAudioEngine.PlayMeleeHit(pos, isCut, power, wallSeconds);
				}
			}
		}
	}

	public static Vector3 ComputeTestPosition()
	{
		WorldCamera cam = GetCamera(_lastHost);
		if (cam != null)
		{
			Vector3 target = cam.Target;
			target.Y += 12f;
			return target;
		}
		return _frameEye + _frameForward * 45f;
	}

	public static string TriggerTestClash(ClashStyle style = ClashStyle.HeavyClash)
	{
		Vector3 pos = ComputeTestPosition();
		CombatAudioEngine.PlayClash(pos, style, 1.35f, Clock.Elapsed.TotalSeconds, bypassCooldown: true);
		return string.Format(CultureInfo.InvariantCulture, "test {0} clash fired at ({1:0.0}, {2:0.0}, {3:0.0})", style, pos.X, pos.Y, pos.Z);
	}

	public static string TriggerTestDuel()
	{
		Vector3 pos = ComputeTestPosition();
		CombatAudioEngine.ScheduleTestDuelAudio(Clock.Elapsed.TotalSeconds, pos, _frameRight, _frameForward);
		return string.Format(CultureInfo.InvariantCulture, "5-hit sword duel audio sequence fired at ({0:0.0}, {1:0.0}, {2:0.0})", pos.X, pos.Y, pos.Z);
	}

	public static string TriggerTestSwing(WeaponAudioClass cls)
	{
		Vector3 pos = ComputeTestPosition();
		bool played = CombatAudioEngine.PlayTestSwing(pos, cls, Clock.Elapsed.TotalSeconds);
		return string.Format(CultureInfo.InvariantCulture, "test {0} swing {1} ({2}) at ({3:0.0}, {4:0.0}, {5:0.0})",
			cls.ToString().ToLowerInvariant(), played ? "played" : "skipped (no streams)", CombatAudioEngine.LastSwingArchetype, pos.X, pos.Y, pos.Z);
	}

	public static string TriggerTestSwing(WeaponAcousticProfile weapon, string label)
	{
		Vector3 pos = ComputeTestPosition();
		bool played = CombatAudioEngine.PlayTestSwing(pos, weapon, label, Clock.Elapsed.TotalSeconds);
		return string.Format(CultureInfo.InvariantCulture, "test {0} ({1}) swing {2} ({3}) at ({4:0.0}, {5:0.0}, {6:0.0})",
			weapon.Family, label, played ? "played" : "skipped (no streams)", CombatAudioEngine.LastSwingArchetype, pos.X, pos.Y, pos.Z);
	}

	public static string TriggerTestBolt(BoltWeightClass weight, bool deflect = false)
	{
		Vector3 pos = ComputeTestPosition();
		bool fired = CombatAudioEngine.PlayTestBoltSequence(pos, _frameRight, _frameForward, weight, deflect, Clock.Elapsed.TotalSeconds);
		return string.Format(CultureInfo.InvariantCulture, "test {0} {1} sequence {2} at ({3:0.0}, {4:0.0}, {5:0.0})",
			weight.ToString().ToLowerInvariant(), deflect ? "armor deflect" : "flyby", fired ? "fired" : "skipped", pos.X, pos.Y, pos.Z);
	}

	public static string TriggerTestVoice(VoiceArchetype voice, BattleVoiceKind kind)
	{
		Vector3 pos = ComputeTestPosition();
		bool played = CombatAudioEngine.PlayTestVoice(pos, voice, kind, Clock.Elapsed.TotalSeconds);
		return string.Format(CultureInfo.InvariantCulture, "test voice {0}:{1} {2} at ({3:0.0}, {4:0.0}, {5:0.0})",
			voice, kind, played ? "played" : "skipped", pos.X, pos.Y, pos.Z);
	}

	public static string TriggerSpeedAudition(float speed)
	{
		bool fired = CombatAudioEngine.PlaySpeedAudition(ComputeTestPosition(), _frameRight, _frameForward, speed, Clock.Elapsed.TotalSeconds);
		return string.Format(CultureInfo.InvariantCulture, "speed audition ({0:0.00}x) {1}", speed, fired ? "fired" : "skipped");
	}

	public static string TriggerMidSoundWarpAudition()
	{
		bool fired = CombatAudioEngine.PlayMidSoundWarpAudition(ComputeTestPosition(), _frameRight, Clock.Elapsed.TotalSeconds);
		return fired ? "mid-sound bullet-time warp audition (1.0x -> 0.25x) fired" : "skipped";
	}

	public static string TriggerTestCreature(CreatureAudioClass cls, CreatureActionKind action)
	{
		Vector3 pos = ComputeTestPosition();
		bool played = CombatAudioEngine.PlayTestCreature(pos, cls, action, Clock.Elapsed.TotalSeconds);
		return string.Format(CultureInfo.InvariantCulture, "test creature {0}:{1} {2} at ({3:0.0}, {4:0.0}, {5:0.0})",
			cls, action, played ? "played" : "skipped", pos.X, pos.Y, pos.Z);
	}

	private static void HandleRemoteCommand(string raw)
	{
		try
		{
			string text = raw.ToLowerInvariant();
			if (text.Contains("injury_"))
			{
				string action = text;
				if (text.StartsWith("{"))
				{
					using JsonDocument cmd = JsonDocument.Parse(text);
					action = cmd.RootElement.GetProperty("action").GetString();
				}
				string[] parts = action.Split('_');
				if (parts.Length == 3 && parts[0] == "injury") Commands.Run(new[] { "voice", parts[1], parts[2] });
			}
			else if (text.Contains("\"duel\"") || text == "duel") TriggerTestDuel();
			else if (text.Contains("test_robot")) TriggerTestClash(ClashStyle.RobotArc);
			else if (text.Contains("test_armor")) TriggerTestClash(ClashStyle.ArmorGlint);
			else if (text.Contains("\"test\"") || text == "test") TriggerTestClash(ClashStyle.HeavyClash);
			else if (text.Contains("swing_nodachi")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.Nodachi), "nodachi");
			else if (text.Contains("swing_wakizashi")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.WakizashiNinja), "wakizashi");
			else if (text.Contains("swing_ringed")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.RingedSabre), "ringed_sabre");
			else if (text.Contains("swing_plank")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.HeavyPlank), "plank");
			else if (text.Contains("swing_axe")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.FragmentAxe), "fragment_axe");
			else if (text.Contains("swing_staff")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.StaffWood), "staff_wood");
			else if (text.Contains("swing_jitte")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.JitteIronClub), "jitte");
			else if (text.Contains("swing_martial")) TriggerTestSwing(WeaponAcousticProfile.FromFamily(WeaponSoundFamily.MartialArts), "martial_arts");
			else if (text.Contains("swing_katana")) TriggerTestSwing(WeaponAudioClass.Katana);
			else if (text.Contains("swing_sabre")) TriggerTestSwing(WeaponAudioClass.Sabre);
			else if (text.Contains("swing_heavy")) TriggerTestSwing(WeaponAudioClass.Heavy);
			else if (text.Contains("swing_hacker")) TriggerTestSwing(WeaponAudioClass.Hacker);
			else if (text.Contains("swing_polearm")) TriggerTestSwing(WeaponAudioClass.Polearm);
			else if (text.Contains("swing_blunt")) TriggerTestSwing(WeaponAudioClass.Blunt);
			else if (text.Contains("bolt_arrow")) TriggerTestBolt(BoltWeightClass.LightArrow);
			else if (text.Contains("bolt_crossbow")) TriggerTestBolt(BoltWeightClass.CrossbowBolt);
			else if (text.Contains("bolt_harpoon")) TriggerTestBolt(BoltWeightClass.HeavyHarpoon);
			else if (text.Contains("bolt_deflect")) TriggerTestBolt(BoltWeightClass.CrossbowBolt, deflect: true);
			else if (text.Contains("voice_human_male")) TriggerTestVoice(VoiceArchetype.HumanMale, BattleVoiceKind.AttackEffort);
			else if (text.Contains("voice_human_female")) TriggerTestVoice(VoiceArchetype.HumanFemale, BattleVoiceKind.AttackEffort);
			else if (text.Contains("voice_shek_male")) TriggerTestVoice(VoiceArchetype.ShekMale, BattleVoiceKind.BattleShout);
			else if (text.Contains("voice_shek_female")) TriggerTestVoice(VoiceArchetype.ShekFemale, BattleVoiceKind.BattleShout);
			else if (text.Contains("voice_hive")) TriggerTestVoice(VoiceArchetype.Hive, BattleVoiceKind.AttackEffort);
			else if (text.Contains("voice_robot")) TriggerTestVoice(VoiceArchetype.Robot, BattleVoiceKind.ParryStrain);
			else if (text.Contains("voice_hit_male")) TriggerTestVoice(VoiceArchetype.HumanMale, BattleVoiceKind.HitPain);
			else if (text.Contains("voice_hit_female")) TriggerTestVoice(VoiceArchetype.HumanFemale, BattleVoiceKind.HitPain);
			else if (text.Contains("speed_025")) TriggerSpeedAudition(0.25f);
			else if (text.Contains("speed_warp")) TriggerMidSoundWarpAudition();
			else if (text.Contains("speed_05")) TriggerSpeedAudition(0.5f);
			else if (text.Contains("speed_10")) TriggerSpeedAudition(1f);
			else if (text.Contains("speed_20")) TriggerSpeedAudition(2f);
			else if (text.Contains("speed_50")) TriggerSpeedAudition(5f);
			else if (text.Contains("creature_bonedog")) TriggerTestCreature(CreatureAudioClass.Bonedog, CreatureActionKind.Attack);
			else if (text.Contains("creature_beak")) TriggerTestCreature(CreatureAudioClass.BeakThing, CreatureActionKind.Attack);
			else if (text.Contains("creature_horn")) TriggerTestCreature(CreatureAudioClass.HornedBeast, CreatureActionKind.Impact);
			else if (text.Contains("creature_spider")) TriggerTestCreature(CreatureAudioClass.SkinSpider, CreatureActionKind.Attack);
			else if (text.Contains("creature_ironspider")) TriggerTestCreature(CreatureAudioClass.IronSpider, CreatureActionKind.Attack);
			else if (text.Contains("creature_gorillo")) TriggerTestCreature(CreatureAudioClass.Gorillo, CreatureActionKind.Impact);
			else if (text.Contains("\"clear\"") || text == "clear") CombatAudioEngine.StopAll();
			else if (text.Contains("\"save\"") || text == "save") AudioConfig.SaveAll();
		}
		catch (Exception ex)
		{
			LastError = "HandleRemoteCommand: " + ex.Message;
		}
	}

	public static string StatusJson()
	{
		CultureInfo inv = CultureInfo.InvariantCulture;
		CombatAudioSettingsData current = AudioConfig.Current;
		StringBuilder sb = new StringBuilder(512);
		sb.Append('{');
		sb.Append("\"mod\":\"timelight-dynamic-combat-audio\",");
		sb.Append("\"version\":\"").Append(AudioConfig.Version).Append("\",");
		sb.Append("\"on\":").Append(current.On ? "true" : "false").Append(',');
		sb.Append("\"preset\":\"").Append(Escape(current.Preset)).Append("\",");
		sb.Append("\"audioGenre\":\"").Append(Escape(current.AudioGenre)).Append("\",");
		sb.Append("\"dynamicAudioOn\":").Append(current.DynamicAudioOn ? "true" : "false").Append(',');
		sb.Append("\"muteTownHammerAudio\":").Append(current.MuteTownHammerAudio ? "true" : "false").Append(',');
		sb.Append("\"fixLockpickAudio\":").Append(current.FixLockpickAudio ? "true" : "false").Append(',');
		sb.Append("\"onCamAudioOnly\":").Append(current.OnCameraAndSquadAudioOnly ? "true" : "false").Append(',');
		sb.Append("\"playerSquadCombatOnly\":").Append(current.PlayerSquadCombatOnly ? "true" : "false").Append(',');
		sb.Append("\"loadedFrom\":\"").Append(Escape(AudioConfig.LoadedFrom)).Append("\",");
		sb.Append("\"revision\":").Append(AudioConfig.Revision).Append(',');
		sb.Append("\"frames\":").Append(_frameCount).Append(',');
		sb.Append("\"gameSpeed\":").Append(GameSpeed.ToString("0.00", inv)).Append(',');
		sb.Append("\"gamePaused\":").Append(GamePaused ? "true" : "false").Append(',');
		sb.Append("\"gameSpeedAudioOn\":").Append(current.GameSpeedAudioOn ? "true" : "false").Append(',');
		sb.Append("\"audioStreamsBound\":").Append(CombatAudioEngine.StreamsBound ? "true" : "false").Append(',');
		sb.Append("\"activeAudioVoices\":").Append(CombatAudioEngine.ActiveVoiceCount).Append(',');
		sb.Append("\"totalSwingsPlayed\":").Append(CombatAudioEngine.TotalSwingsPlayed).Append(',');
		sb.Append("\"totalClashSfxPlayed\":").Append(CombatAudioEngine.TotalClashSfxPlayed).Append(',');
		sb.Append("\"totalBoltsPlayed\":").Append(CombatAudioEngine.TotalBoltsPlayed).Append(',');
		sb.Append("\"totalVoicesPlayed\":").Append(CombatAudioEngine.TotalVoicesPlayed).Append(',');
		sb.Append("\"injuryVoicesPlayed\":").Append(CombatAudioEngine.InjuryVoicesPlayed).Append(',');
		sb.Append("\"lastInjuryEvent\":\"").Append(Escape(CombatAudioEngine.LastInjuryEvent)).Append("\",");
		sb.Append("\"totalCreaturesPlayed\":").Append(CombatAudioEngine.TotalCreaturesPlayed).Append(',');
		sb.Append("\"combatHitsHandled\":").Append(CombatHitsHandled).Append(',');
		sb.Append("\"animalBlocksHandled\":").Append(AnimalBlocksHandled).Append(',');
		sb.Append("\"townHammersMuted\":").Append(CombatAudioEngine.TownHammersMuted).Append(',');
		sb.Append("\"emitterRetries\":").Append(CombatAudioEngine.EmitterRetries).Append(',');
		sb.Append("\"lockpickSoundsFixed\":").Append(CombatAudioEngine.LockpickSoundsFixed).Append(',');
		sb.Append("\"audioCulledOffFocus\":").Append(AudioCulledOffFocus).Append(',');
		sb.Append("\"forwardStrikesFired\":").Append(ForwardStrikesFired).Append(',');
		sb.Append("\"liveBladeSwings\":").Append(CombatAudioEngine.LiveBladeSwingsPlayed).Append(',');
		sb.Append("\"bladeTrackHz\":").Append(_measuredScanHz.ToString("0.0", inv)).Append(',');
		sb.Append("\"backDrawsReduced\":").Append(CombatAudioEngine.BackDrawsReduced).Append(',');
		sb.Append("\"backDrawsBlocked3D\":").Append(BackDrawsBlocked3D).Append(',');
		sb.Append("\"ttsSpeaking\":").Append(TtsSpeaking ? "true" : "false").Append(',');
		sb.Append("\"ttsDuckingOn\":").Append(current.TtsDuckingOn ? "true" : "false").Append(',');
		sb.Append("\"ttsDuckDb\":").Append(current.TtsDuckingDb.ToString("0.0", inv)).Append(',');
		sb.Append("\"liveDuckGain\":").Append(CombatAudioEngine.LiveDuckGain.ToString("0.000", inv)).Append(',');
		sb.Append("\"lastWeaponSwing\":\"").Append(Escape(CombatAudioEngine.LastWeaponSwing)).Append("\",");
		sb.Append("\"lastSwingArchetype\":\"").Append(Escape(CombatAudioEngine.LastSwingArchetype)).Append("\",");
		sb.Append("\"lastBoltEvent\":\"").Append(Escape(CombatAudioEngine.LastBoltEvent)).Append("\",");
		sb.Append("\"lastVoiceEvent\":\"").Append(Escape(CombatAudioEngine.LastVoiceEvent)).Append("\",");
		sb.Append("\"lastCreatureEvent\":\"").Append(Escape(CombatAudioEngine.LastCreatureEvent)).Append("\",");
		sb.Append("\"lastHammerMuted\":\"").Append(Escape(CombatAudioEngine.LastHammerMuted)).Append("\",");
		sb.Append("\"recentWwise\":\"").Append(Escape(CombatAudioEngine.GetRecentWwiseSummary())).Append("\",");
		sb.Append("\"audioError\":").Append((CombatAudioEngine.LastError == null) ? "null" : ("\"" + Escape(CombatAudioEngine.LastError) + "\"")).Append(',');
		sb.Append("\"error\":").Append((LastError == null) ? "null" : ("\"" + Escape(LastError) + "\""));
		sb.Append('}');
		return sb.ToString();
	}

	private static void WriteLiveStatusFile()
	{
		try
		{
			string directoryName = Path.GetDirectoryName(AudioConfig.LiveStatusPath);
			if (!string.IsNullOrEmpty(directoryName) && Directory.Exists(directoryName))
			{
				string tmp = AudioConfig.LiveStatusPath + ".tmp";
				File.WriteAllText(tmp, StatusJson(), AudioConfig.Utf8NoBom);
				File.Move(tmp, AudioConfig.LiveStatusPath, overwrite: true);
			}
		}
		catch
		{
		}
	}

	private static string Escape(string s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n")
				.Replace("\r", "");
		}
		return "";
	}
}
}
