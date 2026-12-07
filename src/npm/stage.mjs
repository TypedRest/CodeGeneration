// Stages the npm packages for the CLI in artifacts/npm/staging, ready for npm pack.
// Expects the single-file executables in artifacts/Executables.
// Usage: node stage.mjs <version>

import { chmodSync, cpSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const root = join(here, '..', '..');
const executables = join(root, 'artifacts', 'Executables');
const output = join(root, 'artifacts', 'npm');
const staging = join(output, 'staging');

const version = process.argv[2];
if (!version) throw new Error('Usage: node stage.mjs <version>');

const platforms = [
    { rid: 'win-x64', os: 'win32', cpu: 'x64', label: 'Windows x64' },
    { rid: 'win-arm64', os: 'win32', cpu: 'arm64', label: 'Windows ARM64' },
    { rid: 'linux-x64', os: 'linux', cpu: 'x64', libc: 'glibc', label: 'Linux x64 (glibc)' },
    { rid: 'linux-arm64', os: 'linux', cpu: 'arm64', libc: 'glibc', label: 'Linux ARM64 (glibc)' },
    { rid: 'linux-musl-x64', os: 'linux', cpu: 'x64', libc: 'musl', label: 'Linux x64 (musl)' },
    { rid: 'linux-musl-arm64', os: 'linux', cpu: 'arm64', libc: 'musl', label: 'Linux ARM64 (musl)' },
    { rid: 'osx-x64', os: 'darwin', cpu: 'x64', label: 'macOS x64' },
    { rid: 'osx-arm64', os: 'darwin', cpu: 'arm64', label: 'macOS ARM64' },
];

const writeJson = (path, value) => writeFileSync(path, JSON.stringify(value, null, 2) + '\n');

rmSync(output, { recursive: true, force: true });

const mainTemplate = JSON.parse(readFileSync(join(here, 'code-generation', 'package.json'), 'utf8'));
const main = { ...mainTemplate, version, optionalDependencies: {} };
const scopeless = name => name.slice(name.indexOf('/') + 1);

for (const { rid, os, cpu, libc, label } of platforms) {
    const name = `${main.name}-${os}-${cpu}${libc === 'musl' ? '-musl' : ''}`;
    const dir = join(staging, scopeless(name));
    const executable = `typedrest-codegen${os === 'win32' ? '.exe' : ''}`;

    mkdirSync(join(dir, 'bin'), { recursive: true });
    cpSync(join(executables, `typedrest-codegen-${rid}${os === 'win32' ? '.exe' : ''}`), join(dir, 'bin', executable));
    chmodSync(join(dir, 'bin', executable), 0o755);
    cpSync(join(root, 'LICENSE.txt'), join(dir, 'LICENSE.txt'));
    writeFileSync(join(dir, 'README.md'), `# ${name}\n\nThe ${label} executable for [${main.name}](https://www.npmjs.com/package/${main.name}). Install that package instead of this one.\n`);
    writeJson(join(dir, 'package.json'), {
        name,
        version,
        description: `The ${label} executable for ${main.name}.`,
        homepage: main.homepage,
        bugs: main.bugs,
        repository: main.repository,
        license: main.license,
        author: main.author,
        os: [os],
        cpu: [cpu],
        ...(libc && { libc: [libc] }),
        files: ['bin'],
        preferUnplugged: true,
    });

    main.optionalDependencies[name] = version;
}

const mainDir = join(staging, scopeless(main.name));
cpSync(join(here, 'code-generation'), mainDir, { recursive: true });
cpSync(join(root, 'LICENSE.txt'), join(mainDir, 'LICENSE.txt'));
cpSync(join(root, 'src', 'TypedRest.CodeGeneration.Cli', 'README.md'), join(mainDir, 'README.md'));
writeJson(join(mainDir, 'package.json'), main);
