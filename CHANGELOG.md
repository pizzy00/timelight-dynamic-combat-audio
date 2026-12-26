# Changelog

All notable changes to TimeLight Dynamic Combat Audio [MeitouClient Only].

## 1.4.3 (2026-12-26, Beta)

- Removed the upper `<0.52.0` cap from `meitou.json` (`gameVersion` is now `>=0.32.0`) so future MeitouClient updates keep loading the mod without waiting on a manifest bump.
- Updated `TimeLightDynamicCombatAudio.mod` description from `1.4.0` to `1.4.3` via `package/make-mod-file.ps1`.
- Hardened `WwisePlayer.TryGetGroupValue` delegate binding so a future signature change disables only the switch lookup instead of preventing `WwisePlayer.PostNow` from patching.
- Rebuilt cleanly against official stable MeitouClient 0.52.0 (0 warnings, 0 errors); verified all Harmony target methods and parameter names on 0.52.0.

## 1.4.2 (2026-12-26, Beta)

- Updated `CharacterSounds.Fire` Harmony lookup to try the MeitouClient 0.51.0 4-parameter overload `(Entry, AnimationSoundEvent, float, bool)` first with automatic fallback to the 3-parameter overload `(Entry, AnimationSoundEvent, float)`.
- Updated `WwisePlayer.PostNow` Harmony lookup to try the MeitouClient 0.51.0 5-parameter overload `(uint, ulong, double, uint, float)` first with automatic fallback to the 4-parameter overload `(uint, ulong, double, uint)`.
- Updated `meitou.json` `gameVersion` range to `>=0.32.0 <0.52.0` and rebuilt cleanly against official stable MeitouClient 0.51.0.

## 1.4.1 (2026-12-23, Beta)

- Removed the restrictive `<0.43.4` upper cap from `meitou.json` (`gameVersion` is now `>=0.32.0`) so MeitouClient updates load the mod automatically without needing a version bump on every release unless an API change breaks compatibility.
- Rebuilt and verified on official stable MeitouClient 0.46.2 (with backward-compatibility check on 0.45.0).
- Includes voice-cap escalation protection so critical KO, limb-crushed, limb-loss, and death reactions are never starved by prior ordinary hurt voices from the same character.

## 1.4.0 (Beta)

- Target MeitouClient 0.43.3. The earlier show build used 0.30.2.
- Preserve unrelated settings during partial control-panel changes. Show failed writes, serialize edits and keep local controls on loopback by default.
- Reject invalid presets, sound styles and non-finite console values. Avoid saving the same config twice when the live and installed paths match.

- Add light and heavy hurt, knockout, crushed limb, limb loss and death reactions across six voice profiles. Vary the sound with race record, damage, breath, pitch, timing and game speed.
- Compare nearby health snapshots after hits. Keep existing injuries, dead bodies and prosthetic changes quiet. Prioritize severe reactions and fade out a previous hurt sound from the same character.
- Use the humanoid race record for impact material so a prosthetic alone does not identify a character as a Skeleton.
- Add WebGUI and console previews, a live injury counter and a separate last injury readout.

## 1.3.3 (2026-12-15, Beta)

- Target the stream's MeitouClient 0.30.2 build. Keep the 80s Martial Arts preset and -16 dB speech ducking.
- Release stale swing audio, skip early crowd scans, stamp successful swings by owner and honor the configured armor threshold.
- Cancel stale projectile cues, separate previews from live playback, preserve landing sounds and enforce the warp preview voice cap.
- Deduplicate suppressed emitter attempts, expose emitterRetries, sweep on enable or world change and identify four biome transitions.
- Isolate speech file reads, duck at first render, retry failed signal writes and align the cinematic preset across controls.

## 1.3.2 (2026-12-15, Beta)

- **Town Water-Well, Still, Windmill & Farming Noise Firewall:**
  - Expanded `TownHammerFilter` to mute all 10 additional rhythmic town utility/machinery emitters (`Water_Well`, `Water_Tank`, `Rum_Still`, `BioFuel`, `Oven`, `Battery_Bank`, `Light_Hum`, `Ceiling_Fan`, `Windmill_Large`, `Windmill_Small`) and `Character_Farm` loops while keeping natural ambience (`Fire`, `Corpse_Flies`, `Sun_Beams`) intact.
  - Added periodic 1.5s background sweep in `WorldEmittersUpdatePrefix` so swapped town emitters with matching active counts are still caught and stopped cleanly.

## 1.3.1 (2026-12-14, Beta)

- **Instant Sample-0 Dialog / TTS Audio Ducking & Full Speech Coverage:**
  - Fixed `LiveBladeSwingSynth` starting every newly triggered sword swing unducked (`_duckEnv = 1f`), so active speech now ducks incoming swing transients immediately from sample 0 with zero initial blast.
  - Deepened default `TtsDuckingDb` from `-10 dB` to `-16 dB` (range expanded to `-30 dB .. 0 dB`) with fast click-free ~5 ms attack slew and smooth release, plus an extra `-6 dB` attenuation on procedural combat battle shouts/grunts so they never talk over spoken dialogue.
  - Upgraded `AudioRuntime.PollTtsSpeaking()` to 20 Hz polling with a `0.45s` between-line hangover hold and added live SSE `event: say` monitoring in `webgui/audio_webgui.py` (`/tmp/meitou-ctl/timelight_tts_duck.json`), covering Crew, Narrator, Host/Ava, and audible thought dialogue even when portrait overlays are inactive.

## 1.3.0 (2026-12-13, Beta)

- **Combat Audio Genres (5 Cinema Styles, Default `80s_martial_arts`):**
  - Added selectable `AudioGenre` in Mod Settings, DevConsole (`combataudio genre <name>`), and WebGUI (`:9203`), preserving `80s_martial_arts` as the show default:
    - `80s_martial_arts`: classic 80s kung-fu movie whip-air Q, singing steel shimmer, martial arts fist/kick whips, and signature leather/bamboo punch slap transients.
    - `90s_american_ninja`: exaggerated VHS action-ninja metallic *SHING* blade sheen, extended parry ring with 34 ms slapback metal bounce, and heavy bass punch.
    - `realistic`: grounded historical foley with natural air displacement, short hand-damped steel clacks, and dry physical armor/flesh thuds.
    - `samurai_kurosawa`: poised *chanbara* *tachikaze* slit cut, pure *tamahagane* parry steel ring, and taiko-deep sub impacts.
    - `anime_hyper`: stylized high-speed hyper-slash sweeps, dual-harmonic blade sing, and explosive impact sub-drops.
- **13 Distinct Sword, Weapon & Martial Arts Acoustic Families:**
  - Expanded weapon classification (`WeaponSoundFamily`) across `SoundProfileFromPostfix` and `ResolveWeaponFromAppearance` for Katana, Nodachi, Wakizashi/Ninja Blade, Sabre, Ringed Sabre (with animated kung-fu ring-jingle shimmer on swings and parries), Heavy Plank/Falling Sun, Fragment Axe, Paladin Cross/Cleaver, Polearm Blade, Heavy Polearm, Wooden Bo-Staff (authentic damped wood *CLACK* clashes with zero metallic ring), Jitte/Iron Club, and Unarmed Martial Arts fist/kick whips.

## 1.2.0 (2026-12-13, Beta)

- **Zero-Static Varispeed Slow-Mo & Expanded Sound Variety:**
  - Upgraded `LiveBladeSwingSynth` with Hermite-interpolated varispeed air-grain noise (`NextSmoothAir` / `NextSmoothVortex`) across 6 non-repeating acoustic archetypes (`TachikazeWhistle`, `DeepSweep`, `WhipSnap`, `TwinAirFlutter`, `HollowWhoosh`, `SteelSing`) and pitch-bias alternation, eliminating 44.1 kHz static hiss and brick-wall saturation in slow motion (`0.15x` / `0.25x`).
  - Replaced `VarispeedProcessor` double-saturation with a clean speed-tracked tape warmth lowpass and transparent headroom limiter.
  - Upgraded `ProceduralClashSynth` with 5 non-repeating sword parry sub-styles (`CleanParry`, `EdgeBind`, `CrossguardLock`, `DeflectPing`, `ChatterClash`), pink excitation, and crystalline damped spark shimmer partials (zero static crackle clicks in slow motion).
  - Upgraded `ProceduralMeleeHitSynth` with 4 non-repeating styles (`CrispSlice`, `ArmorClangCut`, `HeavyBluntCrush`, `GrazeRip`), pitched sub-bass thud pitch-drop, and damped steel-armor modal resonances.

## 1.1.1 (2026-12-12, Beta)

- **Strict Forward-Strike-Only Default (Zero Pull-Back / Wind-Up Sound):**
  - Defaulted `BackDrawAudioScale = 0.0` across all active presets (including `cinematic_duel`) and silenced vanilla Wwise back-draw events cleanly before any fallback voice/swing fires when `ForwardStrikeOnly` is enabled.
  - Added 3D blade-retreat vector gating (`BackDrawsBlocked3D` counter) in `AudioRuntime.UpdateForwardStrikes` so backward blade wind-up / pull-back strokes away from the opponent are muted by default while forward attack acceleration strokes stay crisp at up to 120 Hz.
  - Clarified `Forward strikes only (mute back-draws)` toggle and hint so players can turn it OFF anytime to hear all strokes, including back-draws.

## 1.1.0 (2026-12-12, Beta)

- **Up-to-120 Hz 3D Blade-Locked Continuous Audio (`LiveBladeSwingSynth`):**
  - Moved forward strike & live blade tracking into `ParticleRenderer.Prepare` (`0.008s` cadence cap -> locks 1:1 to 60 Hz, 90 Hz, or 120 Hz render frames instead of being throttled to 30 Hz).
  - Samples real drawn 3D weapon hilt & tip positions via `ModContext.DrawnAt(EffectAnchor.Weapon(...))` every render frame so swing whoosh loudness, vortex whistle pitch, and 3D stereo panning track the physical blade tip in real time.
  - Added instant impact cutoffs (`CutOffNearbyLiveSwings`) so active blade swings cut cleanly straight into the forged-steel clash when a parry or hit connects.
  - Suppresses slow-motion vanilla Wwise fixed-1.0x swing SFX while dynamic blade audio is active, and enables `ReplaceVanillaSwings = true` by default in the `cinematic_duel` preset.
- **Fast Render-Frame Varispeed Tracking & Windows Config Fix:**
  - Moved `UpdateGameSpeed` into the 120 Hz render-frame hook with asymmetric 32 ms drop / 65 ms rise exponential smoothing so slow-mo transitions bend pitch immediately.
  - Added the `screenPixels < 400000f` secondary-pass guard to `ParticlePreparePostfix`, widened non-squad on-camera focus reach to `340f` (`1.04` NDC margin), and guarded `LinuxCtlDir` with `!OperatingSystem.IsWindows()`.

## 1.0.0 (2026-12-12, Beta)

- **Standalone Extraction & Clean Architecture:**
  - Extracted the procedural dynamic combat audio engine, varispeed slow-mo DSP, TTS voice ducking, and Wwise town hammer/lockpick mute firewall into a dedicated standalone mod (`timelight-dynamic-combat-audio`, `TimeLightDynamicCombatAudio.dll`, `apiVersion: 4`).
  - Registered official API 4 DevConsole command `combataudio` via `ModContext.AddConsoleCommand`.
  - Added dedicated standalone live WebGUI (`webgui/audio_webgui.py`, port `9203`).
- **Warmer Forged-Steel Clash Timbre:**
  - Re-tuned `ProceduralClashSynth` to eliminate harsh high-frequency shock/clicking on rapid town parries: warmer impact transient (`1850 Hz`), richer forged-steel body punch, smoother blade scrape (`2600-4200 Hz` down to `1300-2400 Hz`), lower spark-crackle level on steel parries, and natural `22-88 ms` modal decay.
- **100% Muted Lockpicking & Always-On Wwise Firewall:**
  - Lockpicking (`Character_Unlock`, `Character_Unlock_Fail`, `Character_Unlock_Success`, `Character_Lock`) is 100% silenced at both `CharacterSounds.SetLoop` and `WwisePlayer.PostNow` with zero replacement clicks.
  - Town hammer, workshop, Hive Robotics bench, mine, and training dummy Wwise muting (`MuteTownHammerAudio`) plus lockpick muting (`FixLockpickAudio`) remain active even when `DynamicAudioOn = false` or in the `firewall_only` preset.
- **Tighter Combat Focus & Crowd Spacing:**
  - Added `PlayerSquadCombatOnly` option, tightened non-squad on-camera frustum focus (`<= 22 m` center frustum, `1.6x` cooldown and `-2.5 dB` trim on third-party NPC fights), and defaulted `BackDrawAudioScale = 0.0` (silent back-draws) with `SwingCooldownMs = 110` and `ClashCooldownMs = 140`.
