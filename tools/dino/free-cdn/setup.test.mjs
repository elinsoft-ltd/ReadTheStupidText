// Slice 570: node --test tools/dino/free-cdn/setup.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';

import { CACHE_RULE_DESCRIPTION, FILES_HOST, FREE_BUCKET, cacheRule, cloudflareApi, runSetup } from './setup.mjs';

const ACCOUNT = 'acct';
const ZONE = 'zone1';

/** A fake Cloudflare: `state` says what already exists; every request is recorded. */
function fakeCloudflare(state = {}) {
  const requests = [];
  const answer = (status, result) => new Response(JSON.stringify({ success: status < 400, result }), { status });
  const fetchFn = async (url, init) => {
    const path = url.replace('https://api.cloudflare.com/client/v4', '');
    const method = init.method;
    requests.push({ method, path, body: init.body ? JSON.parse(init.body) : undefined });
    if (path.startsWith('/zones?name=')) return answer(200, [{ id: ZONE, name: 'elinsoft.co.uk' }]);
    if (method === 'GET' && path === `/accounts/${ACCOUNT}/r2/buckets/${FREE_BUCKET}`) return state.bucket ? answer(200, { name: FREE_BUCKET }) : answer(404, null);
    if (method === 'GET' && path.endsWith('/domains/custom')) return answer(200, { domains: state.domain ? [{ domain: FILES_HOST }] : [] });
    if (method === 'GET' && path.endsWith('/domains/managed')) return answer(200, { enabled: state.managed === true });
    if (method === 'GET' && path.endsWith('/cache/tiered_cache_smart_topology_enable')) return answer(200, { value: state.tiered ? 'on' : 'off' });
    if (method === 'GET' && path.endsWith('/entrypoint')) {
      if (state.ruleset === undefined) return answer(404, null);
      return answer(200, { id: 'rs1', rules: state.ruleset });
    }
    return answer(200, {});
  };
  return { requests, call: cloudflareApi('token', fetchFn) };
}
const writes = (requests) => requests.filter((request) => request.method !== 'GET');

test('a dry run reads everything and writes nothing, saying what it would do', async () => {
  const { requests, call } = fakeCloudflare();
  const lines = await runSetup({ call, account: ACCOUNT });
  assert.deepEqual(writes(requests), []);
  assert.match(lines[0], /dry run/);
  assert.equal(lines.filter((line) => line.includes('would')).length, 4);
  assert.ok(requests.every((request) => !request.path.includes('purge')));
});

test('apply creates the bucket, binds the domain, turns smart tiered cache on and adds the cache rule', async () => {
  const { requests, call } = fakeCloudflare();
  await runSetup({ call, account: ACCOUNT, apply: true });
  const sent = writes(requests).map((request) => `${request.method} ${request.path}`);
  assert.deepEqual(sent, [
    `POST /accounts/${ACCOUNT}/r2/buckets`,
    `POST /accounts/${ACCOUNT}/r2/buckets/${FREE_BUCKET}/domains/custom`,
    `PATCH /zones/${ZONE}/cache/tiered_cache_smart_topology_enable`,
    `PUT /zones/${ZONE}/rulesets/phases/http_request_cache_settings/entrypoint`,
  ]);
  const byPath = (suffix) => writes(requests).find((request) => request.path.endsWith(suffix)).body;
  assert.deepEqual(byPath('/r2/buckets'), { name: FREE_BUCKET, locationHint: 'weur' });
  assert.deepEqual(byPath('/domains/custom'), { domain: FILES_HOST, enabled: true, zoneId: ZONE, minTLS: '1.2' });
  assert.deepEqual(byPath('/cache/tiered_cache_smart_topology_enable'), { value: 'on' });
  assert.deepEqual(byPath('/entrypoint').rules, [cacheRule()]);
});

test('the entry point PUT body has only name, description and rules (kind and phase make the live API answer 400)', async () => {
  const { requests, call } = fakeCloudflare();
  await runSetup({ call, account: ACCOUNT, apply: true });
  const body = writes(requests).find((request) => request.path.endsWith('/entrypoint')).body;
  assert.deepEqual(Object.keys(body).sort(), ['description', 'name', 'rules']);
  assert.ok(!('kind' in body) && !('phase' in body));
});

test('the cache rule keeps only 200 and 206 answers for 30 days, on the files host only, never an error answer', () => {
  const rule = cacheRule();
  assert.equal(rule.expression, `(http.host eq "${FILES_HOST}")`);
  assert.equal(rule.action_parameters.cache, true);
  assert.deepEqual(rule.action_parameters.edge_ttl, {
    mode: 'bypass_by_default',
    status_code_ttl: [{ status_code: 200, value: 2_592_000 }, { status_code: 206, value: 2_592_000 }],
  });
});

test('apply turns the managed r2.dev domain off and adds the rule to an existing ruleset', async () => {
  const { requests, call } = fakeCloudflare({ bucket: true, domain: true, tiered: true, managed: true, ruleset: [{ description: 'other' }] });
  await runSetup({ call, account: ACCOUNT, apply: true });
  assert.deepEqual(writes(requests).map((request) => `${request.method} ${request.path}`), [
    `PUT /accounts/${ACCOUNT}/r2/buckets/${FREE_BUCKET}/domains/managed`,
    `POST /zones/${ZONE}/rulesets/rs1/rules`,
  ]);
  assert.deepEqual(writes(requests)[0].body, { enabled: false });
});

test('a second run with everything in place changes nothing', async () => {
  const { requests, call } = fakeCloudflare({ bucket: true, domain: true, tiered: true, managed: false, ruleset: [{ description: CACHE_RULE_DESCRIPTION }] });
  const lines = await runSetup({ call, account: ACCOUNT, apply: true });
  assert.deepEqual(writes(requests), []);
  assert.equal(lines.filter((line) => /would|creating|binding|adding|turning/.test(line)).length, 0);
});

test('an API error stops the run with the status and the path', async () => {
  const call = cloudflareApi('token', async () => new Response(JSON.stringify({ errors: [{ message: 'no' }] }), { status: 403 }));
  await assert.rejects(runSetup({ call, account: ACCOUNT }), /GET \/zones\?name=elinsoft\.co\.uk -> 403/);
});
