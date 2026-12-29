#!/usr/bin/env node
/**
 * Slice 733 part D: asks the services a Mac job really uses before any Mac is asked for.
 *
 *   node .github/scripts/mac-preflight.mjs <ios|sim|shots>
 * Each service is asked up to 3 times; a service with two sources is up when either answers.
 * No answer, a 5xx or a 403 is down (the same rule as retry.mjs `serviceIsDown`); any other answer (a 404 too) is up.
 * When a service is down the script writes the outside-cause marker (OUTSIDE_CAUSE=1 to $GITHUB_ENV, same as retry.mjs),
 * prints which services, and exits 1; the preflight job's last step, `Outside cause`, then runs. Nothing is written when all are up.
 */
import { appendFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { OUTSIDE_CAUSE_LINE, serviceIsDown } from './retry.mjs';

export const TRIES = 3;
const NUGET = { name: 'NuGet', urls: ['https://api.nuget.org/v3/index.json'] };
const NPM = { name: 'npm', urls: ['https://registry.npmjs.org/'] };
const DOTNET = { name: '.NET download', urls: ['https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json', 'https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/releases-index.json'] };
// actions/setup-java (distribution microsoft) reads its version list from this manifest (aka.ms/download-jdk/microsoft-openjdk-versions.json, a copy is bundled in the action) and then downloads the archive the list names from aka.ms too: either answering is enough.
const JAVA = { name: 'Java download', urls: ['https://aka.ms/download-jdk/microsoft-openjdk-versions.json', 'https://aka.ms/download-jdk/microsoft-jdk-21-macos-aarch64.tar.gz'] };
const MAESTRO = { name: 'Maestro', urls: ['https://get.maestro.mobile.dev', 'https://github.com/mobile-dev-inc/Maestro/releases'] };
const HOMEBREW = { name: 'Homebrew', urls: ['https://formulae.brew.sh/api/formula/ffmpeg.json'] };
const CLOUDFLARE = { name: 'Cloudflare (book store)', urls: ['https://dinoreader.sirous.uk/api/stories'] };
// The book fetch (fetch-shelf-packages.mjs) runs `wrangler r2 object get --remote`, which talks to the Cloudflare API, not to the Worker. Unsigned, the API answers 4xx (up); no answer or a 5xx is an outage.
const CLOUDFLARE_API = { name: 'Cloudflare API (book fetch)', urls: ['https://api.cloudflare.com/client/v4/user/tokens/verify'] };

/** The services each Mac job uses (read from its steps): dinoreader-ios `build`, dinoreader-ios-sim `simulator`, store-screenshots `shots`. */
export const SERVICES = {
    ios: [DOTNET, NUGET],
    sim: [DOTNET, NUGET, JAVA, NPM, MAESTRO, CLOUDFLARE, CLOUDFLARE_API],
    shots: [DOTNET, NUGET, JAVA, NPM, MAESTRO, HOMEBREW, CLOUDFLARE, CLOUDFLARE_API],
};

/** The HTTP status of a HEAD request, or null when nothing answered. */
export async function probeStatus(url, fetchImpl = fetch) {
    try {
        const response = await fetchImpl(url, { method: 'HEAD', redirect: 'follow', signal: AbortSignal.timeout(15000) });
        return response.status;
    } catch {
        // no-fallback: the reachability probe itself: no answer is the result it reports (null), never an error
        return null;
    }
}

/** True when the URL answers (not down) within `tries` asks. */
export async function urlIsUp(url, deps = {}) {
    for (let attempt = 1; attempt <= (deps.tries ?? TRIES); attempt++) {
        if (!serviceIsDown(await probeStatus(url, deps.fetch))) return true;
        if (attempt < (deps.tries ?? TRIES)) await (deps.sleep ?? sleep)(attempt * 5000);
    }
    return false;
}

/** True when any one source of the service is up. */
export async function serviceIsUp(service, deps = {}) {
    for (const url of service.urls) if (await urlIsUp(url, deps)) return true;
    return false;
}

/** Names of the services of `job` that are down. */
export async function downServices(job, deps = {}) {
    const services = SERVICES[job];
    if (!services) throw new Error(`unknown job ${job}; use ios, sim or shots`);
    const up = await Promise.all(services.map((service) => serviceIsUp(service, deps)));
    return services.filter((_, i) => !up[i]).map((service) => service.name);
}

/** Runs the preflight; returns the exit code and writes the marker only when a service is down. */
export async function preflight(job, deps = {}) {
    const down = await downServices(job, deps);
    const log = deps.log ?? console.log;
    if (down.length === 0) {
        log(`preflight ${job}: every service answers`);
        return 0;
    }
    log(`::error::preflight ${job}: no answer, a 5xx or a 403 from ${down.join(', ')}; no Mac is asked for`);
    (deps.mark ?? writeMarker)();
    return 1;
}

function sleep(ms) {
    return new Promise((resolve) => setTimeout(resolve, ms));
}

function writeMarker() {
    if (process.env.GITHUB_ENV) appendFileSync(process.env.GITHUB_ENV, `${OUTSIDE_CAUSE_LINE}\n`);
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
    preflight(process.argv[2] ?? '').then((code) => process.exit(code), (error) => {
        console.error(`::error::${error.message}`);
        process.exit(2);
    });
}
