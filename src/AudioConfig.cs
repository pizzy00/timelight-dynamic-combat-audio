using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace TimeLightCombatAudio
{
public sealed class CombatAudioSettingsData
{
	public bool On { get; set; } = true;

	public string Preset { get; set; } = "combat_balanced";

	public string AudioGenre { get; set; } = "80s_martial_arts";

	public bool DynamicAudioOn { get; set; } = true;

	public float AudioVolumeDb { get; set; } = -6f;

	public bool MuteTownHammerAudio { get; set; } = true;

	public bool FixLockpickAudio { get; set; } = true;

	public bool OnCameraAndSquadAudioOnly { get; set; } = true;

	public bool PlayerSquadCombatOnly { get; set; }

	public float AudioReach { get; set; } = 340f;

	public float SwingCooldownMs { get; set; } = 110f;

	public float ClashCooldownMs { get; set; } = 140f;

	public int MaxAudioVoices { get; set; } = 10;

	public bool SwordSwingAudioOn { get; set; } = true;

	public bool ReplaceVanillaSwings { get; set; }

	public bool ForwardStrikeOnly { get; set; } = true;

	public float BackDrawAudioScale { get; set; }

	public float SwingVolume { get; set; } = 0.85f;

	public float SwingBrightness { get; set; } = 0.95f;

	public float SwingVariation { get; set; } = 1.15f;

	public bool ClashAudioOn { get; set; } = true;

	public float ClashAudioVolume { get; set; } = 1f;

	public float ArmorMinAbsorb { get; set; } = 14f;

	public bool BoltAudioOn { get; set; } = true;

	public bool BoltFlybyOn { get; set; } = true;

	public float BoltAudioVolume { get; set; } = 0.95f;

	public bool BattleVoicesOn { get; set; } = true;

	public float BattleVoiceVolume { get; set; } = 0.85f;

	public float BattleVoiceChance { get; set; } = 0.42f;

	public float BattleVoiceCooldownMs { get; set; } = 560f;

	public bool CreatureAudioOn { get; set; } = true;

	public float CreatureAudioVolume { get; set; } = 0.95f;

	public bool GameSpeedAudioOn { get; set; } = true;

	public float GameSpeedAudioStrength { get; set; } = 1f;

	public bool TtsDuckingOn { get; set; } = true;

	public float TtsDuckingDb { get; set; } = -16f;

	public CombatAudioSettingsData Clone()
	{
		return (CombatAudioSettingsData)MemberwiseClone();
	}

	public void Clamp()
	{
		AudioGenre = AudioGenreProfile.ToKey(AudioGenreProfile.Parse(AudioGenre));
		AudioVolumeDb = Math.Clamp(AudioVolumeDb, -24f, 6f);
		AudioReach = Math.Clamp(AudioReach, 150f, 900f);
		SwingCooldownMs = Math.Clamp(SwingCooldownMs, 20f, 300f);
		ClashCooldownMs = Math.Clamp(ClashCooldownMs, 20f, 400f);
		MaxAudioVoices = Math.Clamp(MaxAudioVoices, 2, 20);
		BackDrawAudioScale = Math.Clamp(BackDrawAudioScale, 0f, 1f);
		SwingVolume = Math.Clamp(SwingVolume, 0f, 2f);
		SwingBrightness = Math.Clamp(SwingBrightness, 0.4f, 1.8f);
		SwingVariation = Math.Clamp(SwingVariation, 0f, 1.5f);
		ClashAudioVolume = Math.Clamp(ClashAudioVolume, 0f, 2f);
		ArmorMinAbsorb = Math.Clamp(ArmorMinAbsorb, 1f, 100f);
		BoltAudioVolume = Math.Clamp(BoltAudioVolume, 0f, 2f);
		BattleVoiceVolume = Math.Clamp(BattleVoiceVolume, 0f, 2f);
		BattleVoiceChance = Math.Clamp(BattleVoiceChance, 0f, 1f);
		BattleVoiceCooldownMs = Math.Clamp(BattleVoiceCooldownMs, 150f, 2000f);
		CreatureAudioVolume = Math.Clamp(CreatureAudioVolume, 0f, 2f);
		GameSpeedAudioStrength = Math.Clamp(GameSpeedAudioStrength, 0f, 1.5f);
		TtsDuckingDb = Math.Clamp(TtsDuckingDb, -30f, 0f);
	}
}

internal static class AudioConfig
{
	public const string Version = "1.4.1";

	public const string FileName = "timelight-combat-audio.json";

	public const string StatusFileName = "timelight_combat_audio_status.json";

	public const string CmdFileName = "timelight_combat_audio_cmd.json";

	private const string LinuxCtlDir = "/tmp/meitou-ctl";

	public static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

	private static readonly object Sync = new object();

	private static DateTime _lastLiveMtime = DateTime.MinValue;

	private static DateTime _lastModMtime = DateTime.MinValue;

	private static DateTime _lastCmdMtime = DateTime.MinValue;

	private static long _lastPollTicks;

	public static readonly string[] PresetNames = new string[4] { "combat_balanced", "cinematic_duel", "subtle_immersive", "firewall_only" };

	public static readonly string[] GenreNames = new string[5] { "80s_martial_arts", "90s_american_ninja", "realistic", "samurai_kurosawa", "anime_hyper" };

	public static string LiveConfigPath => ResolveLivePath("timelight_combat_audio.json", FileName, "COMBAT_AUDIO_LIVE_CONFIG");

	public static string LiveStatusPath => ResolveLivePath(StatusFileName, StatusFileName, "COMBAT_AUDIO_LIVE_STATUS");

	public static string LiveCmdPath => ResolveLivePath(CmdFileName, CmdFileName, "COMBAT_AUDIO_LIVE_CMD");

	public static CombatAudioSettingsData Current { get; private set; } = BuildPreset("combat_balanced");

	public static string ModFolder { get; set; } = "";

	public static string LoadedFrom { get; private set; } = "default";

	public static long Revision { get; private set; }

	private static string ResolveLivePath(string ctlName, string modName, string variable)
	{
		try
		{
			string path = Environment.GetEnvironmentVariable(variable);
			if (!string.IsNullOrWhiteSpace(path)) return Path.GetFullPath(path);
			if (!OperatingSystem.IsWindows() && Directory.Exists(LinuxCtlDir))
			{
				return Path.Combine(LinuxCtlDir, ctlName);
			}
		}
		catch
		{
		}
		if (!string.IsNullOrEmpty(ModFolder))
		{
			return Path.Combine(ModFolder, modName);
		}
		return modName;
	}

	public static CombatAudioSettingsData BuildPreset(string name)
	{
		string text = (name ?? "combat_balanced").Trim().ToLowerInvariant();
		CombatAudioSettingsData data = new CombatAudioSettingsData
		{
			Preset = text
		};
		switch (text)
		{
		case "cinematic_duel":
			data.AudioVolumeDb = -3f;
			data.ReplaceVanillaSwings = true;
			data.SwingVolume = 0.98f;
			data.ClashAudioVolume = 1.25f;
			data.BackDrawAudioScale = 0.0f;
			data.BattleVoiceChance = 0.55f;
			data.SwingCooldownMs = 85f;
			data.ClashCooldownMs = 105f;
			break;
		case "subtle_immersive":
			data.AudioVolumeDb = -9f;
			data.SwingVolume = 0.72f;
			data.ClashAudioVolume = 0.80f;
			data.BoltAudioVolume = 0.78f;
			data.BattleVoiceVolume = 0.65f;
			data.BattleVoiceChance = 0.30f;
			data.CreatureAudioVolume = 0.75f;
			break;
		case "firewall_only":
			data.On = true;
			data.DynamicAudioOn = false;
			data.MuteTownHammerAudio = true;
			data.FixLockpickAudio = true;
			break;
		case "combat_balanced":
			break;
		default:
			data.Preset = "combat_balanced";
			break;
		}
		data.Clamp();
		return data;
	}

	public static bool IsPreset(string name) => Array.Exists(PresetNames,
		x => string.Equals(x, name?.Trim(), StringComparison.OrdinalIgnoreCase));

	public static void ApplyPreset(string name)
	{
		lock (Sync)
		{
			string curGenre = Current?.AudioGenre ?? "80s_martial_arts";
			CombatAudioSettingsData next = BuildPreset(name);
			next.AudioGenre = curGenre;
			next.Clamp();
			Current = next;
			Revision++;
		}
	}

	public static void ApplyGenre(string genreName)
	{
		string normalized = AudioGenreProfile.ToKey(AudioGenreProfile.Parse(genreName));
		lock (Sync)
		{
			CombatAudioSettingsData next = Current.Clone();
			next.AudioGenre = normalized;
			next.Clamp();
			Current = next;
			Revision++;
		}
	}

	public static void Replace(CombatAudioSettingsData data, string source)
	{
		if (data == null)
		{
			return;
		}
		data.Clamp();
		lock (Sync)
		{
			Current = data;
			LoadedFrom = source;
			Revision++;
		}
	}

	public static CombatAudioSettingsData Snapshot()
	{
		lock (Sync)
		{
			return Current.Clone();
		}
	}

	public static void Initialize(string modFolder)
	{
		ModFolder = modFolder ?? "";
		string modCfg = (string.IsNullOrEmpty(ModFolder) ? "" : Path.Combine(ModFolder, FileName));
		if (!TryLoadFile(LiveConfigPath, "live") && !string.IsNullOrEmpty(modCfg))
		{
			TryLoadFile(modCfg, "mod");
		}
		try
		{
			string directoryName = Path.GetDirectoryName(LiveConfigPath);
			if (!string.IsNullOrEmpty(directoryName) && Directory.Exists(directoryName) && !File.Exists(LiveConfigPath))
			{
				SaveFile(LiveConfigPath);
			}
		}
		catch
		{
		}
	}

	public static bool TryLoadFile(string path, string tag)
	{
		try
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return false;
			}
			string text = File.ReadAllText(path, Encoding.UTF8);
			if (string.IsNullOrWhiteSpace(text))
			{
				return false;
			}
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true,
				ReadCommentHandling = JsonCommentHandling.Skip,
				AllowTrailingCommas = true
			};
			CombatAudioSettingsData data = JsonSerializer.Deserialize<CombatAudioSettingsData>(text, options);
			if (data == null)
			{
				return false;
			}
			data.Clamp();
			lock (Sync)
			{
				Current = data;
				LoadedFrom = tag;
				Revision++;
			}
			DateTime mtime = File.GetLastWriteTimeUtc(path);
			if (path == LiveConfigPath)
			{
				_lastLiveMtime = mtime;
			}
			else
			{
				_lastModMtime = mtime;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Error("config load failed (" + path + "): " + ex.Message);
			return false;
		}
	}

	public static bool SaveFile(string path)
	{
		try
		{
			if (string.IsNullOrEmpty(path))
			{
				return false;
			}
			string directoryName = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			string contents = JsonSerializer.Serialize(Snapshot(), new JsonSerializerOptions
			{
				WriteIndented = true
			});
			string tmp = path + ".tmp";
			File.WriteAllText(tmp, contents, Utf8NoBom);
			File.Move(tmp, path, overwrite: true);
			DateTime mtime = File.GetLastWriteTimeUtc(path);
			if (path == LiveConfigPath)
			{
				_lastLiveMtime = mtime;
			}
			else
			{
				_lastModMtime = mtime;
			}
			return true;
		}
		catch (Exception ex)
		{
			Log.Error("config save failed (" + path + "): " + ex.Message);
			return false;
		}
	}

	public static void SaveAll()
	{
		string live = LiveConfigPath;
		if (!string.IsNullOrEmpty(ModFolder))
		{
			string mod = Path.Combine(ModFolder, FileName);
			SaveFile(mod);
			if (string.Equals(mod, live, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
				return;
		}
		try
		{
			string directoryName = Path.GetDirectoryName(live);
			if (!string.IsNullOrEmpty(directoryName) && Directory.Exists(directoryName))
			{
				SaveFile(live);
			}
		}
		catch
		{
		}
	}

	public static string PollLiveUpdates()
	{
		long timestamp = Stopwatch.GetTimestamp();
		if (timestamp - _lastPollTicks < Stopwatch.Frequency / 8)
		{
			return null;
		}
		_lastPollTicks = timestamp;
		try
		{
			if (File.Exists(LiveConfigPath))
			{
				DateTime mtime = File.GetLastWriteTimeUtc(LiveConfigPath);
				if (mtime > _lastLiveMtime)
				{
					if (TryLoadFile(LiveConfigPath, "webgui"))
					{
#if !CHECKS_STANDALONE
						AudioOptions.SyncFromConfig();
#endif
					}
				}
			}
			else if (!string.IsNullOrEmpty(ModFolder))
			{
				string path = Path.Combine(ModFolder, FileName);
				if (File.Exists(path))
				{
					DateTime mtime2 = File.GetLastWriteTimeUtc(path);
					if (mtime2 > _lastModMtime)
					{
						if (TryLoadFile(path, "mod"))
						{
#if !CHECKS_STANDALONE
							AudioOptions.SyncFromConfig();
#endif
						}
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			if (File.Exists(LiveCmdPath))
			{
				DateTime mtime3 = File.GetLastWriteTimeUtc(LiveCmdPath);
				if (mtime3 > _lastCmdMtime)
				{
					string result = File.ReadAllText(LiveCmdPath, Encoding.UTF8).Trim();
					_lastCmdMtime = mtime3;
					try
					{
						File.Delete(LiveCmdPath);
					}
					catch
					{
					}
					return result;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static bool ApplyKeyValue(string key, string val)
	{
		if (string.IsNullOrWhiteSpace(key))
		{
			return false;
		}
		string text = key.Trim().ToLowerInvariant();
		string v = (val ?? "").Trim();
		CultureInfo inv = CultureInfo.InvariantCulture;
		// TryParse accepts NaN, infinity and overflows. None are usable gains or valid JSON.
		if (float.TryParse(v, NumberStyles.Float, inv, out var numeric) && !float.IsFinite(numeric))
			return false;
		CombatAudioSettingsData d = Snapshot();
		bool ok = true;
		switch (text)
		{
		case "on":
			if (ParseBool(out var bOn)) d.On = bOn; else ok = false;
			break;
		case "preset":
			if (!IsPreset(v)) return false;
			ApplyPreset(v);
			return true;
		case "genre":
		case "audiogenre":
		case "style":
		case "soundstyle":
			if (!AudioGenreProfile.IsKnown(v)) return false;
			ApplyGenre(v);
			return true;
		case "dynamic":
		case "dynamicaudio":
		case "dynamicaudioon":
		case "audio":
			if (ParseBool(out var bDyn)) d.DynamicAudioOn = bDyn; else ok = false;
			break;
		case "audiovol":
		case "audiovolumedb":
		case "volumedb":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fVol)) d.AudioVolumeDb = fVol; else ok = false;
			break;
		case "mutetownhammer":
		case "mutehammer":
		case "mutetownhammeraudio":
			if (ParseBool(out var bHammer)) d.MuteTownHammerAudio = bHammer; else ok = false;
			break;
		case "fixlockpick":
		case "fixlockpickaudio":
		case "mutelockpick":
			if (ParseBool(out var bLock)) d.FixLockpickAudio = bLock; else ok = false;
			break;
		case "oncamonly":
		case "oncameraonly":
		case "oncameraandsquadaudioonly":
		case "squadcamonly":
			if (ParseBool(out var bCam)) d.OnCameraAndSquadAudioOnly = bCam; else ok = false;
			break;
		case "playersquadonly":
		case "playersquadcombatonly":
		case "squadonly":
			if (ParseBool(out var bSq)) d.PlayerSquadCombatOnly = bSq; else ok = false;
			break;
		case "audioreach":
		case "reach":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fReach)) d.AudioReach = fReach; else ok = false;
			break;
		case "swingcooldown":
		case "swingcooldownms":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fSwingCd)) d.SwingCooldownMs = fSwingCd; else ok = false;
			break;
		case "clashcooldown":
		case "clashcooldownms":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fClashCd)) d.ClashCooldownMs = fClashCd; else ok = false;
			break;
		case "maxvoices":
		case "maxaudiovoices":
			if (int.TryParse(v, NumberStyles.Integer, inv, out var iVoices)) d.MaxAudioVoices = iVoices; else ok = false;
			break;
		case "swings":
		case "swingaudio":
		case "swordswingaudioon":
			if (ParseBool(out var bSw)) d.SwordSwingAudioOn = bSw; else ok = false;
			break;
		case "replaceswings":
		case "replacevanillaswings":
			if (ParseBool(out var bRep)) d.ReplaceVanillaSwings = bRep; else ok = false;
			break;
		case "forwardonly":
		case "forwardstrikeonly":
			if (ParseBool(out var bFwd)) d.ForwardStrikeOnly = bFwd; else ok = false;
			break;
		case "backdrawaudio":
		case "backdrawaudioscale":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fBack)) d.BackDrawAudioScale = fBack; else ok = false;
			break;
		case "swingvol":
		case "swingvolume":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fSwVol)) d.SwingVolume = fSwVol; else ok = false;
			break;
		case "swingbright":
		case "swingbrightness":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fSwBr)) d.SwingBrightness = fSwBr; else ok = false;
			break;
		case "swingvar":
		case "swingvariation":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fSwVar)) d.SwingVariation = fSwVar; else ok = false;
			break;
		case "clash":
		case "clashaudio":
		case "clashaudioon":
			if (ParseBool(out var bCl)) d.ClashAudioOn = bCl; else ok = false;
			break;
		case "clashvol":
		case "clashvolume":
		case "clashaudiovolume":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fClVol)) d.ClashAudioVolume = fClVol; else ok = false;
			break;
		case "armorminabsorb":
		case "armorabsorb":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fArmor)) d.ArmorMinAbsorb = fArmor; else ok = false;
			break;
		case "bolts":
		case "boltaudio":
		case "boltaudioon":
			if (ParseBool(out var bBolt)) d.BoltAudioOn = bBolt; else ok = false;
			break;
		case "flyby":
		case "boltflyby":
		case "boltflybyon":
			if (ParseBool(out var bFly)) d.BoltFlybyOn = bFly; else ok = false;
			break;
		case "boltvol":
		case "boltvolume":
		case "boltaudiovolume":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fBoltVol)) d.BoltAudioVolume = fBoltVol; else ok = false;
			break;
		case "voices":
		case "grunts":
		case "battlevoices":
		case "battlevoiceson":
			if (ParseBool(out var bVoice)) d.BattleVoicesOn = bVoice; else ok = false;
			break;
		case "voicevol":
		case "voicevolume":
		case "battlevoicevolume":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fVVol)) d.BattleVoiceVolume = fVVol; else ok = false;
			break;
		case "voicechance":
		case "battlevoicechance":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fVChance)) d.BattleVoiceChance = fVChance; else ok = false;
			break;
		case "voicecooldown":
		case "battlevoicecooldownms":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fVCd)) d.BattleVoiceCooldownMs = fVCd; else ok = false;
			break;
		case "creatures":
		case "creatureaudio":
		case "creatureaudioon":
			if (ParseBool(out var bCr)) d.CreatureAudioOn = bCr; else ok = false;
			break;
		case "creaturevol":
		case "creaturevolume":
		case "creatureaudiovolume":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fCrVol)) d.CreatureAudioVolume = fCrVol; else ok = false;
			break;
		case "gamespeedaudio":
		case "gamespeedaudioon":
		case "speedaudio":
			if (ParseBool(out var bGs)) d.GameSpeedAudioOn = bGs; else ok = false;
			break;
		case "gamespeedstrength":
		case "gamespeedaudiostrength":
		case "speedstrength":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fGsStr)) d.GameSpeedAudioStrength = fGsStr; else ok = false;
			break;
		case "ttsduck":
		case "ttsducking":
		case "ttsduckingon":
			if (ParseBool(out var bTts)) d.TtsDuckingOn = bTts; else ok = false;
			break;
		case "ttsduckdb":
		case "ttsduckingdb":
			if (float.TryParse(v, NumberStyles.Float, inv, out var fTtsDb)) d.TtsDuckingDb = fTtsDb; else ok = false;
			break;
		default:
			ok = false;
			break;
		}
		if (!ok)
		{
			return false;
		}
		d.Preset = "custom";
		Replace(d, "console");
		return true;

		bool ParseBool(out bool b)
		{
			string s = v.ToLowerInvariant();
			if (s == "1" || s == "on" || s == "true" || s == "yes")
			{
				b = true;
				return true;
			}
			if (s == "0" || s == "off" || s == "false" || s == "no")
			{
				b = false;
				return true;
			}
			b = false;
			return false;
		}
	}
}
}
