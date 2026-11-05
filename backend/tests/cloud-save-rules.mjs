// Local RTDB emulator only. No Firebase credentials, production configuration or packages are used.
// Start the official database emulator on 127.0.0.1:9019, then run: node backend/tests/cloud-save-rules.mjs
import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

const root = fileURLToPath(new URL('../../', import.meta.url));
const base = new URL('http://127.0.0.1:9019');
const namespace = 'demo-malolos-cloud-save';
if (base.hostname !== '127.0.0.1' || !namespace.startsWith('demo-')) throw Error('Local demo emulator required.');
const results = [];
const good = { version: 1, updatedAt: 1, snapshot: '{"fixture":"local-only"}' };
const uid = 'cloud_rule_owner';
const encode = value => Buffer.from(JSON.stringify(value)).toString('base64url');
function token(user = uid, claims = {}) {
  // Unsecured emulator JWT shape follows Firebase JS SDK util/src/emulator.ts.
  const iat = Math.floor(Date.now() / 1000);
  return [encode({ alg: 'none', type: 'JWT' }), encode({
    iss: `https://securetoken.google.com/${namespace}`, aud: namespace, sub: user, user_id: user,
    iat, exp: iat + 3600, auth_time: iat, email: 'localfixture@gmail.com', email_verified: true,
    firebase: { sign_in_provider: 'google.com', identities: {} }, ...claims
  }), ''].join('.');
}
async function request(relative, method = 'GET', value, auth, headers = {}, query = {}) {
  const url = new URL(relative + '.json', base);
  if (url.origin !== base.origin) throw Error('External endpoint refused.');
  url.searchParams.set('ns', namespace);
  if (auth && auth !== 'owner') url.searchParams.set('auth', auth);
  for (const [key, v] of Object.entries(query)) url.searchParams.set(key, v);
  return fetch(url, {
    method, headers: { 'Content-Type': 'application/json', ...(auth === 'owner' ? { Authorization: 'Bearer owner' } : {}), ...headers },
    body: value === undefined ? undefined : JSON.stringify(value), signal: AbortSignal.timeout(15000)
  });
}
function check(ok, label) {
  results.push(`${ok ? 'PASS' : 'FAIL'} ${label}`);
  if (!ok) throw Error(label);
}
async function allowed(label, relative, method = 'GET', value, auth = token(), headers, query) {
  const response = await request(relative, method, value, auth, headers, query);
  check(response.status === 200, `${label} (HTTP ${response.status})`);
  return response;
}
async function denied(label, relative, method = 'GET', value, auth, headers) {
  const response = await request(relative, method, value, auth, headers);
  check(response.status === 401 || response.status === 403, `${label} (HTTP ${response.status})`);
}
async function suite(source) {
  results.push(`SOURCE ${source}`);
  const rules = JSON.parse(await readFile(path.join(root, source), 'utf8'));
  await allowed('rules compile/load in official RTDB emulator', '/.settings/rules', 'PUT', rules, 'owner');
  await allowed('clear isolated demo namespace', '/', 'PUT', {}, 'owner');
  await denied('anonymous read denied', `/saves/${uid}`);
  await denied('anonymous write denied', `/saves/${uid}`, 'PUT', good);
  await allowed('verified Gmail Google owner creates own save', `/saves/${uid}`, 'PUT', good);
  await allowed('verified owner reads own save', `/saves/${uid}`);
  await denied('wrong UID read denied', `/saves/${uid}`, 'GET', undefined, token('other_user'));
  await denied('wrong UID write denied', `/saves/${uid}`, 'PUT', good, token('other_user'));
  for (const [label, claims] of [
    ['unverified email', { email_verified: false }],
    ['non-Google provider', { firebase: { sign_in_provider: 'password', identities: {} } }],
    ['non-Gmail address', { email: 'fixture@example.com' }],
    ['Gmail suffix impersonation', { email: 'fixture@gmail.com.example.com' }],
    ['missing provider', { firebase: {} }]
  ]) {
    await denied(`${label} read denied`, `/saves/${uid}`, 'GET', undefined, token(uid, claims));
    await denied(`${label} write denied`, `/saves/${uid}`, 'PUT', good, token(uid, claims));
  }
  await denied('save collection read denied', '/saves', 'GET', undefined, token());
  for (const [label, changed] of [
    ['unknown extra field', { ...good, extra: true }],
    ['unsupported version', { ...good, version: 2 }],
    ['string version', { ...good, version: '1' }],
    ['fractional version', { ...good, version: 1.5 }],
    ['string timestamp', { ...good, updatedAt: '1' }],
    ['negative timestamp', { ...good, updatedAt: -1 }],
    ['fractional timestamp', { ...good, updatedAt: 1.5 }],
    ['empty snapshot', { ...good, snapshot: '' }],
    ['numeric snapshot', { ...good, snapshot: 12 }],
    ['nested snapshot object', { ...good, snapshot: { nested: 'invalid' } }],
    ['oversized snapshot', { ...good, snapshot: 'x'.repeat(131073) }]
  ]) await denied(`${label} rejected`, `/saves/${uid}`, 'PUT', changed, token());
  for (const field of ['version', 'updatedAt', 'snapshot']) {
    const missing = { ...good }; delete missing[field];
    await denied(`missing ${field} rejected`, `/saves/${uid}`, 'PUT', missing, token());
    await denied(`child ${field} deletion rejected`, `/saves/${uid}/${field}`, 'DELETE', undefined, token());
  }
  await denied('save DELETE rejected', `/saves/${uid}`, 'DELETE', undefined, token());
  await denied('save null replacement rejected', `/saves/${uid}`, 'PUT', null, token());
  await denied('required child null PATCH rejected', `/saves/${uid}`, 'PATCH', { snapshot: null }, token());
  await denied('unknown child PUT rejected', `/saves/${uid}/extra`, 'PUT', true, token());
  await denied('parent deletion rejected', '/saves', 'DELETE', undefined, token());
  await allowed('maximum snapshot length accepted; inner contents intentionally opaque to server rules', `/saves/${uid}`, 'PUT', { ...good, snapshot: 'x'.repeat(131072) });
  await allowed('valid replacement retained', `/saves/${uid}`, 'PUT', good);
  const read = await allowed('GET retrieves ETag', `/saves/${uid}`, 'GET', undefined, token(), { 'X-Firebase-ETag': 'true' });
  const etag = read.headers.get('etag'); check(!!etag, 'ETag header exists');
  await allowed('matching If-Match update accepted', `/saves/${uid}`, 'PUT', { ...good, updatedAt: 2 }, token(), { 'If-Match': etag });
  const stale = await request(`/saves/${uid}`, 'PUT', { ...good, updatedAt: 3 }, token(), { 'If-Match': etag });
  check(stale.status === 412, `stale If-Match rejected (HTTP ${stale.status})`);
  const current = await allowed('save survives rejected writes', `/saves/${uid}`);
  check((await current.json()).updatedAt === 2, 'rejected stale write does not overwrite accepted save');
  // Exercise the pre-existing leaderboard policy in the same ruleset, entirely inside the demo namespace.
  await allowed('seed local username fixture', '/usernames/runnera', 'PUT', uid, 'owner');
  const runner = { username: 'RunnerA', usernameKey: 'runnera', score: 100, coins: 3, distance: 10, playedAtUnix: 1 };
  await allowed('existing owner runner write still accepted', `/runners/${uid}`, 'PUT', runner);
  await allowed('existing public limited leaderboard query works anonymously', '/runners', 'GET', undefined, null, undefined, { orderBy: '"score"', limitToLast: '5' });
  await denied('existing unlimited leaderboard read denied', '/runners');
  await denied('existing runner score decrease rejected', `/runners/${uid}`, 'PUT', { ...runner, score: 99 }, token());
}
try {
  await suite('backend/firebase/database.rules.json');
  await suite('backend/firebase-capstone/database.rules.json');
} catch (error) {
  results.push(`STOP ${error.message}`);
  process.exitCode = 1;
} finally {
  const passed = results.filter(line => line.startsWith('PASS')).length;
  const failed = results.filter(line => line.startsWith('FAIL')).length;
  results.push(`RESULT ${passed} passed, ${failed} failed. Local demo namespace only; no production calls or player saves.`);
  await mkdir(path.join(root, 'docs'), { recursive: true });
  await writeFile(path.join(root, 'docs/CLOUD_SAVE_RULE_EMULATOR_2026-11-06.txt'), results.join('\n') + '\n');
  console.log(results.join('\n'));
}
