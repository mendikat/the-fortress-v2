// Prepara una copia del juego para grabar: node hooks.mjs carpeta-del-proyecto
// Añade Promo.cs y los pocos cambios que necesita. Si el código del juego ha cambiado y alguno no encaja, lo dice y no sigue.
import { copyFileSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const scripts = join(process.argv[2], "Assets/Scripts");
const hooks = {
  "AutoTest.cs": [
    ["public sealed class AutoTest", "public sealed partial class AutoTest"],
    ['if (only == "final")', 'if (only == "promo")\n            yield return PromoTakes();\n        if (only == "final")'],
  ],
  "Game.cs": [
    ["rng = new System.Random()", "rng = new System.Random(7)"], // siempre las mismas tomas
    ["Hd.Scene(Screen.width, Screen.height * 168 / 200)", "Hd.Scene(Screen.width, Screen.height)"], // sin barra de estado
    ["Stage.Draw(Time.unscaledDeltaTime);\n        if (!show)", "Stage.Draw(0);\n        if (!show)"],
    [
      "view.Draw(this, cam, yaw, Clock, k);",
      "if (AutoTest.PromoCam != null)\n        {\n            AutoTest.PromoCam(cam.transform);\n" +
        "            yaw = cam.transform.eulerAngles.y;\n        }\n        view.Draw(this, cam, yaw, Clock, k);",
    ],
  ],
  "Hud.cs": [
    ["public sealed class Hud", "public sealed partial class Hud"],
    ["    public void Draw()\n    {\n", "    public void Draw()\n    {\n        if (Promo())\n            return;\n"],
    ["Pic(160, 84, T.CROSSHAIR, 1, 1, 168, true);", "{ }"],
  ],
};
for (const [name, edits] of Object.entries(hooks)) {
  const path = join(scripts, name);
  let text = readFileSync(path, "utf8").replaceAll("\r\n", "\n");
  for (const [from, to] of edits) {
    if (text.split(from).length !== 2) throw new Error(`${name}: no encaja «${from}»`);
    text = text.replace(from, () => to);
  }
  writeFileSync(path, text);
}
copyFileSync(join(dirname(fileURLToPath(import.meta.url)), "Promo.cs"), join(scripts, "Promo.cs"));
