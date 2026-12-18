const { readFileSync, writeFileSync } = require('node:fs');
const { spawnSync } = require('node:child_process');
const { resolve } = require('node:path');

const api = process.argv[2] || '';
if (!/^https:\/\/[a-z0-9]+(?:-[a-z0-9]+)*\.onrender\.com\/?$/.test(api)) {
  console.error('Uso: node scripts/build-firebase.cjs https://nome-do-servico.onrender.com');
  process.exit(1);
}

const root = resolve(__dirname, '..');
const env = resolve(root, 'src/environments/environment.production.ts');
const original = readFileSync(env);
try {
  writeFileSync(env, `export const environment = { production: true, apiUrl: ${JSON.stringify(new URL(api).origin)} };\n`);
  const result = spawnSync(process.execPath, [resolve(root, 'node_modules/@angular/cli/bin/ng.js'), 'build', '--configuration=production'], { cwd: root, stdio: 'inherit' });
  if (result.error) throw result.error;
  process.exitCode = result.status ?? 1;
} finally {
  writeFileSync(env, original);
}
