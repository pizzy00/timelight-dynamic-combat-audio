"""Run with the folder of 44.1 kHz mono samples from DCA_INJURY_PREVIEWS."""
import base64
import json
import subprocess
import sys
from array import array
from pathlib import Path

voices = {"HumanMale":"Human M", "HumanFemale":"Human F", "ShekMale":"Shek M",
          "ShekFemale":"Shek F", "Hive":"Hive", "Robot":"Skeleton"}
reactions = {"HitPain":"Hurt", "HeavyPain":"Heavy hit", "Knockout":"Knockout",
             "LimbCrushed":"Crushed limb", "LimbLost":"Lost limb", "Death":"Death"}
root = Path(__file__).resolve().parents[1]
data = []
for voice, label in voices.items():
    for kind, reaction in reactions.items():
        pcm = (Path(sys.argv[1]) / f"{voice}-{kind}.pcm").read_bytes()
        samples = array("h", pcm)
        if sys.byteorder != "little":
            samples.byteswap()
        step = len(samples) // 32
        bars = [round(100 * max(map(abs, samples[i*step:(i+1)*step])) / 32768) for i in range(32)]
        audio = subprocess.run(["ffmpeg","-v","error","-f","s16le","-ar","44100","-ac","1",
                                "-i","pipe:0","-f","mp3","-b:a","128k","pipe:1"],
                               input=pcm,capture_output=True,check=True)
        data.append(dict(voice=label, kind=reaction, bars=bars, ms=round(len(samples)/44.1),
                         src="data:audio/mpeg;base64,"+base64.b64encode(audio.stdout).decode()))
template = (root / "checks" / "listening_page.html").read_text(encoding="utf-8")
out = root / "showcase" / "injury_reactions.html"
out.write_text(template.replace("/*CLIPS*/",json.dumps(data,separators=(",",":"))),encoding="utf-8")
print(f"Wrote {len(data)} reactions to {out}")
