import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Rate, Trend } from 'k6/metrics';

// ============================================================================
// Kịch bản k6 tổng hợp cho hệ thống Enterprise Task Management (MH EPM)
// Chế độ chạy qua biến môi trường SCENARIO:
//   k6 run -e SCENARIO=smoke -e BASE_URL=http://localhost:5000 etm-load-and-stress.js
//   k6 run -e SCENARIO=mixed_80_20 -e BASE_URL=http://localhost:5000 etm-load-and-stress.js
//   k6 run -e SCENARIO=stress_breakpoint -e BASE_URL=http://localhost:5000 etm-load-and-stress.js
//   k6 run -e SCENARIO=login_throughput -e BASE_URL=http://localhost:5000 etm-load-and-stress.js
//   k6 run -e SCENARIO=idor_10k -e BASE_URL=http://localhost:5000 etm-load-and-stress.js
// ============================================================================

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5000';
const SELECTED = __ENV.SCENARIO || 'smoke';
const TEST_USERNAME = __ENV.TEST_USER || 'emp01';
const TEST_PASSWORD = __ENV.TEST_PASS || 'Password@123';
const KNOWN_PROJECT_ID = __ENV.PROJECT_ID || '00000000-0000-0000-0000-000000000010';
const KNOWN_BOARD_ID = __ENV.BOARD_ID || '00000000-0000-0000-0000-000000000020';
const TARGET_COLUMN_ID = __ENV.COLUMN_ID || '00000000-0000-0000-0000-000000000030';

const kanbanLatency = new Trend('etm_kanban_read_ms', true);
const taskListLatency = new Trend('etm_getalltasks_ms', true);
const dashboardLatency = new Trend('etm_dashboard_ms', true);
const idorLeakCount = new Counter('etm_idor_non_404_leaks');
const businessErrorRate = new Rate('etm_unexpected_error_rate');

const SCENARIO_PRESETS = {
  smoke: {
    executor: 'constant-vus',
    vus: 5,
    duration: '1m',
    exec: 'mixedWorkload',
  },
  read_heavy: {
    executor: 'ramping-vus',
    startVUs: 10,
    stages: [
      { duration: '2m', target: 100 },
      { duration: '5m', target: 100 },
      { duration: '1m', target: 0 },
    ],
    exec: 'readWorkload',
  },
  mixed_80_20: {
    executor: 'ramping-vus',
    startVUs: 10,
    stages: [
      { duration: '2m', target: 150 },
      { duration: '8m', target: 150 },
      { duration: '2m', target: 0 },
    ],
    exec: 'mixedWorkload',
  },
  stress_breakpoint: {
    executor: 'ramping-arrival-rate',
    startRate: 20,
    timeUnit: '1s',
    preAllocatedVUs: 500,
    maxVUs: 1500,
    stages: [
      { duration: '2m', target: 100 },
      { duration: '2m', target: 250 },
      { duration: '2m', target: 500 },
      { duration: '2m', target: 800 },
      { duration: '2m', target: 1200 },
    ],
    exec: 'mixedWorkload',
  },
  spike: {
    executor: 'ramping-vus',
    startVUs: 10,
    stages: [
      { duration: '30s', target: 20 },
      { duration: '15s', target: 400 },
      { duration: '2m', target: 400 },
      { duration: '30s', target: 20 },
    ],
    exec: 'readWorkload',
  },
  soak_2h: {
    executor: 'constant-vus',
    vus: 80,
    duration: '2h',
    exec: 'mixedWorkload',
  },
  login_throughput: {
    executor: 'constant-arrival-rate',
    rate: 30,
    timeUnit: '1s',
    duration: '3m',
    preAllocatedVUs: 100,
    maxVUs: 300,
    exec: 'loginOnlyWorkload',
  },
  idor_10k: {
    executor: 'shared-iterations',
    vus: 50,
    iterations: 10000,
    maxDuration: '10m',
    exec: 'idorSweepWorkload',
  },
};

export const options = {
  scenarios: {
    [SELECTED]: SCENARIO_PRESETS[SELECTED] || SCENARIO_PRESETS.smoke,
  },
  thresholds: {
    // Ngưỡng mục tiêu đề xuất (không phải kết quả đã đo)
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500', 'p(99)<1200'],
    etm_idor_non_404_leaks: ['count==0'],
  },
};

export function setup() {
  if (SELECTED === 'login_throughput') {
    return { token: '' };
  }
  const loginRes = http.post(
    `${BASE_URL}/api/auth/login`,
    JSON.stringify({ username: TEST_USERNAME, password: TEST_PASSWORD }),
    { headers: { 'Content-Type': 'application/json' } }
  );
  const body = loginRes.json();
  const token = (body && (body.accessToken || (body.data && body.data.accessToken))) || '';
  return { token };
}

function authHeaders(token) {
  return {
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
  };
}

export function readWorkload(data) {
  const params = authHeaders(data.token);

  const r1 = http.get(
    `${BASE_URL}/api/v1/projects/${KNOWN_PROJECT_ID}/boards/${KNOWN_BOARD_ID}/tasks`,
    params
  );
  kanbanLatency.add(r1.timings.duration);

  const r2 = http.get(
    `${BASE_URL}/api/v1/getalltasks?page=1&pageSize=12&projectId=${KNOWN_PROJECT_ID}`,
    params
  );
  taskListLatency.add(r2.timings.duration);

  const r3 = http.get(`${BASE_URL}/api/v1/dashboard/summary`, params);
  dashboardLatency.add(r3.timings.duration);

  const ok = check(r1, { 'kanban 200': (r) => r.status === 200 }) &&
             check(r2, { 'tasks 200': (r) => r.status === 200 });
  businessErrorRate.add(!ok);
  sleep(0.5);
}

export function mixedWorkload(data) {
  const params = authHeaders(data.token);
  if (Math.random() < 0.8) {
    readWorkload(data);
    return;
  }

  // 20% luồng ghi: tạo công việc hợp lệ trong bảng Kanban
  const payload = JSON.stringify({
    boardId: KNOWN_BOARD_ID,
    columnId: TARGET_COLUMN_ID,
    title: `[k6] Task hiệu năng ${__VU}-${__ITER}`,
    description: 'Kiểm thử tải hỗn hợp 80/20',
    taskType: 1,
    priority: 2,
    storyPoint: 2,
    estimateHour: 4,
    assigneeIds: [],
    labelIds: [],
  });

  const writeRes = http.post(
    `${BASE_URL}/api/v1/projects/${KNOWN_PROJECT_ID}/tasks`,
    payload,
    params
  );
  const ok = check(writeRes, {
    'write 200/201 or 400 wip': (r) => r.status === 200 || r.status === 201 || r.status === 400,
  });
  businessErrorRate.add(!ok);
  sleep(0.5);
}

export function loginOnlyWorkload() {
  const res = http.post(
    `${BASE_URL}/api/auth/login`,
    JSON.stringify({ username: TEST_USERNAME, password: TEST_PASSWORD }),
    { headers: { 'Content-Type': 'application/json' } }
  );
  check(res, {
    'login 200 or 429 rate-limited': (r) => r.status === 200 || r.status === 429,
  });
}

function randomUuidV4(seed) {
  const hex = seed.toString(16).padStart(12, '0');
  return `99999999-8888-4777-a666-${hex}`;
}

export function idorSweepWorkload(data) {
  // Dò 10.000 UUID dự án ngoài phạm vi: bắt buộc 100% trả 404 (chống lộ sự tồn tại tài nguyên)
  const foreignProjectId = randomUuidV4(__ITER + 1);
  const res = http.get(`${BASE_URL}/api/v1/projects/${foreignProjectId}`, authHeaders(data.token));
  const is404 = check(res, { 'anti-idor must return 404': (r) => r.status === 404 });
  if (!is404 && res.status !== 429) {
    idorLeakCount.add(1);
  }
}
