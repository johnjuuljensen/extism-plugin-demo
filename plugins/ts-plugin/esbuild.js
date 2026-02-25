const esbuild = require("esbuild");

esbuild.build({
  entryPoints: ["src/index.ts"],
  outfile: "dist/plugin.js",
  target: "es2020",
  // No "use strict" preamble
  banner: { js: "" },
}).catch(() => process.exit(1));
