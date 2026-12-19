/**
 * Slice 675 part A: the private bucket `dino-content-source`.
 *
 * The bucket is locked (indefinite, prefix `sha256/`): an object can never be changed or deleted, so a wrong
 * upload stays forever. Every function here therefore checks before it writes, and every write sends
 * `If-None-Match: *`.
 *
 * The code talks to a small client interface (the real one wraps `@aws-sdk/client-s3`, tests pass a fake):
 *   head(key)                  -> { size } | null
 *   put(key, body, { ifNoneMatch }) -> 'created' | 'exists'
 *   list(prefix)               -> async iterable of { key, size }
 *   get(key)                   -> Buffer
 *
 * Doc sources (context7): S3Client with the R2 endpoint, `region: 'auto'` (`/websites/developers_cloudflare_r2`,
 * developers.cloudflare.com/r2/examples/aws/aws-sdk-js-v3); `PutObjectCommand` `IfNoneMatch: '*'` answers 412 when the
 * key exists (`/aws/aws-sdk-js-v3`, PutObjectRequest); `HeadObject` on a missing key throws `NotFound`; list pages use
 * `ContinuationToken` / `NextContinuationToken`; `requestChecksumCalculation: 'WHEN_REQUIRED'` (supplemental-docs/CLIENTS.md).
 */

import { BUCKET_NAME, EnvName, KEY_PREFIX, keyOf, parseLfsPointer, sha256Hex } from './layout.mjs';

export const Outcome = { Uploaded: 'uploaded', Present: 'present' };
const IF_NONE_MATCH_ANY = '*';
const HTTP_PRECONDITION_FAILED = 412;
const HTTP_NOT_FOUND = 404;

/** Reads the three credentials from the environment; throws naming the missing variables (never their values). */
export function credentialsFromEnv(env = process.env, { readOnly = false } = {}) {
    const missing = [EnvName.AccessKeyId, EnvName.SecretAccessKey, EnvName.AccountId].filter((name) => !env[name]);
    if (missing.length === 0) return { accessKeyId: env[EnvName.AccessKeyId], secretAccessKey: env[EnvName.SecretAccessKey], accountId: env[EnvName.AccountId] };
    if (readOnly && env[EnvName.ReadAccessKeyId] && env[EnvName.ReadSecretAccessKey] && env[EnvName.AccountId]) {
        return { accessKeyId: env[EnvName.ReadAccessKeyId], secretAccessKey: env[EnvName.ReadSecretAccessKey], accountId: env[EnvName.AccountId] };
    }
    if (!readOnly) throw new Error(`missing environment variables: ${missing.join(', ')}`);
    const readMissing = [EnvName.ReadAccessKeyId, EnvName.ReadSecretAccessKey, EnvName.AccountId].filter((name) => !env[name]);
    throw new Error(`missing environment variables: ${readMissing.join(', ')} (or the write-key names ${missing.join(', ')}); Actions secrets are not given to pull requests from forks, so the bucket route cannot run there`);
}

function isStatus(error, status) {
    return error?.$metadata?.httpStatusCode === status;
}

/** The real client; the SDK is loaded here so dry runs and tests need no installed packages. */
export async function createR2Client(env = process.env, bucket = BUCKET_NAME, options = {}) {
    const { accessKeyId, secretAccessKey, accountId } = credentialsFromEnv(env, options);
    const sdk = await import('@aws-sdk/client-s3');
    const s3 = new sdk.S3Client({
        region: 'auto',
        endpoint: `https://${accountId}.r2.cloudflarestorage.com`,
        credentials: { accessKeyId, secretAccessKey },
        requestChecksumCalculation: 'WHEN_REQUIRED',
        responseChecksumValidation: 'WHEN_REQUIRED',
    });
    return wrapS3(sdk, s3, bucket);
}

function wrapS3(sdk, s3, bucket) {
    return {
        async head(key) {
            try {
                const out = await s3.send(new sdk.HeadObjectCommand({ Bucket: bucket, Key: key }));
                return { size: out.ContentLength };
            } catch (error) {
                if (error?.name === 'NotFound' || isStatus(error, HTTP_NOT_FOUND)) return null;
                throw error;
            }
        },
        async put(key, body, { ifNoneMatch }) {
            try {
                await s3.send(new sdk.PutObjectCommand({ Bucket: bucket, Key: key, Body: body, IfNoneMatch: ifNoneMatch }));
                return 'created';
            } catch (error) {
                if (isStatus(error, HTTP_PRECONDITION_FAILED)) return 'exists';
                throw error;
            }
        },
        async *list(prefix) {
            let token;
            do {
                const out = await s3.send(new sdk.ListObjectsV2Command({ Bucket: bucket, Prefix: prefix, ContinuationToken: token }));
                for (const item of out.Contents ?? []) yield { key: item.Key, size: item.Size };
                token = out.IsTruncated ? out.NextContinuationToken : undefined;
            } while (token);
        },
        async get(key) {
            const out = await s3.send(new sdk.GetObjectCommand({ Bucket: bucket, Key: key }));
            return Buffer.from(await out.Body.transformToByteArray());
        },
    };
}

/** `Map<key, size>` of everything under `sha256/`: one listing instead of one head per file. */
export async function listFingerprints(client) {
    const known = new Map();
    for await (const { key, size } of client.list(KEY_PREFIX)) known.set(key, size);
    return known;
}

function assertSameSize(key, expected, actual) {
    if (actual !== expected) throw new Error(`${key} is in the bucket with ${actual} bytes, expected ${expected}: a fingerprint must never map to two contents`);
}

function assertUploadable(entry, body) {
    if (parseLfsPointer(body)) throw new Error(`${entry.path} is still a Git LFS pointer: fetch the real file first`);
    if (body.length !== entry.size) throw new Error(`${entry.path}: ${body.length} bytes read, ${entry.size} listed`);
    if (sha256Hex(body) !== entry.sha256) throw new Error(`${entry.path}: its bytes do not hash to ${entry.sha256}`);
}

/**
 * Makes sure `entry` ({ path, sha256, size }) is in the bucket. An existing fingerprint is never uploaded again
 * (only its size is compared). `readBody()` is called only when an upload is needed.
 */
export async function ensureUploaded(client, entry, readBody, known = new Map()) {
    const key = keyOf(entry.sha256);
    if (known.has(key)) return checkPresent(key, entry.size, known.get(key));
    const body = await readBody();
    assertUploadable(entry, body);
    const result = await client.put(key, body, { ifNoneMatch: IF_NONE_MATCH_ANY });
    if (result === 'created') return Outcome.Uploaded;
    const head = await client.head(key);
    if (!head) throw new Error(`${key}: the bucket refused the upload as existing, then could not find it`);
    return checkPresent(key, entry.size, head.size);
}

function checkPresent(key, expectedSize, actualSize) {
    assertSameSize(key, expectedSize, actualSize);
    return Outcome.Present;
}
