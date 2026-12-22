using System;
using System.Collections.Generic;
using System.Globalization;
using Meitou.Modding;

namespace TimeLightCombatAudio
{
internal static class Commands
{
	public const string CommandName = "combataudio";

	public const string Usage = "combataudio [status|on|off|dynamic <on|off>|preset <name>|genre <name>|test [robot|armor|parry]|duel|swing <weapon>|bolt <kind>|voice <who> [kind]|creature <bonedog|beak|horn|spider|ironspider|gorillo> [attack|impact]|speedtest <0.25|0.5|1|2|5|warp>|set <key> <value>|clear|save]";

	public const string Help = "TimeLight Dynamic Combat Audio [MeitouClient Only]: Procedural weapon swings, warm forged-steel clashes, bolts/harpoons, battle voices, creature foley, varispeed slow-mo, TTS ducking, and Wwise town hammer/lockpick mute firewall.";

	public static void Register(ModContext context)
	{
		context.AddConsoleCommand(CommandName, Usage, Help, ctx => Run(ctx.Arguments));
	}

	public static string Run(IReadOnlyList<string> args)
	{
		try
		{
			if (args == null || args.Count == 0 || (args.Count == 1 && args[0].Equals("status", StringComparison.OrdinalIgnoreCase)))
			{
				return AudioRuntime.StatusJson();
			}
			switch (args[0].Trim().ToLowerInvariant())
			{
			case "on":
				AudioConfig.ApplyKeyValue("on", "on");
				AudioOptions.SyncFromConfig();
				AudioConfig.SaveAll();
				return "combataudio ON (preset=" + AudioConfig.Current.Preset + ")";
			case "off":
				AudioConfig.ApplyKeyValue("on", "off");
				AudioOptions.SyncFromConfig();
				AudioConfig.SaveAll();
				return "combataudio OFF";
			case "dynamic":
				if (args.Count < 2)
				{
					return "dynamicAudio=" + AudioConfig.Current.DynamicAudioOn + " hammerMute=" + AudioConfig.Current.MuteTownHammerAudio + " lockpickMute=" + AudioConfig.Current.FixLockpickAudio;
				}
				if (AudioConfig.ApplyKeyValue("dynamic", args[1]))
				{
					AudioOptions.SyncFromConfig();
					AudioConfig.SaveAll();
					return "dynamic combat audio " + (AudioConfig.Current.DynamicAudioOn ? "ON" : "OFF");
				}
				return "usage: combataudio dynamic <on|off>";
			case "preset":
				if (args.Count < 2)
				{
					return "presets: " + string.Join(", ", AudioConfig.PresetNames);
				}
				if (!AudioConfig.IsPreset(args[1])) return "unknown preset. Choose " + string.Join(", ", AudioConfig.PresetNames);
				AudioConfig.ApplyPreset(args[1]);
				AudioOptions.SyncFromConfig();
				AudioConfig.SaveAll();
				return "preset applied: " + AudioConfig.Current.Preset;
			case "genre":
			case "style":
				if (args.Count < 2)
				{
					return "genre=" + AudioConfig.Current.AudioGenre + " | available: " + string.Join(", ", AudioConfig.GenreNames);
				}
				if (!AudioGenreProfile.IsKnown(args[1])) return "unknown genre. Choose " + string.Join(", ", AudioConfig.GenreNames);
				AudioConfig.ApplyGenre(args[1]);
				AudioOptions.SyncFromConfig();
				AudioConfig.SaveAll();
				return "genre applied: " + AudioConfig.Current.AudioGenre;
			case "test":
			{
				string kind = ((args.Count >= 2) ? args[1].Trim().ToLowerInvariant() : "heavy");
				ClashStyle style = kind switch
				{
					"robot" => ClashStyle.RobotArc,
					"armor" => ClashStyle.ArmorGlint,
					"parry" => ClashStyle.SwordParry,
					_ => ClashStyle.HeavyClash
				};
				return AudioRuntime.TriggerTestClash(style);
			}
			case "duel":
				return AudioRuntime.TriggerTestDuel();
			case "swing":
			{
				string w = ((args.Count >= 2) ? args[1].Trim().ToLowerInvariant() : "katana");
				WeaponSoundFamily fam = w switch
				{
					"nodachi" or "odachi" => WeaponSoundFamily.Nodachi,
					"wakizashi" or "ninja" or "tanto" => WeaponSoundFamily.WakizashiNinja,
					"saber" or "sabre" => WeaponSoundFamily.Sabre,
					"ringed" or "ring" or "dadao" => WeaponSoundFamily.RingedSabre,
					"heavy" or "plank" or "fallingsun" => WeaponSoundFamily.HeavyPlank,
					"axe" or "fragment" => WeaponSoundFamily.FragmentAxe,
					"cleaver" or "hacker" or "paladin" => WeaponSoundFamily.PaladinCross,
					"polearm" or "naginata" or "spear" => WeaponSoundFamily.PolearmBlade,
					"heavypolearm" or "halberd" => WeaponSoundFamily.HeavyPolearm,
					"staff" or "bo" or "wood" => WeaponSoundFamily.StaffWood,
					"blunt" or "club" or "jitte" => WeaponSoundFamily.JitteIronClub,
					"martial" or "unarmed" or "fist" or "kick" => WeaponSoundFamily.MartialArts,
					_ => WeaponSoundFamily.Katana
				};
				return AudioRuntime.TriggerTestSwing(WeaponAcousticProfile.FromFamily(fam), w);
			}
			case "arrow":
			case "bolt":
			{
				string kind = ((args.Count >= 2) ? args[1].Trim().ToLowerInvariant() : "crossbow");
				bool deflect = kind == "deflect" || kind == "armor" || kind == "ricochet";
				BoltWeightClass weight = kind switch
				{
					"arrow" or "light" or "toothpick" => BoltWeightClass.LightArrow,
					"harpoon" or "turret" or "heavy" => BoltWeightClass.HeavyHarpoon,
					_ => BoltWeightClass.CrossbowBolt
				};
				return AudioRuntime.TriggerTestBolt(weight, deflect);
			}
			case "grunt":
			case "voice":
			{
				string who = ((args.Count >= 2) ? args[1].Trim().ToLowerInvariant() : "male");
				string act = ((args.Count >= 3) ? args[2].Trim().ToLowerInvariant() : "effort");
				VoiceArchetype voice = who switch
				{
					"female" or "f" or "human_female" => VoiceArchetype.HumanFemale,
					"shek" or "sm" or "shek_male" => VoiceArchetype.ShekMale,
					"sf" or "shek_female" => VoiceArchetype.ShekFemale,
					"hive" or "hiver" => VoiceArchetype.Hive,
					"robot" or "skeleton" => VoiceArchetype.Robot,
					_ => VoiceArchetype.HumanMale
				};
				BattleVoiceKind kind = act switch
				{
					"parry" or "block" => BattleVoiceKind.ParryStrain,
					"hit" or "pain" or "hurt" => BattleVoiceKind.HitPain,
					"heavy" or "wound" => BattleVoiceKind.HeavyPain,
					"ko" or "knockout" => BattleVoiceKind.Knockout,
					"crush" or "crushed" => BattleVoiceKind.LimbCrushed,
					"maim" or "maimed" or "loss" => BattleVoiceKind.LimbLost,
					"death" or "killed" or "die" => BattleVoiceKind.Death,
					"shout" or "cry" => BattleVoiceKind.BattleShout,
					_ => BattleVoiceKind.AttackEffort
				};
				return AudioRuntime.TriggerTestVoice(voice, kind);
			}
			case "speedtest":
			{
				if (args.Count >= 2 && args[1].Equals("warp", StringComparison.OrdinalIgnoreCase))
				{
					return AudioRuntime.TriggerMidSoundWarpAudition();
				}
				float spd = 0.25f;
				if (args.Count >= 2)
				{
					float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out spd);
				}
				return AudioRuntime.TriggerSpeedAudition(Math.Clamp(spd, 0.15f, 10f));
			}
			case "creature":
			{
				string who = ((args.Count >= 2) ? args[1].Trim().ToLowerInvariant() : "bonedog");
				string act = ((args.Count >= 3) ? args[2].Trim().ToLowerInvariant() : "attack");
				CreatureAudioClass cls = who switch
				{
					"beak" or "beakthing" or "gutter" => CreatureAudioClass.BeakThing,
					"horn" or "bull" or "leviathan" or "gar" or "garru" => CreatureAudioClass.HornedBeast,
					"spider" or "skinspider" or "skimmer" or "bloodspider" => CreatureAudioClass.SkinSpider,
					"iron" or "ironspider" or "security" => CreatureAudioClass.IronSpider,
					"crab" or "turtle" or "gorillo" => CreatureAudioClass.Gorillo,
					_ => CreatureAudioClass.Bonedog
				};
				CreatureActionKind action = (act == "impact" || act == "hit" || act == "block") ? CreatureActionKind.Impact : CreatureActionKind.Attack;
				return AudioRuntime.TriggerTestCreature(cls, action);
			}
			case "clear":
				CombatAudioEngine.StopAll();
				return "combat audio cleared";
			case "save":
				AudioConfig.SaveAll();
				return "saved " + AudioConfig.FileName;
			case "set":
				if (args.Count < 3)
				{
					return "usage: combataudio set <key> <value>";
				}
				if (AudioConfig.ApplyKeyValue(args[1], args[2]))
				{
					AudioOptions.SyncFromConfig();
					AudioConfig.SaveAll();
					return "set " + args[1] + " = " + args[2];
				}
				return "unknown key or invalid value: " + args[1];
			default:
				return Usage;
			}
		}
		catch (Exception ex)
		{
			return "combataudio error: " + ex.Message;
		}
	}
}
}
