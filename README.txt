TimeLight Dynamic Combat Audio [MeitouClient Only] v1.4.3 (Beta / WIP)
=======================================================================

MEITOUCLIENT ONLY (Requires MeitouClient >=0.32.0, verified on official stable 0.52.0; open-ended gameVersion to survive future updates)
This C# code mod requires MeitouClient API 4 and does not run in stock Kenshi or RE_Kenshi.

BETA / WIP & AI DISCLOSURE
This mod is an active work in progress / beta and there may be bugs.
Built with AI-assisted coding and tooling, with open GPL-3.0-or-later source code.
Report bugs and issues on the official MeitouClient Modding Discord:
https://discord.gg/uz6HxCxSWx

WHAT YOU HEAR
Try a katana, a staff and a fragment axe at different game speeds. Five styles
and 13 weapon families change the attack, contact and resonance. Six voice
profiles react to injury, limb loss, knockout and death. The default style is
80s Martial Arts. This package contains combat effects only. Background music
and the show's extra execution samples belong to the broadcast setup.
Speech ducking requires a compatible external dialogue signal.

INSTALLATION
Place the TimeLightDynamicCombatAudio folder inside your Kenshi/mods/ directory and enable
TimeLightDynamicCombatAudio.mod in the MeitouClient launcher.

After extraction check for Kenshi/mods/TimeLightDynamicCombatAudio/meitou.json.
Back up timelight-combat-audio.json before an upgrade. To uninstall, disable the
entry in the launcher and remove only the mod folder.

QUICK CHECK
Load a save and open ~. Run combataudio status, then combataudio duel.
Compare combataudio swing katana with combataudio swing axe.
Run combataudio speedtest warp to hear speed changes within a single sound.

CONTROLS
- In-game: Settings > Mods > TimeLight Dynamic Combat Audio [MeitouClient Only]
- Console (~): combataudio status
  Subcommands: on | off | dynamic <on|off> | preset <combat_balanced|cinematic_duel|subtle_immersive|firewall_only>
               genre <name> | test [robot|armor|parry] | duel | swing <katana|sabre|heavy|hacker|polearm|blunt>
               bolt <arrow|crossbow|harpoon|deflect> | voice <male|female|shek|sf|hive|robot> [effort|parry|shout|hit|heavy|ko|crush|maim|death]
               creature <bonedog|beak|horn|spider|ironspider|gorillo> [attack|impact]
               speedtest <0.25|0.5|1|2|5|warp> | set <key> <value> | clear | save
- Optional WebGUI: python webgui/audio_webgui.py from the mod directory
  Open http://127.0.0.1:9203/ in a browser on the same computer.
  Keep this panel on loopback. It has no sign-in. Windows changes are saved
  immediately to the local mod configuration.
