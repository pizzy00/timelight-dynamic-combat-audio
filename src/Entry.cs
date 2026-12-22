using System;
using System.IO;
using System.Runtime.CompilerServices;
using Meitou.Modding;

namespace TimeLightCombatAudio
{
internal static class Log
{
	private static string _prefix = "mod       timelight-dynamic-combat-audio: ";

	public static void Bind(string id)
	{
		_prefix = "mod       " + (string.IsNullOrEmpty(id) ? "timelight-dynamic-combat-audio" : id) + ": ";
	}

	public static void Info(string text)
	{
		try
		{
			Console.WriteLine(_prefix + text);
		}
		catch
		{
		}
	}

	public static void Error(string text)
	{
		try
		{
			Console.Error.WriteLine(_prefix + text);
		}
		catch
		{
		}
	}
}

public sealed class CombatAudioEntry : IMod
{
	public void Initialize(ModContext context)
	{
		Log.Bind(context?.Id);
		if (context == null)
		{
			return;
		}
		try
		{
			if (!string.IsNullOrEmpty(context.Folder) && File.Exists(Path.Combine(context.Folder, "off")))
			{
				Log.Info("TimeLight Dynamic Combat Audio [MeitouClient Only] " + AudioConfig.Version + " is OFF ('off' file in mod folder)");
				return;
			}
		}
		catch
		{
		}
		try
		{
			StartOptions(context);
		}
		catch (Exception ex)
		{
			Log.Error("options init failed: " + ex.Message);
		}
		try
		{
			Commands.Register(context);
		}
		catch (Exception ex)
		{
			Log.Error("console command registration failed: " + ex.Message);
		}
		if (!string.IsNullOrEmpty(context.Id))
		{
			try
			{
				context.Harmony.UnpatchAll(context.Id);
			}
			catch (Exception ex2)
			{
				Log.Error("unpatch failed: " + ex2.Message);
			}
		}
		int ok = 0;
		int failed = 0;
		Try("AudioRuntime (camera, clock, squad focus, forward strikes, animal blocks)", delegate
		{
			ApplyRuntime(context, Try);
		});
		Try("ModContext.AddCombatHitFeed (melee, armor, robot & projectile impacts)", delegate
		{
			context.AddCombatHitFeed(AudioRuntime.OnCombatHits);
		});
		Try("CombatAudioEngine (API 4 ModStreams, AddProjectileFeed & Wwise firewall)", delegate
		{
			StartAudio(context, Try);
		});
		Log.Info("TimeLight Dynamic Combat Audio [MeitouClient Only] " + AudioConfig.Version + " ready (" + ok + " hooks ok, " + failed + " failed; preset=" + AudioConfig.Current.Preset + ", on=" + AudioConfig.Current.On + ", dynamicAudio=" + AudioConfig.Current.DynamicAudioOn + ", hammerMute=" + AudioConfig.Current.MuteTownHammerAudio + ", lockpickMute=" + AudioConfig.Current.FixLockpickAudio + "; console: combataudio)");

		void Try(string what, Action patch)
		{
			try
			{
				patch();
				ok++;
			}
			catch (Exception ex3)
			{
				failed++;
				Log.Error("patch " + what + " failed: " + ex3.GetType().Name + ": " + ex3.Message);
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void StartOptions(ModContext context)
	{
		AudioOptions.Start(context);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ApplyRuntime(ModContext context, Action<string, Action> tryPatch)
	{
		AudioRuntime.ApplyPatches(context, tryPatch);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void StartAudio(ModContext context, Action<string, Action> tryPatch)
	{
		CombatAudioEngine.Initialize(context, tryPatch);
	}
}
}
