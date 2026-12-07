#!/usr/bin/env node
'use strict';

// Runs the self-contained typedrest-codegen executable from the platform-specific package that npm installed as an optional dependency.

const { spawnSync } = require('node:child_process');
const fs = require('node:fs');
const { name, optionalDependencies } = require('../package.json');

function isMusl() {
    if (process.platform !== 'linux') return false;
    try {
        return fs.readFileSync('/usr/bin/ldd', 'utf8').includes('musl');
    } catch {
        // Node only reports a glibc version when it runs against glibc
        const report = process.report?.getReport?.();
        return !report?.header?.glibcVersionRuntime;
    }
}

const platformPackage = `${name}-${process.platform}-${process.arch}${isMusl() ? '-musl' : ''}`;
const executable = `typedrest-codegen${process.platform === 'win32' ? '.exe' : ''}`;

let executablePath;
try {
    executablePath = require.resolve(`${platformPackage}/bin/${executable}`);
} catch {
    const supported = Object.keys(optionalDependencies ?? {}).map(dep => dep.slice(name.length + 1));
    console.error(`${name}: The package ${platformPackage} is not installed.`);
    if (supported.includes(platformPackage.slice(name.length + 1))) {
        console.error('npm skips it when optional dependencies are omitted (--omit=optional or --no-optional) or when the lockfile was created on another platform. Reinstall without those to fix this.');
    } else {
        console.error(`Your platform is not supported. Supported platforms: ${supported.join(', ')}`);
    }
    process.exit(1);
}

// The executable bit may be lost if the package was packed on Windows
if (process.platform !== 'win32') {
    try {
        fs.accessSync(executablePath, fs.constants.X_OK);
    } catch {
        try {
            fs.chmodSync(executablePath, 0o755);
        } catch {
            // Let spawning report the problem
        }
    }
}

const result = spawnSync(executablePath, process.argv.slice(2), { stdio: 'inherit' });
if (result.error) {
    console.error(`${name}: Failed to run ${executablePath}: ${result.error.message}`);
    process.exit(1);
}
if (result.signal) process.kill(process.pid, result.signal);
process.exit(result.status ?? 1);
