# `Audio` — music, SFX, voice

🔊 **Plays sound** from game events and listener position. Mute or stub this project and Sim still checksums the same.

|                          |                                   |
|--------------------------|-----------------------------------|
| **Namespace / assembly** | `T1InvRec.Audio`                  |
| **Depends on**           | MonoGame (playback) — **not** Sim |
| **Used by**              | Client                            |

```text
Audio/
├── AudioManager.cs
├── Music/     MusicPlayer
├── SFX/       SfxPlayer (world pan/volume from camera)
└── Voice/     VoicePlayer
```

**Assets:** `content/T1InvRec/Audio/` (see ATTRIBUTION there). This folder is **code**, not WAV/OGG files.

**Rule:** no gameplay decisions (who dies, who harvests) — audio is a sink for events.
