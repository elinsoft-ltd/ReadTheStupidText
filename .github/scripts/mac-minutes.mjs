// Slice 728 item D1: prints this repo's GitHub Mac minutes per day and per week (Monday to Sunday), read from the billing API.
// Run on the PC: node .github/scripts/mac-minutes.mjs [--from 2026-12-09 --to 2026-12-22]
// Without dates it covers the 14 full days up to yesterday (UTC). The workflow token cannot read billing, the PC's `gh` login can.
import { execFileSync } from 'node:child_process';
import { parseArgs } from 'node:util';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

const ORG = 'elinsoft-ltd';
const REPO = 'ReadTheStupidText';
const MAC_SKU = /macos/i;
const MINUTES = 'minutes';
const DEFAULT_DAYS = 14;
const WEEK_DAYS = 7;
const MINUTES_PER_HOUR = 60;
const DAY_MS = 24 * 60 * 60 * 1000;
const ISO_DAY_LENGTH = 'yyyy-mm-dd'.length;
const GH_MAX_BUFFER_BYTES = 1 << 26;

const toDay = (ms) => new Date(ms).toISOString().slice(0, ISO_DAY_LENGTH);
const addDays = (day, count) => toDay(Date.parse(day) + count * DAY_MS);
const sum = (numbers) => numbers.reduce((total, n) => total + n, 0);

function checkDay(day) {
    const ms = Date.parse(`${day}T00:00:00Z`);
    if (Number.isNaN(ms) || toDay(ms) !== day) throw new Error(`Not a date (yyyy-mm-dd): ${day}`);
    return day;
}

/** The first and last day to print: the ones asked for, else the 14 full days up to yesterday. */
export function readRange({ from, to }, now) {
    const yesterday = addDays(toDay(now), -1);
    const last = checkDay(to ?? yesterday);
    if (last > yesterday) throw new Error(`--to ${last} is not a finished day (UTC): the bill of an unfinished day is partial, so a week would print as complete; the latest is ${yesterday}`);
    const first = checkDay(from ?? addDays(last, 1 - DEFAULT_DAYS));
    if (first > last) throw new Error(`--from ${first} is after --to ${last}`);
    return { from: first, to: last };
}

function daysBetween({ from, to }) {
    const count = (Date.parse(to) - Date.parse(from)) / DAY_MS + 1;
    return Array.from({ length: count }, (_, i) => addDays(from, i));
}

const isMacMinutes = (item) => item.repositoryName === REPO && MAC_SKU.test(item.sku) && item.unitType.toLowerCase() === MINUTES;

/** Every day of the range with its Mac minutes; a day the bill does not name has 0. */
export function minutesPerDay(usageItems, range) {
    const totals = new Map(daysBetween(range).map((day) => [day, 0]));
    for (const item of usageItems.filter(isMacMinutes)) {
        const day = item.date.slice(0, ISO_DAY_LENGTH);
        if (totals.has(day)) totals.set(day, totals.get(day) + item.quantity);
    }
    return [...totals].map(([day, minutes]) => ({ day, minutes }));
}

function mondayOf(day) {
    const daysSinceMonday = (new Date(day).getUTCDay() + WEEK_DAYS - 1) % WEEK_DAYS;
    return addDays(day, -daysSinceMonday);
}

/** The days grouped by the Monday of their week; `days` says how many of the 7 are in the range. */
export function minutesPerWeek(perDay) {
    const weeks = new Map();
    for (const { day, minutes } of perDay) {
        const monday = mondayOf(day);
        const week = weeks.get(monday) ?? { monday, days: 0, minutes: 0 };
        weeks.set(monday, { monday, days: week.days + 1, minutes: week.minutes + minutes });
    }
    return [...weeks.values()];
}

export function formatReport(perDay) {
    const total = sum(perDay.map((d) => d.minutes));
    const hoursPerDay = (total / perDay.length / MINUTES_PER_HOUR).toFixed(1);
    return [
        'Mac minutes per day (UTC)',
        ...perDay.map(({ day, minutes }) => `${day}  ${minutes}`),
        '',
        'Mac minutes per week (from Monday)',
        ...minutesPerWeek(perDay).map(({ monday, days, minutes }) => `${monday}  ${minutes}${days < WEEK_DAYS ? `  (${days} of 7 days)` : ''}`),
        '',
        `Total ${perDay[0].day} to ${perDay.at(-1).day}: ${total} minutes, ${hoursPerDay} hours a day`,
    ].join('\n');
}

/** The billing rows of every month the range touches: the API answers one month per call. */
export function readUsage(range, gh) {
    const months = new Set(daysBetween(range).map((day) => day.slice(0, 'yyyy-mm'.length)));
    return [...months].flatMap((month) => {
        const [year, number] = month.split('-').map(Number);
        return JSON.parse(gh(['api', `organizations/${ORG}/settings/billing/usage?year=${year}&month=${number}`])).usageItems;
    });
}

function main() {
    const { values } = parseArgs({ options: { from: { type: 'string' }, to: { type: 'string' } } });
    const range = readRange(values, Date.now());
    const gh = (args) => execFileSync('gh', args, { encoding: 'utf8', maxBuffer: GH_MAX_BUFFER_BYTES });
    console.log(formatReport(minutesPerDay(readUsage(range, gh), range)));
}

if (isEntryPoint(import.meta.url)) main();
