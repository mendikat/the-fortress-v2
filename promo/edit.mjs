// Monta el vídeo: node promo/edit.mjs carpeta-de-tomas [ruta-de-ffmpeg] [salida.mp4]
// Las tomas las hace capture/record.ps1. El resultado queda en promo/the-fortress-promo.mp4.
import { spawnSync } from "node:child_process";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const [takes, ffmpeg = "ffmpeg", out = join(here, "the-fortress-promo.mp4")] = process.argv.slice(2);
if (!takes) throw new Error("Falta la carpeta de las tomas");
const fps = 60,
  total = 30;

// toma, segundo de la toma en el que empieza, segundo del vídeo en el que acaba y velocidad.
// Los cortes caen en los golpes de la música.
const cuts = [
  ["agua", 0, 5.1],
  ["puente", 0.3, 7.42],
  ["ataud", 0.3, 9.85],
  ["zombis", 0.4, 12.12],
  // un plano de cada nivel
  ["carcel", 0.4, 12.42, 2],
  ["arena", 0.4, 12.71, 2],
  ["biblioteca", 0.4, 13.0, 2],
  ["granpuente", 0.4, 13.3, 2],
  ["catacumbas", 0.4, 13.59, 2],
  ["abadia", 0.4, 13.88, 2],
  ["cantera", 0.4, 14.17, 2],
  ["jardines", 0.9, 14.46, 2],
  ["combate", 0.3, 15.05],
  ["escopeta", 0.3, 15.63],
  ["tesla", 0.3, 16.2],
  ["cohete", 0.45, 16.98],
  ["jefe", 1.18, 19.2],
  ["muelle", 0, 21.47],
  ["barca", 0, 23.8],
  ["luna", 0, 26.1],
  ["castillo", 0, total],
];

const args = [],
  f = [];
let n = 0;
const input = (...a) => (args.push(...a), n++);

let from = 0;
const pics = [];
for (const [name, start, end, speed = 1] of cuts) {
  const frames = Math.round(end * fps) - Math.round(from * fps);
  const v = input("-ss", start, "-i", join(takes, name + ".mp4"));
  f.push(`[${v}:v]setpts=(PTS-STARTPTS)/${speed},fps=${fps},trim=end_frame=${frames},setpts=PTS-STARTPTS,format=gbrp[v${v}]`);
  pics.push(`[v${v}]`);
  from = end;
}
f.push(
  `${pics.join("")}concat=n=${pics.length}:v=1:a=0,fade=t=in:st=0:d=0.5,` +
    // el cañonazo del Señor acaba en blanco y de ahí sale el muelle
    `fade=t=in:st=19.2:d=0.7:color=white:enable='between(t,19.19,20)'[film]`,
);
// los textos se han grabado sobre negro (T) y sobre blanco (B): la imagen se ve a través de ellos en B - T
const [b1, b2, w1, w2] = ["negro-1", "negro-2", "blanco-1", "blanco-2"].map((t) => input("-i", join(takes, `textos-${t}.mp4`)));
f.push(
  `[${b1}:v][${b2}:v]concat,format=gbrp,split[t1][t2]`,
  `[${w1}:v][${w2}:v]concat,format=gbrp[b]`,
  `[b][t1]blend=all_mode=subtract[through]`,
  `[film][through]blend=all_mode=multiply[under]`,
  `[under][t2]blend=all_mode=addition,fade=t=out:st=29.35:d=0.6,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v]`,
);

const song = input("-i", join(here, "music/the-castle-stone.wav"));
f.push(`[${song}:a]apad=whole_dur=${total},atrim=0:${total}[a]`);

const r = spawnSync(
  ffmpeg,
  [
    "-v", "error", "-y", ...args, "-filter_complex", f.join(";"), "-map", "[v]", "-map", "[a]", "-t", total, "-r", fps,
    "-c:v", "libx264", "-preset", "medium", "-crf", 18, "-maxrate", "16M", "-bufsize", "32M",
    "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
    "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", out,
  ].map(String),
  { stdio: "inherit" },
);
process.exit(r.status ?? 1);
