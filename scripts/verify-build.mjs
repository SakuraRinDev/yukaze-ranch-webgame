import { access, readdir } from "node:fs/promises";

await access("public/index.html");
const files = await readdir("public/Build");
if (!files.some(file => file.endsWith(".wasm"))) {
  throw new Error("Unity WebGL wasm output is missing from public/Build");
}
console.log(`Unity WebGL output verified (${files.length} build files).`);
