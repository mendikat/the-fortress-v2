// Monta el vídeo: node promo/edit.mjs carpeta-de-tomas [ruta-de-ffmpeg] [salida.mp4]
// Las tomas (.mp4 y .f32) las hace capture/record.ps1. El resultado queda en promo/the-fortress-promo.mp4.
import { spawnSync } from "node:child_process";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const [takes, ffmpeg = "ffmpeg", out = join(here, "the-fortress-promo.mp4")] = process.argv.slice(2);
if (!takes) throw new Error("Falta la carpeta de las tomas");
const fps = 60,
  total = 30;

// toma, segundo de la toma en el que empieza, segundo del vídeo en el que acaba, volumen de sus efectos
const cuts = [
  ["tormenta", 0.1, 3.0, 0.4],
  ["granadero", 0.6, 4.9, 0],
  ["catacumbas", 0.8, 7.0, 0],
  ["celda", 0.5, 10.7, 0],
  ["carcelero", 1.9, 11.75, 0],
  ["foso", 0.5, 12.6, 0],
  ["murallas", 1, 13.6, 0],
  ["antorcha", 0.2, 17.3, 0],
  ["jefe", 1.6, 19.3, 0],
  ["carrera", 0.3, 21.4, 0],
  ["combate", 0.25, 22.6, 0.2],
  ["escopeta", 0.6, 23.7, 0.2],
  ["tesla", 0.25, 24.9, 0.2],
  ["cohete", 0.2, 26.3, 0.35],
  ["titulo", 0.35, 30, 0],
];
// en qué segundo entra cada frase de voice/
const voice = [0.8, 7.0, 10.6, 13.6, 17.2, 21.3];

const args = [],
  f = [];
let n = 0;
const input = (...a) => (args.push(...a), n++);

let from = 0;
const pics = [],
  fx = [];
for (const [name, start, end, vol] of cuts) {
  const frames = Math.round(end * fps) - Math.round(from * fps);
  const v = input("-ss", start, "-i", join(takes, name + ".mp4"));
  f.push(`[${v}:v]trim=end_frame=${frames},setpts=PTS-STARTPTS,format=yuv444p[v${v}]`);
  pics.push(`[v${v}]`);
  if (vol) {
    const a = input("-f", "f32le", "-ar", 48000, "-ac", 2, "-i", join(takes, name + ".f32"));
    const len = frames / fps + (name === "cohete" ? 1.5 : 0.25); // la explosión sigue sonando sobre el título
    f.push(
      `[${a}:a]atrim=${start}:${start + len},asetpts=PTS-STARTPTS,volume=${vol},afade=t=out:st=${len - 0.25}:d=0.25,` +
        `adelay=${Math.round(from * 1000)}:all=1[x${a}]`,
    );
    fx.push(`[x${a}]`);
  }
  from = end;
}
// despierta en la celda con un fundido y el título sale de un fogonazo
f.push(
  `${pics.join("")}concat=n=${pics.length}:v=1:a=0,fade=t=in:st=0:d=0.8,` +
    `fade=t=out:st=6.75:d=0.25:enable='lt(t,7)',fade=t=in:st=7:d=0.7:enable='between(t,7,8)',` +
    `fade=t=in:st=26.3:d=0.5:color=white:enable='between(t,26.3,27)',` +
    `vignette=PI/5.5,fade=t=out:st=29.3:d=0.7,format=yuv420p[v]`,
);

// la música del inicio de nivel, tal cual la lee el juego: 8 bits, mono, 22222 Hz
const m = input("-f", "u8", "-ar", 22222, "-ac", 1, "-i", join(here, "../Assets/StreamingAssets/fort/ORGAN.RAW"));
f.push(
  `[${m}:a]aresample=48000,pan=stereo|c0=c0|c1=c0,atrim=0:${total},afade=t=in:d=0.3,afade=t=out:st=28.3:d=1.7,volume=0.8[music]`,
);

const words = voice.map((at, i) => {
  const a = input("-i", join(here, "voice", `${i + 1}.wav`));
  f.push(`[${a}:a]aresample=48000,adelay=${at * 1000}:all=1[w${i}]`);
  return `[w${i}]`;
});
f.push(
  `${words.join("")}amix=inputs=${words.length}:normalize=0:duration=longest,rubberband=pitch=0.92,highpass=f=70,` +
    `bass=g=3:f=150,treble=g=1.5:f=5000,acompressor=threshold=-20dB:ratio=3:attack=8:release=160:makeup=1.6,` +
    `aecho=0.9:0.5:55|110|190:0.16|0.1|0.06,pan=stereo|c0=c0|c1=c0,apad=whole_dur=${total},asplit[voice][key]`,
);
// la música y los efectos bajan mientras habla el narrador
f.push(`[music]${fx.join("")}amix=inputs=${1 + fx.length}:normalize=0:duration=longest[under]`);
f.push(`[under][key]sidechaincompress=threshold=0.025:ratio=8:attack=25:release=400[bed]`);
f.push(
  `[bed][voice]amix=inputs=2:normalize=0:duration=longest,atrim=0:${total},` +
    `loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000,alimiter=limit=0.79:level=disabled[a]`,
);

const r = spawnSync(
  ffmpeg,
  [
    "-v", "error", "-y", ...args, "-filter_complex", f.join(";"), "-map", "[v]", "-map", "[a]", "-t", total,
    "-c:v", "libx264", "-preset", "medium", "-crf", 19, "-maxrate", "16M", "-bufsize", "32M",
    "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", out,
  ].map(String),
  { stdio: "inherit" },
);
process.exit(r.status ?? 1);
