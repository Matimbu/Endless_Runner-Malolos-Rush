// Client-facing smoke checks. These use no account, admin key, or privileged token.
const base = 'https://malolos-rush-capstone-default-rtdb.asia-southeast1.firebasedatabase.app';
const checks = [
  ['bounded leaderboard', '/runners.json?orderBy=%22score%22&limitToLast=5', true],
  ['database root stays private', '/.json', false],
  ['unbounded runner listing stays private', '/runners.json', false],
  ['username reservations stay private', '/usernames/runner.json', false]
];
let failed = false;
for(const [label, path, allowed] of checks) {
  const response = await fetch(base + path, {signal:AbortSignal.timeout(20000)});
  const passed = allowed ? response.status === 200 : [401,403].includes(response.status);
  console.log(`${passed ? 'PASS' : 'FAIL'} ${label}: HTTP ${response.status}`);
  failed ||= !passed;
}
if(failed) process.exitCode=1;
