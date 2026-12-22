using Meitou.Modding;

namespace TimeLightCombatAudio
{
public sealed class CombatAudioModSettings
{
	[Setting("Enable mod (master)", Hint = "Master switch for Dynamic Combat Audio and Wwise hammer/lockpick firewalls")]
	public bool On { get; set; } = true;

	[Setting("Preset", Hint = "Curated dynamic audio profiles (firewall_only keeps town hammer & lockpick mute active with zero synth audio)", Options = new string[] { "combat_balanced", "cinematic_duel", "subtle_immersive", "firewall_only", "custom" })]
	public string Preset { get; set; } = "combat_balanced";

	[Setting("Combat audio genre / movie style", Hint = "Audio cinema style: 80s_martial_arts (default classic 80s kung-fu), 90s_american_ninja (VHS ninja steel), realistic (grounded historical foley), samurai_kurosawa (chanbara blade), anime_hyper (stylized hyper-slash)", Options = new string[] { "80s_martial_arts", "90s_american_ninja", "realistic", "samurai_kurosawa", "anime_hyper" })]
	public string AudioGenre { get; set; } = "80s_martial_arts";

	[Setting("Dynamic procedural combat audio", Hint = "Real-time procedural sword swings, warm forged-steel clashes, bolts, voices, and creature foley")]
	public bool DynamicAudioOn { get; set; } = true;

	[Setting("Master audio volume (dB)", Hint = "Master dB trim for all TimeLight procedural combat audio on Meitou's SFX bus", Min = -24.0, Max = 6.0, Step = 1.0)]
	public float AudioVolumeDb { get; set; } = -6f;

	[Setting("Mute town and workshop loops", Hint = "Filters known hammer, machinery, utility and construction sounds while the mod is enabled, even when procedural audio is off.")]
	public bool MuteTownHammerAudio { get; set; } = true;

	[Setting("Mute lockpicking sounds", Hint = "Filters the lockpicking rattle and lock clanks while the mod is enabled.")]
	public bool FixLockpickAudio { get; set; } = true;

	[Setting("On-camera & squad combat audio only", Hint = "Restricts procedural combat audio to fights near your squad or centered in the camera view (mutes distant off-screen skirmishes)")]
	public bool OnCameraAndSquadAudioOnly { get; set; } = true;

	[Setting("Player squad combat only", Hint = "Only plays dynamic combat audio within 18.5 m of your living squad members (mutes third-party NPC fights even on camera)")]
	public bool PlayerSquadCombatOnly { get; set; }

	[Setting("Audio reach (world units)", Hint = "Maximum world hearing radius (10 units = 1 meter; default 340 = 34 meters)", Min = 150.0, Max = 900.0, Step = 10.0)]
	public float AudioReach { get; set; } = 340f;

	[Setting("Swing cooldown (ms)", Hint = "Minimum spacing between nearby procedural weapon swings", Min = 20.0, Max = 300.0, Step = 5.0)]
	public float SwingCooldownMs { get; set; } = 110f;

	[Setting("Clash cooldown (ms)", Hint = "Minimum spacing between nearby steel clashes and melee impact sounds", Min = 20.0, Max = 400.0, Step = 5.0)]
	public float ClashCooldownMs { get; set; } = 140f;

	[Setting("Max concurrent audio voices", Hint = "Polyphony cap for simultaneous procedural combat audio streams", Min = 2.0, Max = 20.0, Step = 1.0)]
	public int MaxAudioVoices { get; set; } = 10;

	[Setting("Dynamic sword swings", Hint = "Weapon-aware aerodynamic blade swings (also gives Heavy, Blunt, and Polearm weapons real swings)")]
	public bool SwordSwingAudioOn { get; set; } = true;

	[Setting("Replace vanilla swings", Hint = "Mute Kenshi's vanilla swing events and use only TimeLight procedural weapon swings")]
	public bool ReplaceVanillaSwings { get; set; }

	[Setting("Forward strikes only (mute back-draws)", Hint = "Default ON: emphasizes forward attack strikes and removes backward wind-up / pull-back strokes (turn OFF to hear all blade strokes)")]
	public bool ForwardStrikeOnly { get; set; } = true;

	[Setting("Back-draw / pull-back stroke volume", Hint = "Relative volume for backward wind-up / pull-back strokes when Forward Strikes Only is ON (0.0 = muted default, 1.0 = full)", Min = 0.0, Max = 1.0, Step = 0.05)]
	public float BackDrawAudioScale { get; set; }

	[Setting("Sword swing volume", Hint = "Relative gain for procedural weapon swings", Min = 0.0, Max = 2.0, Step = 0.05)]
	public float SwingVolume { get; set; } = 0.85f;

	[Setting("Blade whistle brightness", Hint = "Scales blade-edge vortex whistle sharpness and forged-steel sheen", Min = 0.4, Max = 1.8, Step = 0.05)]
	public float SwingBrightness { get; set; } = 0.95f;

	[Setting("Swing sound variation", Hint = "Multi-archetype pitch, formant, flutter, and timing diversity across swings", Min = 0.0, Max = 1.5, Step = 0.05)]
	public float SwingVariation { get; set; } = 1.15f;

	[Setting("Dynamic clash & melee impacts", Hint = "Warm forged-steel parry clashes, armor clangs, melee flesh/blunt hits, and Skeleton electric arcs")]
	public bool ClashAudioOn { get; set; } = true;

	[Setting("Clash & hit SFX volume", Hint = "Relative gain for procedural steel clashes, armor clangs, and melee hits", Min = 0.0, Max = 2.0, Step = 0.05)]
	public float ClashAudioVolume { get; set; } = 1f;

	[Setting("Armor clang absorb threshold", Hint = "Minimum absorbed damage on a melee hit before playing a metallic armor clang instead of flesh/blunt hit", Min = 1.0, Max = 100.0, Step = 1.0)]
	public float ArmorMinAbsorb { get; set; } = 14f;

	[Setting("Arrow, bolt & harpoon sounds", Hint = "Procedural crossbow/arrow/harpoon launch, ground thwack-twang, flesh impact, and armor deflect")]
	public bool BoltAudioOn { get; set; } = true;

	[Setting("Arrow & bolt Doppler fly-by", Hint = "Moving 3D stereo whiz as arrows and bolts streak past the camera")]
	public bool BoltFlybyOn { get; set; } = true;

	[Setting("Arrow & bolt volume", Hint = "Relative gain for procedural arrow, crossbow bolt, and harpoon SFX", Min = 0.0, Max = 2.0, Step = 0.05)]
	public float BoltAudioVolume { get; set; } = 0.95f;

	[Setting("Battle grunts & voices (sex/race)", Hint = "Dynamic exertion grunts, parry strains, hit pain, and battle shouts matched to each fighter's sex and race")]
	public bool BattleVoicesOn { get; set; } = true;

	[Setting("Battle voice volume", Hint = "Relative gain for dynamic combat grunts and battle vocalizations", Min = 0.0, Max = 2.0, Step = 0.05)]
	public float BattleVoiceVolume { get; set; } = 0.85f;

	[Setting("Battle grunt frequency", Hint = "How often fighters grunt on swings, clashes, and hits", Min = 0.0, Max = 1.0, Step = 0.05)]
	public float BattleVoiceChance { get; set; } = 0.42f;

	[Setting("Battle voice cooldown (ms)", Hint = "Minimum global gap between battle voice vocalizations", Min = 150.0, Max = 2000.0, Step = 20.0)]
	public float BattleVoiceCooldownMs { get; set; } = 560f;

	[Setting("Creature bone/beak/spider foley", Hint = "Dynamic teeth/bone snaps for Bonedogs, beak clacks for Beak Things, horn rams, chitin clatter for Blood Spiders, and hydraulics for Iron Spiders")]
	public bool CreatureAudioOn { get; set; } = true;

	[Setting("Creature foley volume", Hint = "Relative gain for Bonedog, Beak Thing, horned beast, spider, and Iron Spider combat sounds", Min = 0.0, Max = 2.0, Step = 0.05)]
	public float CreatureAudioVolume { get; set; } = 0.95f;

	[Setting("Dynamic game-speed audio", Hint = "Adapts swing, clash, bolt, and voice timing/pitch/Doppler pan across slow-mo, 1x, 2x, 5x, and pause without chipmunk voices")]
	public bool GameSpeedAudioOn { get; set; } = true;

	[Setting("Game-speed audio strength", Hint = "How strongly audio scales with game speed (1.0 = natural physical curve)", Min = 0.0, Max = 1.5, Step = 0.05)]
	public float GameSpeedAudioStrength { get; set; } = 1f;

	[Setting("Auto-duck audio during TTS", Hint = "Smoothly lowers procedural combat audio while crew, NPC, or narrator TTS is speaking")]
	public bool TtsDuckingOn { get; set; } = true;

	[Setting("TTS ducking reduction (dB)", Hint = "How many dB to lower dynamic combat audio during active TTS speech", Min = -30.0, Max = 0.0, Step = 1.0)]
	public float TtsDuckingDb { get; set; } = -16f;
}

internal static class AudioOptions
{
	private static CombatAudioModSettings _settings;

	private static ModSettingsGroup _group;

	private static bool _syncing;

	public static void Start(ModContext context)
	{
		AudioConfig.Initialize(context.Folder);
		_settings = new CombatAudioModSettings();
		CopyToUi(AudioConfig.Current, _settings);
		_group = context.AddSettings(_settings);
		_group.Changed += delegate(ModSetting s)
		{
			OnSettingChanged(s.Key);
		};
	}

	public static void SyncFromConfig()
	{
		if (_settings == null)
		{
			return;
		}
		_syncing = true;
		try
		{
			CopyToUi(AudioConfig.Current, _settings);
		}
		finally
		{
			_syncing = false;
		}
	}

	private static void CopyToUi(CombatAudioSettingsData src, CombatAudioModSettings dst)
	{
		dst.On = src.On;
		dst.Preset = src.Preset;
		dst.AudioGenre = src.AudioGenre;
		dst.DynamicAudioOn = src.DynamicAudioOn;
		dst.AudioVolumeDb = src.AudioVolumeDb;
		dst.MuteTownHammerAudio = src.MuteTownHammerAudio;
		dst.FixLockpickAudio = src.FixLockpickAudio;
		dst.OnCameraAndSquadAudioOnly = src.OnCameraAndSquadAudioOnly;
		dst.PlayerSquadCombatOnly = src.PlayerSquadCombatOnly;
		dst.AudioReach = src.AudioReach;
		dst.SwingCooldownMs = src.SwingCooldownMs;
		dst.ClashCooldownMs = src.ClashCooldownMs;
		dst.MaxAudioVoices = src.MaxAudioVoices;
		dst.SwordSwingAudioOn = src.SwordSwingAudioOn;
		dst.ReplaceVanillaSwings = src.ReplaceVanillaSwings;
		dst.ForwardStrikeOnly = src.ForwardStrikeOnly;
		dst.BackDrawAudioScale = src.BackDrawAudioScale;
		dst.SwingVolume = src.SwingVolume;
		dst.SwingBrightness = src.SwingBrightness;
		dst.SwingVariation = src.SwingVariation;
		dst.ClashAudioOn = src.ClashAudioOn;
		dst.ClashAudioVolume = src.ClashAudioVolume;
		dst.ArmorMinAbsorb = src.ArmorMinAbsorb;
		dst.BoltAudioOn = src.BoltAudioOn;
		dst.BoltFlybyOn = src.BoltFlybyOn;
		dst.BoltAudioVolume = src.BoltAudioVolume;
		dst.BattleVoicesOn = src.BattleVoicesOn;
		dst.BattleVoiceVolume = src.BattleVoiceVolume;
		dst.BattleVoiceChance = src.BattleVoiceChance;
		dst.BattleVoiceCooldownMs = src.BattleVoiceCooldownMs;
		dst.CreatureAudioOn = src.CreatureAudioOn;
		dst.CreatureAudioVolume = src.CreatureAudioVolume;
		dst.GameSpeedAudioOn = src.GameSpeedAudioOn;
		dst.GameSpeedAudioStrength = src.GameSpeedAudioStrength;
		dst.TtsDuckingOn = src.TtsDuckingOn;
		dst.TtsDuckingDb = src.TtsDuckingDb;
	}

	private static void OnSettingChanged(string key)
	{
		if (_syncing || _settings == null)
		{
			return;
		}
		if (key == "Preset")
		{
			if (_settings.Preset != "custom")
			{
				AudioConfig.ApplyPreset(_settings.Preset);
				SyncFromConfig();
				AudioConfig.SaveAll();
			}
			return;
		}
		if (key == "AudioGenre")
		{
			AudioConfig.ApplyGenre(_settings.AudioGenre);
			SyncFromConfig();
			AudioConfig.SaveAll();
			return;
		}
		CombatAudioSettingsData d = AudioConfig.Snapshot();
		switch (key)
		{
		case "On": d.On = _settings.On; break;
		case "DynamicAudioOn": d.DynamicAudioOn = _settings.DynamicAudioOn; d.Preset = "custom"; break;
		case "AudioVolumeDb": d.AudioVolumeDb = _settings.AudioVolumeDb; d.Preset = "custom"; break;
		case "MuteTownHammerAudio": d.MuteTownHammerAudio = _settings.MuteTownHammerAudio; break;
		case "FixLockpickAudio": d.FixLockpickAudio = _settings.FixLockpickAudio; break;
		case "OnCameraAndSquadAudioOnly": d.OnCameraAndSquadAudioOnly = _settings.OnCameraAndSquadAudioOnly; break;
		case "PlayerSquadCombatOnly": d.PlayerSquadCombatOnly = _settings.PlayerSquadCombatOnly; break;
		case "AudioReach": d.AudioReach = _settings.AudioReach; d.Preset = "custom"; break;
		case "SwingCooldownMs": d.SwingCooldownMs = _settings.SwingCooldownMs; d.Preset = "custom"; break;
		case "ClashCooldownMs": d.ClashCooldownMs = _settings.ClashCooldownMs; d.Preset = "custom"; break;
		case "MaxAudioVoices": d.MaxAudioVoices = _settings.MaxAudioVoices; d.Preset = "custom"; break;
		case "SwordSwingAudioOn": d.SwordSwingAudioOn = _settings.SwordSwingAudioOn; break;
		case "ReplaceVanillaSwings": d.ReplaceVanillaSwings = _settings.ReplaceVanillaSwings; break;
		case "ForwardStrikeOnly": d.ForwardStrikeOnly = _settings.ForwardStrikeOnly; break;
		case "BackDrawAudioScale": d.BackDrawAudioScale = _settings.BackDrawAudioScale; d.Preset = "custom"; break;
		case "SwingVolume": d.SwingVolume = _settings.SwingVolume; d.Preset = "custom"; break;
		case "SwingBrightness": d.SwingBrightness = _settings.SwingBrightness; d.Preset = "custom"; break;
		case "SwingVariation": d.SwingVariation = _settings.SwingVariation; d.Preset = "custom"; break;
		case "ClashAudioOn": d.ClashAudioOn = _settings.ClashAudioOn; break;
		case "ClashAudioVolume": d.ClashAudioVolume = _settings.ClashAudioVolume; d.Preset = "custom"; break;
		case "ArmorMinAbsorb": d.ArmorMinAbsorb = _settings.ArmorMinAbsorb; d.Preset = "custom"; break;
		case "BoltAudioOn": d.BoltAudioOn = _settings.BoltAudioOn; break;
		case "BoltFlybyOn": d.BoltFlybyOn = _settings.BoltFlybyOn; break;
		case "BoltAudioVolume": d.BoltAudioVolume = _settings.BoltAudioVolume; d.Preset = "custom"; break;
		case "BattleVoicesOn": d.BattleVoicesOn = _settings.BattleVoicesOn; break;
		case "BattleVoiceVolume": d.BattleVoiceVolume = _settings.BattleVoiceVolume; d.Preset = "custom"; break;
		case "BattleVoiceChance": d.BattleVoiceChance = _settings.BattleVoiceChance; d.Preset = "custom"; break;
		case "BattleVoiceCooldownMs": d.BattleVoiceCooldownMs = _settings.BattleVoiceCooldownMs; d.Preset = "custom"; break;
		case "CreatureAudioOn": d.CreatureAudioOn = _settings.CreatureAudioOn; break;
		case "CreatureAudioVolume": d.CreatureAudioVolume = _settings.CreatureAudioVolume; d.Preset = "custom"; break;
		case "GameSpeedAudioOn": d.GameSpeedAudioOn = _settings.GameSpeedAudioOn; break;
		case "GameSpeedAudioStrength": d.GameSpeedAudioStrength = _settings.GameSpeedAudioStrength; d.Preset = "custom"; break;
		case "TtsDuckingOn": d.TtsDuckingOn = _settings.TtsDuckingOn; break;
		case "TtsDuckingDb": d.TtsDuckingDb = _settings.TtsDuckingDb; d.Preset = "custom"; break;
		}
		AudioConfig.Replace(d, "settings");
		AudioConfig.SaveAll();
	}
}
}
