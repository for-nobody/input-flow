import { spawnSync } from "node:child_process";
import { mkdtempSync, mkdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const [renderer, executable] = process.argv.slice(2);
if (!["inkscape", "chromium"].includes(renderer) || !executable) {
    console.error("Usage: node scripts/export-artworks.mjs inkscape|chromium <executable>");
    process.exit(2);
}

const root = fileURLToPath(new URL("../", import.meta.url));
const settings = "apps/settings-winui/InputFlow.Settings/Assets";
const tasks = [];
const outputs = [];
const app = "artworks/brand/logo-layered.svg";
const symbol = "artworks/brand/logo-symbol.svg";

function png(input, width, height = width, fit = Math.min(width, height)) {
    const task = { input, width, height, fit };
    tasks.push(task);
    return task;
}

function ico(path, input, sizes) {
    outputs.push({ path, frames: sizes.map(size => png(input, size)) });
}

ico(`${settings}/AppIcon.ico`, app, [16, 20, 24, 32, 40, 48, 64, 128, 256]);
for (const theme of ["dark", "light"]) {
    for (const state of ["rules-active", "touchpad-active", "all-active", "paused", "warning", "error"]) {
        ico(`${settings}/Status/${theme}-${state}.ico`,
            `artworks/icons/tray/${theme}/${state}.svg`, [16, 20, 24, 32, 40, 48]);
    }
}

for (const [name, width, height, fit] of [
    ["BrandSymbol.png", 128, 128, 128],
    ["LockScreenLogo.scale-200.png", 48, 48, 48],
    ["SplashScreen.scale-200.png", 1240, 600, 288],
    ["Square150x150Logo.scale-200.png", 300, 300, 300],
    ["Square44x44Logo.scale-200.png", 88, 88, 88],
    ["Square44x44Logo.targetsize-24_altform-unplated.png", 24, 24, 24],
    ["Square44x44Logo.targetsize-48_altform-lightunplated.png", 48, 48, 48],
    ["StoreLogo.png", 50, 50, 50],
    ["Wide310x150Logo.scale-200.png", 620, 300, 250],
]) {
    outputs.push({ path: `${settings}/${name}`, frames: [
        png(name === "BrandSymbol.png" ? symbol : app, width, height, fit),
    ] });
}

const temp = mkdtempSync(join(tmpdir(), "inputflow-artworks-"));
try {
    const images = render();
    for (const { path, frames } of outputs) {
        const destination = join(root, path);
        const bytes = frames.map(task => images[tasks.indexOf(task)]);
        mkdirSync(join(destination, ".."), { recursive: true });
        writeFileSync(destination, path.endsWith(".ico") ? makeIco(frames, bytes) : bytes[0]);
        console.log(path);
    }
} finally {
    rmSync(temp, { recursive: true, force: true });
}

function run(args) {
    const result = spawnSync(executable, args, { encoding: "utf8", maxBuffer: 32 * 1024 * 1024 });
    if (result.error || result.status !== 0) {
        throw new Error(result.error ?? result.stderr ?? `Renderer exited ${result.status}`);
    }
    return result.stdout;
}

function render() {
    const inputs = tasks.map(({ input, width, height, fit }) => {
        const source = readFileSync(join(root, input));
        // A square SVG rendered directly retains its native viewBox. For wide
        // resources a wrapper centers the unmodified image on a transparent canvas.
        if (width === fit && height === fit) {
            return source.toString("utf8");
        }
        const art = source.toString("utf8").match(/<svg\b[\s\S]*<\/svg>/u)[0];
        const inset = art.replace(/^<svg\b[^>]*>/u, opening => opening
            .replace(/\s(?:width|height)="[^"]*"/gu, "")
            .replace("<svg", `<svg x="${(width - fit) / 2}" y="${(height - fit) / 2}" width="${fit}" height="${fit}"`));
        return `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}">${inset}</svg>`;
    });
    if (renderer === "inkscape") {
        console.log(run(["--version"]).trim());
        return inputs.map((svg, index) => {
            const input = join(temp, `${index}.svg`);
            const output = join(temp, `${index}.png`);
            writeFileSync(input, svg);
            const { width, height } = tasks[index];
            run([input, "--export-area-page", "--export-background-opacity=0",
                `--export-width=${width}`, `--export-height=${height}`, `--export-filename=${output}`]);
            return readFileSync(output);
        });
    }
    const sources = inputs.map((svg, index) => ({
        width: tasks[index].width,
        height: tasks[index].height,
        data: Buffer.from(svg).toString("base64"),
    }));
    const page = join(temp, "export.html");
    writeFileSync(page, `<!doctype html><meta charset="utf-8"><pre></pre><script>
        const sources = ${JSON.stringify(sources)};
        Promise.all(sources.map(async ({width, height, data}) => {
            const art = new Image();
            art.src = "data:image/svg+xml;base64," + data;
            await art.decode();
            const canvas = document.createElement("canvas");
            canvas.width = width;
            canvas.height = height;
            canvas.getContext("2d").drawImage(art, 0, 0, width, height);
            return canvas.toDataURL("image/png").split(",")[1];
        })).then(images => document.querySelector("pre").textContent = JSON.stringify(images))
            .catch(error => document.querySelector("pre").textContent = String(error));
    </script>`);
    const result = run(["--headless", "--disable-gpu", "--disable-background-networking",
        "--no-first-run", "--virtual-time-budget=12000", "--dump-dom",
        `--user-data-dir=${join(temp, "profile")}`, pathToFileURL(page).href]);
    const output = result.match(/<pre>([^<]*)<\/pre>/u)?.[1];
    if (!output?.startsWith("[")) {
        throw new Error(`Chromium did not render the source SVGs: ${output ?? "no output"}`);
    }
    return JSON.parse(output).map(bytes => Buffer.from(bytes, "base64"));
}

function makeIco(frames, images) {
    const header = Buffer.alloc(6 + frames.length * 16);
    header.writeUInt16LE(1, 2);
    header.writeUInt16LE(frames.length, 4);
    let offset = header.length;
    frames.forEach(({ width, height }, index) => {
        const entry = 6 + 16 * index;
        header[entry] = width % 256;
        header[entry + 1] = height % 256;
        header.writeUInt16LE(1, entry + 4);
        header.writeUInt16LE(32, entry + 6);
        header.writeUInt32LE(images[index].length, entry + 8);
        header.writeUInt32LE(offset, entry + 12);
        offset += images[index].length;
    });
    return Buffer.concat([header, ...images]);
}
