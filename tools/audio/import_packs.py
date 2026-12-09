"""SB-94: cut the chosen CC0 clips out of the downloaded packs, level their loudness and write them into Assets.

Usage: python tools/audio/import_packs.py <folder holding the pack zips>   (needs ffmpeg on PATH)
Zip members are read into a temp folder under their base name only; nothing from a pack is ever executed.
To swap a clip by ear: change its source name below and run again.
"""
import array
import math
import os
import re
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
THIRD = ROOT / "Assets/ThirdParty"
OWN = ROOT / "Assets/_Project/Audio/SFX"
RATE = 44100
PEAK_DB = -6.0      # headroom so several voices at once do not clip
MUSIC_LUFS = -20.0

# destination (under Assets/ThirdParty): (pack, member, active RMS target in dBFS)
SFX = {
    "RubberduckSFX/jump.wav": ("100sfx", "spring_03.ogg", -20),
    "RubberduckSFX/land.wav": ("100sfx", "plop_01.ogg", -22),
    "RubberduckSFX/step.wav": ("100sfx", "plop_02.ogg", -28),
    "RubberduckSFX/bump.wav": ("slime", "slime_12.ogg", -20),
    "RubberduckSFX/squish_bump.wav": ("slime", "slime_09.ogg", -17),
    "RubberduckSFX/fall_off.wav": ("slime", "splash_03.ogg", -19),
    "RubberduckSFX/respawn.wav": ("slime", "bubble_01.ogg", -20),
    "RubberduckSFX/character_pick.wav": ("slime", "bubble_02.ogg", -20),
    "RubberduckSFX/ice_crack.wav": ("100sfx", "glass_01.ogg", -19),
    "RubberduckSFX/pusher_bell.wav": ("100sfx", "bell_02.ogg", -19),
    "Junkala512/overdrive.wav": ("retro512", "sfx_sounds_powerup1.wav", -21),
    "KenneyInterface/hover.wav": ("kenney-interface-sounds", "select_001.ogg", -30),
    "KenneyInterface/click.wav": ("kenney-interface-sounds", "click_001.ogg", -22),
    "KenneyInterface/confirm.wav": ("kenney-interface-sounds", "confirmation_001.ogg", -20),
    "KenneyInterface/back.wav": ("kenney-interface-sounds", "back_002.ogg", -21),
    "KenneyInterface/switch.wav": ("kenney-interface-sounds", "switch_001.ogg", -23),
    "KenneyInterface/scroll.wav": ("kenney-interface-sounds", "scroll_002.ogg", -28),
    "KenneyInterface/open.wav": ("kenney-interface-sounds", "open_001.ogg", -21),
    "KenneyInterface/close.wav": ("kenney-interface-sounds", "close_001.ogg", -21),
    "KenneyInterface/ready.wav": ("kenney-interface-sounds", "toggle_001.ogg", -20),
    "KenneyInterface/join.wav": ("kenney-interface-sounds", "pluck_001.ogg", -20),
    "KenneyInterface/tick.wav": ("kenney-interface-sounds", "tick_001.ogg", -21),
    "KenneyInterface/go.wav": ("kenney-interface-sounds", "bong_001.ogg", -18),
    "KenneyInterface/error.wav": ("kenney-interface-sounds", "error_004.ogg", -21),
}
MUSIC = {
    "Music3xBlast/menu_lobby.ogg": "3xBlast - I'm Biking to School.wav",
    "Music3xBlast/match_l1_l2.ogg": "3xBlast - Skate Fast, Stay in School.wav",
    "Music3xBlast/match_l3_l5.ogg": "3xBlast - 4xTheFloor.wav",
    "Music3xBlast/winner.ogg": "3xBlast - That's What Friends Do.wav",
}


def ffmpeg(*args, data=None):
    return subprocess.run(["ffmpeg", "-v", "error", "-y", *args], input=data, capture_output=True, check=True).stdout


def samples(path):
    """Mono 44.1 kHz floats."""
    return array.array("f", ffmpeg("-i", str(path), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"))


def level(x, target_db):
    """Gain so the loud part (windows within 20 dB of the loudest) sits at the target, peak capped."""
    windows = [math.fsum(v * v for v in x[i:i + 1024]) / len(x[i:i + 1024]) for i in range(0, len(x), 1024)]
    loud = [w for w in windows if w > max(windows) * 0.01]
    rms_db = 10 * math.log10(sum(loud) / len(loud))
    peak_db = 20 * math.log10(max(map(abs, x)))
    gain = 10 ** (min(target_db - rms_db, PEAK_DB - peak_db) / 20)
    return array.array("f", (v * gain for v in x))


def write_wav(x, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    ffmpeg("-f", "f32le", "-ac", "1", "-ar", str(RATE), "-i", "-", "-c:a", "pcm_s16le",
           "-map_metadata", "-1", "-fflags", "+bitexact", str(path), data=x.tobytes())


def main(packs):
    with tempfile.TemporaryDirectory(dir=packs.parent) as tmp:  # same drive as the packs, not C:
        def member(pack, name):
            with zipfile.ZipFile(packs / f"{pack}.zip") as z:
                found = [n for n in z.namelist() if os.path.basename(n) == name and "__MACOSX" not in n]
                target = Path(tmp) / pack / name
                target.parent.mkdir(exist_ok=True)
                target.write_bytes(z.read(found[0]))
            return target

        for dest, (pack, name, db) in SFX.items():
            write_wav(level(samples(member(pack, name)), db), THIRD / dest)

        # Telegraphs keep the old warning (GDD 12.7 timing) and only swap the impact that follows it.
        for dest, old, warning_seconds, impact, db in (
                ("RubberduckSFX/cannon.wav", "sfx_cannon.wav", 1.0, "explosion.ogg", -17),
                ("RubberduckSFX/ring_drop.wav", "sfx_ring_drop.wav", 3.0, "slam_02.ogg", -17)):
            warning = level(samples(OWN / old)[:int(warning_seconds * RATE)], -21)
            write_wav(warning + level(samples(member("100sfx", impact)), db), THIRD / dest)

        # The pack's fanfares are under 0.6 s each: three in a row make the win jingle.
        jingle = array.array("f")
        for n in (2, 3, 1):
            jingle += samples(member("retro512", f"sfx_sounds_fanfare{n}.wav"))
        write_wav(level(jingle, -20), THIRD / "Junkala512/win.wav")

        for dest, name in MUSIC.items():
            source = member("3xblast", name)
            report = subprocess.run(["ffmpeg", "-i", str(source), "-af", "ebur128=peak=true", "-f", "null", "-"],
                                    capture_output=True, text=True, errors="replace").stderr
            loudness = float(re.findall(r"I:\s+(-?[\d.]+) LUFS", report)[-1])
            peak = float(re.findall(r"Peak:\s+(-?[\d.]+) dBFS", report)[-1])
            gain = min(MUSIC_LUFS - loudness, -1.5 - peak)  # static gain: dynamic loudnorm would break the loop
            (THIRD / dest).parent.mkdir(parents=True, exist_ok=True)
            ffmpeg("-i", str(source), "-af", f"volume={gain:.2f}dB", "-ar", str(RATE), "-c:a", "libvorbis",
                   "-q:a", "4", "-map_metadata", "-1", str(THIRD / dest))
            print(f"{dest}: {loudness} LUFS, gain {gain:.1f} dB")

    total = sum((THIRD / d).stat().st_size for d in
                [*SFX, *MUSIC, "RubberduckSFX/cannon.wav", "RubberduckSFX/ring_drop.wav", "Junkala512/win.wav"])
    print(f"total {total / 1e6:.2f} MB")


if __name__ == "__main__":
    main(Path(sys.argv[1]))
