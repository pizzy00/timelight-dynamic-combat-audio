# TimeLight Dynamic Combat Audio [MeitouClient Only]

> **MeitouClient Only (Requires MeitouClient 0.32.0+, verified on 0.46.2):** This C# code mod uses MeitouClient API 4 audio streams (`ModContext.Streams`), projectile feeds (`ModContext.AddProjectileFeed`), combat hit feeds (`ModContext.AddCombatHitFeed`), and runtime hooks. It does **not** work in stock Kenshi or RE_Kenshi.

> **Beta / Work in Progress:** This mod is an active work in progress and there may be bugs. Please report bugs and issues on the official MeitouClient Modding Discord: https://discord.gg/uz6HxCxSWx

> **AI & Open Source Disclosure:** Built with AI-assisted coding and tooling, with open GPL-3.0-or-later source code.

## Try it in a minute

Extract the ZIP into your Kenshi `mods` directory. The resulting path should be `mods/TimeLightDynamicCombatAudio/meitou.json`. Enable `TimeLightDynamicCombatAudio.mod` in the MeitouClient launcher and load a save. `meitou.json` uses open-ended compatibility (`>=0.32.0`) so future MeitouClient releases load it automatically unless an API change requires an update. Verified on [official Windows 0.46.2](https://github.com/VlcekM/MeitouClient/releases/tag/v0.46.2).

Open the console with `~` and run `combataudio status`, then `combataudio duel`. Try `combataudio swing katana`, `combataudio swing axe` and `combataudio speedtest warp`. The speed test changes preview playback. For a comparison during a fight, toggle `combataudio off` and `combataudio on`. Those switches save your preference. Back up `timelight-combat-audio.json` before replacing an existing installation.

The mod generates combat sound effects. Music and the broadcast-only execution samples are separate from this download.

## Features

- **Five sound styles and 13 weapon families.** Choose 80s Martial Arts (default), 90s American Ninja, Realistic, Samurai Kurosawa or Anime Hyper. Run `combataudio genre` to list the console names.

- **Weapon-Aware Procedural Sword Swings:** Real-time aerodynamic wake, Strouhal trailing-edge vortex whistle, and forged-steel air sheen scaled to each fighter's FCS `WeaponData` (`Katana`, `Sabre`, `Heavy`, `Hacker`, `Polearm`, `Blunt`), giving Heavy, Blunt, and Polearm weapons real swing audio. Tracks `CombatTechnique` forward strike blow windows (`ForwardStrikeOnly`) with silent back-draws by default (`BackDrawAudioScale = 0.0`).
- **Warm Forged-Steel Clashes, Armor Clangs, Melee Cuts & Robot Arcs:** Multi-mode damped steel resonance, body punch, edge scrape, and controlled spark sizzle, plus direct `CharacterSounds.Blocked` fallback and `AddCombatHitFeed` melee/armor/robot impacts.
- **Arrows, Crossbow Bolts & Harpoon Turrets:** Launch twang, moving 3D stereo Doppler fly-bys (`ModStreams.Move`), ground thwack-twang, flesh impacts, and armor deflection ricochets.
- **Sex & Race Matched Battle Voices:** 3-formant vocal-tract synthesizer (`Human Male`, `Human Female`, `Shek Male`, `Shek Female`, `Hive`, `Robot`) with per-character pitch fingerprints and anti-chipmunk game-speed scaling.
- **Injury reactions** include a quick flinch, heavy pain, knockout, crushed limb, lost limb and death. Actual health changes decide severe reactions. A newly seen corpse, an existing injury or a prosthetic swap stays silent. Humans catch their breath, Shek growl, Hivers chirr and Skeletons wind down. Race record, character, damage type, severity and speed change the performance.
- **Creature Combat Foley:** Distinct procedural foley for `Bonedog`, `BeakThing`, `HornedBeast`, `SkinSpider`, `IronSpider`, and `Gorillo`.
- **Real-Time Varispeed Slow-Mo & Turbo:** 4-point cubic-Hermite speed adjustment across `0.12x` bullet time through `20x` turbo, plus smooth click-free pause freeze (`0x`).
- **On-Camera & Player-Squad Combat Focus:** Focuses dynamic combat audio on camera and player squad fights (`OnCameraAndSquadAudioOnly = true`), with an optional `PlayerSquadCombatOnly` mode to mute all third-party NPC skirmishes.
- **Town and lockpicking filters.** Mute recognized workshop, machinery and lockpicking events independently. The `firewall_only` preset keeps the filters while disabling procedural sounds. Turning the entire mod off disables both filters. Separate audio mods can still play their own effects.
- **Optional speech ducking.** With a compatible dialogue signal the mod lowers its effects by 16 dB by default. It does not detect arbitrary voices in the game mix. An external speech integration can publish `timelight_tts_duck.json` beside the active configuration with `active` set to true and `until` set to the speech end time in Unix seconds. The optional panel also accepts a speech event stream through `COMBAT_AUDIO_TTS_EVENTS_URL`.

## Controls

Preview the six injury types with the **Injury voices** panel on port 9203 or run `combataudio voice hive maim`. Replace `hive` with `male`, `female`, `shek`, `sf` or `robot`. Valid injury actions are `hit`, `heavy`, `ko`, `crush`, `maim` and `death`. Previews play in the game. The [listening page](showcase/injury_reactions.html) in the source download plays 36 previews locally.

Ordinary reactions start at 4 delivered damage and become heavy at 18. Knockouts require a hit. Death and limb loss can also follow delayed health changes within earshot. The most serious reaction wins a simultaneous batch, with nearby characters winning ties. The existing voice chance, volume, focus, polyphony and speech ducking controls apply. Critical reactions have a separate cooldown to avoid losing a death to an attack grunt. Setting battle voice chance to zero silences live reactions.

- **In-Game Settings:** `Settings > Mods > TimeLight Dynamic Combat Audio [MeitouClient Only]`
- **DevConsole Command (`~`):** `combataudio [status|on|off|dynamic <on|off>|preset <name>|genre <name>|test [robot|armor|parry]|duel|swing <class>|bolt <kind>|voice <who> [kind]|creature <class> [attack|impact]|speedtest <0.25|0.5|1|2|5|warp>|set <key> <value>|clear|save]`
- **Optional Live WebGUI:** Run `python webgui/audio_webgui.py` and open `http://127.0.0.1:9203/`.

The optional Python 3 control panel binds to this computer by default. Keep it on loopback. It has no sign-in. Changes to sliders update the live configuration immediately. On a standard Windows installation that file is also the saved mod configuration.

## Build and checks

Use the .NET 9 SDK. Replace the example directory with the extracted official client folder that contains `MeitouClient.dll`.

```powershell
$gameDir = 'C:\Games\Meitou-0.46.2-win-x64'
dotnet build -c Release "-p:GameDir=$gameDir"
dotnet run --project checks/CombatAudioChecks.csproj -c Release
python -B checks/check_webgui.py
.\checks\Run-RuntimeAudit.ps1 -GameDir $gameDir
```

The installable folder is `out/TimeLightDynamicCombatAudio`. Keep the client assemblies in the game directory. A clean package contains only the mod DLL, its manifest and marker, three text files and the two panel files.
