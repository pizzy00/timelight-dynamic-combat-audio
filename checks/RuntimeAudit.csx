using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Numerics;
using System.Text.Json;
using System.IO;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Game.Audio;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Game.Host;
using TimeLightCombatAudio;
using Meitou.Data.Characters;
using Meitou.Data.World;
using System.Diagnostics;
using System.Linq;
using E = TimeLightCombatAudio.CombatAudioEngine;
using R = TimeLightCombatAudio.AudioRuntime;
// Offline fixture for the 0.43.3 runtime. These patches live only in the child process.
// No audio output, game launch, save access or IPC writes are needed.

class Probe
{
    public static int play, hear;
    static string lastSource;
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    public static bool PlayStub(ISampleStream stream, ref ModStream __result)
    {
        play++; __result = new ModStream();
        var proc = AccessTools.Field(stream.GetType(), "_proc")?.GetValue(stream);
        var source = proc == null ? null : AccessTools.Field(proc.GetType(), "_source")?.GetValue(proc);
        lastSource = source?.GetType().Name;
        Console.WriteLine($"play {play}: {source?.GetType().Name ?? stream.GetType().Name} ignorePause={AccessTools.Field(stream.GetType(), "_ignorePause")?.GetValue(stream)}");
        return false;
    }
    public static bool HearStub(ref float __result) { hear++; __result = 0; return false; }
    public static bool StopStub() => false;
    static int anchor; static float delta;
    static bool MakeMove = false;
    public static bool AnchorStub(ref Vector3? __result)
    {
        __result = (anchor++ % 2 == 0) ? new Vector3(43 + delta, 14, MakeMove ? 3f : 1f) : new Vector3(32, 12, 0);
        return false;
    }
    static void TestEmitters(Harmony harmony)
    {
        Console.WriteLine("Windmill retries (distinct muted emitters should count once)");
        var wt = typeof(WorldEmitters);
        var et = wt.GetNestedType("Emitter", BindingFlags.NonPublic);
        void Set(string name, object value) => AccessTools.Field(typeof(E), name).SetValue(null, value);
        Set("_emitterSoundField", AccessTools.Field(et, "Sound"));
        Set("_emitterStartedField", AccessTools.Field(et, "Started"));
        Set("_worldEmittersDictField", AccessTools.Field(wt, "_emitters"));
        Set("_worldEmittersStopMethod", AccessTools.Method(wt, "Stop"));
        foreach (string method in new[] { "Start", "Update" })
            harmony.Patch(AccessTools.Method(wt, method), prefix: new HarmonyMethod(typeof(E), "WorldEmitters" + method + "Prefix"));
        using var player = new WwisePlayer(null, ".", 48000);
        var w = new WorldEmitters(player);
        var wind = new AmbientSound("123", "Windmill_Large", 1, 5, 1, 1, true);
        w.Add(new PlacedEmitter("wind", wind, Vector3.Zero), true, 1);
        for (int i = 0; i < 2; i++)
        {
            long before = E.TownHammersMuted;
            for (int j = 0; j < 60; j++)
            {
                if (i > 0) w.SetPower("wind", 1, true);
                w.Update(Vector3.Zero);
            }
            Require(w.Started == 0 && E.TownHammersMuted - before == (i == 0 ? 1 : 0), "Repeated emitter count");
            Console.WriteLine($"60 updates, setPower={i > 0}: muted delta={E.TownHammersMuted - before} started={w.Started}");
        }
    }
    static void TestSpeech()
    {
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "ipc-test");
        Directory.CreateDirectory(Path.Combine(dir, "lipsync"));
        Environment.SetEnvironmentVariable("COMBAT_AUDIO_LIVE_CONFIG", Path.Combine(dir,"config.json"));
        var poll = AccessTools.Method(typeof(R), "PollTtsSpeaking").CreateDelegate<Action<double>>();
        void CheckAt(double t, bool active)
        {
            AccessTools.Field(typeof(R), "_lastTtsPollTicks").SetValue(null, 0L);
            poll(t);
            Require(R.TtsSpeaking == active, "Speech mismatch at " + t);
        }
        string speaker = Path.Combine(dir,"lipsync","active_speaker.json");
        string dialog = Path.Combine(dir,"timelight_tts_duck.json");
        File.WriteAllText(speaker, JsonSerializer.Serialize(new {active=true,is_npc=true}));
        File.WriteAllText(dialog, JsonSerializer.Serialize(new {active=true,until=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+9}));
        using (File.Open(speaker, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) CheckAt(1, true);
        File.Delete(dialog);
        CheckAt(2, true);
        File.SetLastWriteTimeUtc(speaker,DateTime.UtcNow.AddSeconds(-20));
        CheckAt(2.1, true);
        CheckAt(3, false);
        File.WriteAllText(dialog, "{\"active\":true,");
        CheckAt(4, false);
        File.WriteAllText(dialog, JsonSerializer.Serialize(new {active=true,until=1}));
        CheckAt(5, false);
        Console.WriteLine("Speech lock, retry, hold, malformed input and expiry passed");
    }
    static void TestInjuries()
    {
        var cfg = AudioConfig.Current;
        cfg.BattleVoiceChance = 1f;
        void Set(object obj, string field, object value) =>
            AccessTools.Field(obj.GetType(), "<" + field + ">k__BackingField").SetValue(obj, value);
        CharacterSnapshot Actor(int slot, int race, bool female)
        {
            var look = (CharacterAppearance)RuntimeHelpers.GetUninitializedObject(typeof(CharacterAppearance));
            var record = Meitou.Data.GameRecord.Synthetic("test", default, "test");
            // 0.43.3 exposes a read-only view. Only seed a synthetic record in this fixture.
            var values = (IDictionary<string,int>)AccessTools.Property(record.GetType(),"IntTable").GetValue(record);
            values["sounds"] = race;
            Require(record.GetInt("sounds", -1) == race, "Synthetic voice record was not initialized");
            Set(look, "Race", record);
            Set(look, "Female", female);
            var c = new CharacterSnapshot(new CharacterId(slot, 0), look, new Vector3(12,0,0), 0, Array.Empty<AnimationLayer>());
            Set(c, "Body", new BodyStatus(1,1,3,false,false));
            return c;
        }
        var cases = new[] { (0,false,"HumanMale"),(0,true,"HumanFemale"),(1,false,"ShekMale"),(1,true,"ShekFemale"),(2,false,"Hive"),(3,false,"Robot") };
        foreach (var (race, female, name) in cases)
        {
            E.StopAll();
            var c = Actor(0, race, female);
            var list = new[] { c };
            void Frame(int tick, double now) => InjuryVoices.Update(new WorldSnapshot(tick,list),now);
            CombatHit contact = new() { Tick=5, Victim=c.Id, VictimWasAlive=true, Source=CombatHitSource.Melee, Damage=new HitDamage(9,0,0) };
            long prior = E.InjuryVoicesPlayed;
            Frame(4, 0.5);
            InjuryVoices.Record(contact, 1);
            Frame(5,1);
            Require(E.InjuryVoicesPlayed == prior, "Hit consumed before publication");
            Frame(6,1.01);
            Require(E.LastInjuryEvent == name + ":HitPain:Cut", "Wrong pain voice " + E.LastInjuryEvent);
            InjuryVoices.Record(contact with {Tick=6, Source=CombatHitSource.Projectile, Damage=new HitDamage(0,2,23)}, 3);
            InjuryVoices.Record(contact with {Tick=6}, 3);
            Frame(7,3.01);
            Require(E.LastInjuryEvent == name + ":HeavyPain:Piercing", "Strongest hit lost");
            Set(c, "LimbBits", 3 << 6);
            InjuryVoices.Record(contact with {Tick=7, Damage=new HitDamage(0,24,0)}, 3.02);
            Frame(8,3.03);
            Require(E.LastInjuryEvent == name + ":LimbCrushed:Blunt", "Crush lost to ordinary cooldown");
            Set(c, "LimbBits", (3 << 6) | 1);
            Frame(9,4);
            Require(E.LastInjuryEvent == name + ":LimbLost:Neutral", "New stump");
            Set(c, "Body", new BodyStatus(0,0,3,true,true));
            Set(c, "LimbBits", 5);
            InjuryVoices.Record(contact with {Tick=9, Source=CombatHitSource.Execution},4.01);
            Frame(10,4.02);
            Require(E.LastInjuryEvent == name + ":Death:Cut" && E.ActiveVoiceCount == 1, "Fatal priority or duplicate streams");
            InjuryVoices.Record(contact with {Tick=10, VictimWasAlive=false},6.0);
            Frame(11,6.02);
            Frame(12,7);
            Require(E.InjuryVoicesPlayed == prior+5, "Repeat death or missing injury");
            E.StopAll();
            Frame(13,8);
            Require(E.InjuryVoicesPlayed == prior+5, "Corpse on reload");
            c = list[0] = Actor(0,race,female);
            Set(c,"LimbBits",1);
            Frame(14,9);
            Set(c,"LimbBits",2);
            Frame(15,10);
            Set(c,"LimbBits",1);
            Frame(16,11);
            Require(E.InjuryVoicesPlayed == prior+5, "Prosthetic swap");
            Set(c,"Body",new BodyStatus(1,0,3,true,false));
            InjuryVoices.Record(contact with {Tick=16},12);
            Frame(17,12.02);
            Require(E.LastInjuryEvent == name + ":Knockout:Cut", "Unconscious confused with dead");
            InjuryVoices.Record(contact with {Tick=17,VictimWasIncapacitated=true},14);
            Frame(18,14.02);
            Require(E.InjuryVoicesPlayed == prior+6, "Repeated cry while unconscious");
            cfg.BattleVoicesOn = false;
            Set(c,"Body",new BodyStatus(0,0,3,true,true));
            Frame(19,15);
            cfg.BattleVoicesOn = true;
            Frame(20,16);
            Require(E.InjuryVoicesPlayed == prior+6, "Disabled cue replayed");
        }
        E.StopAll();
        var a = Actor(0,1,true);
        var b = Actor(1,2,false);
        var crowd = new[] {a,b};
        InjuryVoices.Update(new WorldSnapshot(1,crowd),0);
        var example = new CombatHit { Tick=1, Victim=a.Id, VictimWasAlive=true, Damage=new HitDamage(9,0,0) };
        InjuryVoices.Record(example,0.01);
        Set(b,"Body",new BodyStatus(0,0,3,true,true));
        InjuryVoices.Update(new WorldSnapshot(2,crowd),0.02);
        Require(E.LastInjuryEvent == "Hive:Death:Neutral", "A lesser hit won over a delayed death");
        long before = E.InjuryVoicesPlayed;
        Set(a,"Id",new CharacterId(0,1));
        Set(a,"LimbBits",1);
        InjuryVoices.Update(new WorldSnapshot(3,crowd),1);
        InjuryVoices.Record(example with {Tick=3,Victim=a.Id},1.01);
        InjuryVoices.Update(new WorldSnapshot(4,crowd),2);
        cfg.PlayerSquadCombatOnly = true;
        Set(a,"Body",new BodyStatus(0,0,3,true,true));
        InjuryVoices.Update(new WorldSnapshot(5,crowd),3);
        cfg.PlayerSquadCombatOnly = false;
        Require(E.InjuryVoicesPlayed == before, "Recycled slot, expired hit or out-of-focus death");
        AccessTools.Method(typeof(R),"HandleRemoteCommand").Invoke(null, new object[]{ "{\"action\": \"injury_shek_maim\"}" });
        Require(E.LastVoiceEvent=="ShekMale:LimbLost" && E.InjuryVoicesPlayed == before,"WebGUI preview routing or telemetry");
        E.StopAll();

        // Voice-cap escalation check: with MaxAudioVoices=2, a non-owner voice + owner's HitPain
        // must still allow that same owner's Death reaction to replace its prior injury slot.
        int savedCap = cfg.MaxAudioVoices;
        cfg.MaxAudioVoices = 2;
        var vOwner = Actor(10, 0, false);
        var vOther = Actor(11, 1, false);
        var capSquad = new[] { vOwner, vOther };
        InjuryVoices.Update(new WorldSnapshot(100, capSquad), 20.0);
        InjuryVoices.Record(new CombatHit { Tick = 100, Victim = vOther.Id, VictimWasAlive = true, Damage = new HitDamage(9, 0, 0) }, 20.01);
        InjuryVoices.Update(new WorldSnapshot(101, capSquad), 20.02);
        InjuryVoices.Record(new CombatHit { Tick = 101, Victim = vOwner.Id, VictimWasAlive = true, Damage = new HitDamage(9, 0, 0) }, 21.05);
        InjuryVoices.Update(new WorldSnapshot(102, capSquad), 21.06);
        Require(E.ActiveVoiceCount == 2, "Expected 2 active voices before cap escalation, got " + E.ActiveVoiceCount);
        Set(vOwner, "Body", new BodyStatus(0, 0, 3, true, true));
        InjuryVoices.Record(new CombatHit { Tick = 102, Victim = vOwner.Id, VictimWasAlive = true, Source = CombatHitSource.Melee, Damage = new HitDamage(30, 0, 0) }, 21.10);
        InjuryVoices.Update(new WorldSnapshot(103, capSquad), 21.11);
        Require(E.LastInjuryEvent == "HumanMale:Death:Cut" && E.ActiveVoiceCount <= 2,
            "Cap blocked owner Death escalation: last=" + E.LastInjuryEvent + " active=" + E.ActiveVoiceCount);
        cfg.MaxAudioVoices = savedCap;
        E.StopAll();
        cfg.BattleVoiceChance=0.42f;
        Console.WriteLine("PASS injury routing: six profiles, publication timing, priority, limb changes, KO, death, cap escalation, no repeats");
    }
    static int Main()
    {
        try { RunChecks(); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    static void RunChecks()
    {
        var h = new Harmony("audio.audit.offline");
        foreach (var name in new[] { "Play", "HeardDistanceSquared", "Stop" }) h.Patch(AccessTools.Method(typeof(ModStreams), name), prefix: new HarmonyMethod(typeof(Probe), name == "HeardDistanceSquared" ? "HearStub" : name + "Stub"));
        AccessTools.Field(typeof(E), "_streams").SetValue(null, RuntimeHelpers.GetUninitializedObject(typeof(ModStreams)));
        foreach (var name in AudioConfig.PresetNames) File.WriteAllText(name + ".json", JsonSerializer.Serialize(AudioConfig.BuildPreset(name)));
        var cfg = AudioConfig.Current;
        TestEmitters(h);
        TestSpeech();
        Console.WriteLine("\nPending flyby after disable and pause (expected zero plays)");
        cfg.PlayerSquadCombatOnly = true;
        E.OnProjectileEvents(new[] { new ProjectileEvent(1, ProjectileChange.Fired, default, new Vector3(-240, 0, 0), Vector3.UnitX, 240, "arrow") });
        var q = (IList)AccessTools.Field(typeof(E), "ScheduledList").GetValue(null);
        Console.WriteLine($"squadOnly=true, no squad: played={play} queued={q.Count}");
        cfg.On = cfg.DynamicAudioOn = cfg.BoltAudioOn = cfg.BoltFlybyOn = false;
        AccessTools.Property(typeof(R), "GamePaused").SetValue(null, true);
        E.ReapAndStep(R.WallSeconds + 1.51);
        Console.WriteLine($"paused, all off: played={play} heard checks={hear} active={E.ActiveVoiceCount} bolts={E.TotalBoltsPlayed}");
        Require(play==0 && q.Count==0, "Flyby escaped after disable or pause");
        E.StopAll();
        AccessTools.Property(typeof(R), "GamePaused").SetValue(null, false);
        AudioConfig.ApplyPreset("combat_balanced"); cfg = AudioConfig.Current;
        Console.WriteLine("\nArmor routing (expected melee, melee, clash)");
        foreach (var absorbed in new[] { 5f, 8f, 14f })
        {
            CombatHit hit = default;
            hit = hit with { Source = CombatHitSource.Melee, VictimPosition = new Vector3((absorbed - 8) * 10, 0, 0), Damage = new HitDamage(10, 0, 0), Absorbed = new ArmourAbsorbed(absorbed, 0, 0) };
            Console.WriteLine($"ArmorMinAbsorb={cfg.ArmorMinAbsorb}, absorbed={absorbed}");
            R.OnCombatHits(new[] { hit });
            Require(lastSource == (absorbed >= cfg.ArmorMinAbsorb ? "ProceduralClashSynth" : "ProceduralMeleeHitSynth"), "Armor threshold");
        }
        if (E.LastError != null) throw new Exception(E.LastError);
        E.StopAll();
        Console.WriteLine("\nPreview polyphony (expected at most two voices)");
        cfg.MaxAudioVoices = 2;
        for (int i = 0; i < 5; i++) E.PlayMidSoundWarpAudition(Vector3.Zero, Vector3.UnitX, R.WallSeconds);
        Require(E.ActiveVoiceCount == 2, "Preview exceeded cap");
        Console.WriteLine($"warp x5, cap=2: active={E.ActiveVoiceCount}");
        E.StopAll();
        cfg.MaxAudioVoices = 10;
        TestInjuries();
        Console.WriteLine("\nFirst observed stuck (expected landing only)");
        var firstStuck = new ProjectileEvent(51, ProjectileChange.Fired, default, new Vector3(75, 0, 0), Vector3.UnitX, 0, "arrow");
        E.OnProjectileEvents(new[] { firstStuck, firstStuck with { Change = ProjectileChange.Landed } });
        Require(E.ActiveVoiceCount == 1 && E.LastBoltEvent.EndsWith(":Landed"), "Landing lost");
        Console.WriteLine($"First stuck event, active {E.ActiveVoiceCount}: {E.LastBoltEvent}");
        E.StopAll();
        Console.WriteLine("\nForward-strike accounting (expected no stamp for rejected play)");
        // Construct a held snapshot with one eligible animation and a warm appearance cache.
        h.Patch(AccessTools.Method(typeof(ModContext), "DrawnAt"), prefix: new HarmonyMethod(typeof(Probe), "AnchorStub"));
        var hostType = typeof(WorldSession).Assembly.GetType("Meitou.Game.GameHost");
        var host = RuntimeHelpers.GetUninitializedObject(hostType);
        var session = RuntimeHelpers.GetUninitializedObject(typeof(WorldSession));
        var snapshot = RuntimeHelpers.GetUninitializedObject(typeof(WorldSnapshot));
        void Put(object target, string name, object val) => AccessTools.Field(target?.GetType() ?? typeof(R), name).SetValue(target, val);
        Put(null, "_gameHostType", hostType);
        Put(host, "Session", session);
        Put(session, "_held", true);
        Put(session, "_heldCurrent", snapshot);
        var look = (CharacterAppearance)RuntimeHelpers.GetUninitializedObject(typeof(CharacterAppearance));
        var cache = AccessTools.Field(typeof(R), "_appearanceWeapons").GetValue(null);
        var info = Activator.CreateInstance(typeof(R).GetNestedType("CachedAppearanceWeapon", BindingFlags.NonPublic));
        Put(info, "Profile", WeaponAcousticProfile.FromClass(WeaponAudioClass.Katana)); Put(info, "Name", "test");
        cache.GetType().GetMethod("AddOrUpdate").Invoke(cache, new[] { look, info });
        var atk = Activator.CreateInstance(typeof(R).GetNestedType("AttackTechInfo", BindingFlags.NonPublic));
        Put(atk, "IsAttack", true); Put(atk, "BlowCount", 1); Put(atk, "Launch0", 0.4f); Put(atk, "Strike0", 0.5f); Put(atk, "Stop0", 0.6f);
        var arr = Array.CreateInstance(atk.GetType(), 1); arr.SetValue(atk, 0); Put(null, "_defAttackInfo", arr);
        var layers = new[] { new AnimationLayer("test", 0.45f, 1) { Definition = 0, Length = 1 } };
        CharacterSnapshot C(int idx, bool attack)
        {
            var ch = (CharacterSnapshot)RuntimeHelpers.GetUninitializedObject(typeof(CharacterSnapshot));
            Put(ch, "<Id>k__BackingField", new CharacterId(idx, 1)); Put(ch, "<WeaponDrawn>k__BackingField", attack); Put(ch, "<Attacking>k__BackingField", attack);
            Put(ch, "<Animations>k__BackingField", layers); Put(ch, "<Appearance>k__BackingField", look);
            Put(ch, "<Position>k__BackingField", new Vector3(32 + (idx % 20), 0, idx / 20));
            return ch;
        }
        var update = AccessTools.Method(typeof(R), "UpdateForwardStrikes").CreateDelegate<Action<object, double>>();
        var refresh = AccessTools.Method(typeof(R), "RefreshSquadPositions").CreateDelegate<Action<object>>();
        cfg.PlayerSquadCombatOnly = true;
        Put(snapshot, "<Characters>k__BackingField", new[] { C(0, true) });
        update(host, 1);
        Require(R.ForwardStrikesFired == 0 && !R.WasForwardStrikeFiredRecently(new Vector3(32,0,0),1.05), "False swing stamp");
        Console.WriteLine($"No squad: ForwardStrikesFired={R.ForwardStrikesFired} totalSwingsPlayed={E.TotalSwingsPlayed} recent={R.WasForwardStrikeFiredRecently(new Vector3(32, 0, 0), 1.05)}");
        cfg.PlayerSquadCombatOnly = false;
        update(host, 1.05);
        Require(R.ForwardStrikesFired == 1 && E.TotalSwingsPlayed == 1, "Eligible retry failed");
        Console.WriteLine($"Eligible again same window: ForwardStrikesFired={R.ForwardStrikesFired} totalSwingsPlayed={E.TotalSwingsPlayed}");
        E.StopAll();
        Array.Clear((Array)AccessTools.Field(typeof(E), "RecentSwings").GetValue(null));
        Console.WriteLine("\nMissing actor (expected release, silence, zero active voices)");
        var context = RuntimeHelpers.GetUninitializedObject(typeof(ModContext));
        var stamp = R.WallSeconds + 1;
        Put(null, "_modContext", context);
        Put(snapshot, "<Characters>k__BackingField", new[] { C(1, true) });
        layers[0] = layers[0] with { Time = 0.38f };
        update(host, stamp - 0.016);
        MakeMove = true;
        layers[0] = layers[0] with { Time = 0.45f };
        update(host, stamp);
        var liveList = (IList)AccessTools.Field(typeof(E), "ActiveVoicesList").GetValue(null);
        if (liveList.Count != 1) throw new Exception("Expected one live swing before removing the actor.");
        var voice = liveList[0]; var stream = (LiveBladeSwingStream)AccessTools.Field(voice.GetType(), "LiveSwing").GetValue(voice);
        var synth = AccessTools.Field(typeof(LiveBladeSwingStream), "_synth").GetValue(stream);
        Put(snapshot, "<Characters>k__BackingField", Array.Empty<CharacterSnapshot>());
        float[] buffer = new float[735]; double energy = 0;
        for (int i = 1; i <= 300; i++)
        {
            update(host, stamp + i / 60.0);
            E.ReapAndStep(stamp + i / 60.0);
            stream.Read(buffer);
            energy = 0;
            foreach (float x in buffer) energy += x * x;
        }
        Require(E.ActiveVoiceCount == 0 && energy == 0, "Missing actor still audible");
        Console.WriteLine($"Synthetic missing actor after 300 frames: active={E.ActiveVoiceCount} released={AccessTools.Field(synth.GetType(), "_released").GetValue(synth)} RMS={Math.Sqrt(energy / 735):F6}");
        E.StopAll();
        Console.WriteLine("\nScan benchmarks with 24 moving actors before the first launch window");
        // Identical synthetic scenes for each loop. No stream starts or real pose resolution are timed.
        foreach (var n in new[] { 194, 1000 })
        {
            var chars = Enumerable.Range(0, n).Select(i => C(i, i < 24)).ToArray();
            Put(snapshot, "<Characters>k__BackingField", chars);
            layers[0] = layers[0] with { Time = 0.1f };
            double now = 10;
            Put(null, "_modContext", null);
            void bench(string label, Action callback)
            {
                const int count = 2000; var elapsed = new double[7]; long total = 0;
                for (int j = 0; j < 500; j++) callback();
                for (int repeat = 0; repeat < 7; repeat++)
                {
                    var sw = Stopwatch.StartNew(); long mem = GC.GetAllocatedBytesForCurrentThread();
                    for (int j = 0; j < count; j++) callback();
                    mem = GC.GetAllocatedBytesForCurrentThread() - mem;
                    elapsed[repeat] = sw.Elapsed.TotalMicroseconds / count; total += mem;
                }
                Array.Sort(elapsed);
                Console.WriteLine($"{n} chars {label} median {elapsed[3]:F2} us, {total / (double)(count * 7):F2} B/scan");
            }
            bench("refresh", () => refresh(host));
            foreach(var member in chars) Put(member,"<Body>k__BackingField",new BodyStatus(1,1,3,false,false));
            var states = Enumerable.Range(0,2048).Select(t => new WorldSnapshot(t,chars)).ToArray();
            int which = 0;
            bench("injury-steady", () => InjuryVoices.Update(states[which++ & 2047], now));
            bench("forward-no-anchors", () => update(host, now += 0.016));
            Put(null, "_modContext", context);
            bench("forward-fixed", () => update(host, now += 0.016));
            bench("forward-moving", () => { delta = 0.1f - delta; update(host, now += 0.016); });
            Console.WriteLine($"anchors={anchor}");
        }
    }
}

