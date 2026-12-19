/**
 * Slice 675 part E: which bucket a command talks to, and the client for the backup bucket `dino-content-backup`.
 *
 * `verify --bucket` and `pull --from-bucket --bucket` take the source bucket (the default) or the backup bucket, nothing else.
 * The backup bucket is reached with one Cloudflare token (DINO_CONTENT_BACKUP_TOKEN) turned into the S3 key pair as
 * developers.cloudflare.com/r2/api/tokens/ describes: access key id = the token's `id` (from the Verify Token endpoint,
 * developers.cloudflare.com/api/accounts/tokens/methods/verify/), secret access key = the SHA-256 hex of the token value.
 * The token and the pair are never printed. The source bucket keeps its own keys.
 */

import { createHash } from 'node:crypto';

import { BACKUP_BUCKET_NAME, BACKUP_TOKEN_VARIABLE, BUCKET_NAME, EnvName } from './layout.mjs';
import { createR2Client, withSecretsFile } from './store.mjs';

export const KNOWN_BUCKETS = [BUCKET_NAME, BACKUP_BUCKET_NAME];
const API_BASE = 'https://api.cloudflare.com/client/v4';
const MAX_SHOWN_NAME = 60;

/** `--bucket <name>`; the source bucket when absent; anything but the two known names is refused. */
export function bucketOf(options) {
    const name = options.values.bucket ?? BUCKET_NAME;
    if (!KNOWN_BUCKETS.includes(name)) throw new Error(`--bucket must be ${KNOWN_BUCKETS.join(' or ')}, found "${String(name).slice(0, MAX_SHOWN_NAME)}"`);
    return name;
}

/** The token's id when Cloudflare says the token is active at this address, else null. A network failure names the host only. */
async function tokenIdAt(path, token, fetchImpl) {
    let response;
    try {
        response = await fetchImpl(`${API_BASE}${path}`, { headers: { Authorization: `Bearer ${token}` } });
    } catch {
        throw new Error('could not reach api.cloudflare.com to check the backup token');
    }
    if (!response.ok) return null;
    const body = await response.json();
    return body?.success && body.result?.status === 'active' && typeof body.result.id === 'string' ? body.result.id : null;
}

/** The token is tried as an account token first, then as a user token; the answer must say `active`. */
export async function verifiedTokenId(token, accountId, fetchImpl = fetch) {
    for (const path of [`/accounts/${accountId}/tokens/verify`, '/user/tokens/verify']) {
        const id = await tokenIdAt(path, token, fetchImpl);
        if (id) return id;
    }
    throw new Error(`${BACKUP_TOKEN_VARIABLE} is not an active Cloudflare token (checked as an account token and as a user token)`);
}

/** `{ accessKeyId, secretAccessKey, accountId }` of the backup bucket; throws naming the missing variable. */
export async function backupCredentials(env = process.env, fetchImpl = fetch) {
    const token = env[BACKUP_TOKEN_VARIABLE];
    if (!token) throw new Error(`${BACKUP_TOKEN_VARIABLE} is not set (a Cloudflare token that can read and write the bucket ${BACKUP_BUCKET_NAME})`);
    const accountId = withSecretsFile(env, { readOnly: true })[EnvName.AccountId];
    if (!accountId) throw new Error(`${EnvName.AccountId} is not set`);
    return { accessKeyId: await verifiedTokenId(token, accountId, fetchImpl), secretAccessKey: createHash('sha256').update(token).digest('hex'), accountId };
}

/** A client of the backup bucket (read and write); `env` is given whole so the secrets-file fallback never applies to it. */
export async function createBackupClient(env = process.env, fetchImpl = fetch) {
    const { accessKeyId, secretAccessKey, accountId } = await backupCredentials(env, fetchImpl);
    const pair = { [EnvName.AccessKeyId]: accessKeyId, [EnvName.SecretAccessKey]: secretAccessKey, [EnvName.AccountId]: accountId };
    return createR2Client(pair, BACKUP_BUCKET_NAME);
}

/** The read client of a bucket: the source with the read-only key, the backup with the token. */
export async function createClientFor(bucket, env = process.env, fetchImpl = fetch) {
    return bucket === BACKUP_BUCKET_NAME ? createBackupClient(env, fetchImpl) : createR2Client(env, BUCKET_NAME, { readOnly: true });
}
