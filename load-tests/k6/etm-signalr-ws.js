import ws from 'k6/ws';
import http from 'k6/http';
import { check } from 'k6';
import { Trend, Counter } from 'k6/metrics';

// ============================================================================
// Kịch bản k6 kiểm thử kết nối đồng thời SignalR WebSocket (/hubs/chat)
// Mức tải kiểm tra: VUS=500 | 1000 | 5000
// Chạy: k6 run -e WS_URL=ws://localhost:5000 -e BASE_URL=http://localhost:5000 -e VUS=1000 etm-signalr-ws.js
// ============================================================================

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5000';
const WS_URL = __ENV.WS_URL || 'ws://localhost:5000';
const TARGET_VUS = Number(__ENV.VUS || 500);
const PROJECT_ID = __ENV.PROJECT_ID || '00000000-0000-0000-0000-000000000010';
const RECORD_SEPARATOR = '\x1e';

const wsHandshakeTrend = new Trend('etm_signalr_handshake_ms', true);
const wsBroadcastE2ETrend = new Trend('etm_signalr_e2e_latency_ms', true);
const wsDroppedConnections = new Counter('etm_signalr_dropped');

export const options = {
  scenarios: {
    signalr_connections: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: [
        { duration: '1m', target: TARGET_VUS },
        { duration: '3m', target: TARGET_VUS },
        { duration: '30s', target: 0 },
      ],
    },
  },
  thresholds: {
    // Mục tiêu đề xuất
    etm_signalr_handshake_ms: ['p(95)<300'],
    etm_signalr_e2e_latency_ms: ['p(95)<500'],
  },
};

export function setup() {
  const res = http.post(
    `${BASE_URL}/api/auth/login`,
    JSON.stringify({
      username: __ENV.TEST_USER || 'emp01',
      password: __ENV.TEST_PASS || 'Password@123',
    }),
    { headers: { 'Content-Type': 'application/json' } }
  );
  const body = res.json();
  return { token: (body && (body.accessToken || (body.data && body.data.accessToken))) || '' };
}

export default function (data) {
  // 1. SignalR Negotiate
  const negRes = http.post(
    `${BASE_URL}/hubs/chat/negotiate?negotiateVersion=1`,
    null,
    { headers: { Authorization: `Bearer ${data.token}` } }
  );
  check(negRes, { 'negotiate 200': (r) => r.status === 200 });
  const connToken = negRes.json('connectionToken') || '';

  const url = `${WS_URL}/hubs/chat?id=${encodeURIComponent(connToken)}&access_token=${encodeURIComponent(data.token)}`;
  const startHandshake = Date.now();

  const response = ws.connect(url, {}, function (socket) {
    socket.on('open', function () {
      // 2. Gửi gói Handshake chuẩn giao thức JSON SignalR
      socket.send(`{"protocol":"json","version":1}${RECORD_SEPARATOR}`);
    });

    socket.on('message', function (raw) {
      const frames = raw.split(RECORD_SEPARATOR).filter(Boolean);
      for (const f of frames) {
        const msg = JSON.parse(f);
        // Phản hồi handshake rỗng {}
        if (Object.keys(msg).length === 0) {
          wsHandshakeTrend.add(Date.now() - startHandshake);
          // Tham gia phòng Realtime của dự án
          socket.send(
            JSON.stringify({
              type: 1,
              invocationId: 'join-1',
              target: 'JoinProject',
              arguments: [PROJECT_ID],
            }) + RECORD_SEPARATOR
          );
        }

        // Đo độ trễ end-to-end từ timestamp phát sóng trên server tới client
        if (msg.type === 1 && msg.target === 'ProjectChanged' && msg.arguments && msg.arguments[0]) {
          const serverTime = Date.parse(msg.arguments[0].occurredAtUtc || msg.arguments[0].timestamp);
          if (!Number.isNaN(serverTime)) {
            wsBroadcastE2ETrend.add(Math.max(0, Date.now() - serverTime));
          }
        }
      }
    });

    socket.on('error', function () {
      wsDroppedConnections.add(1);
    });

    // Giữ kết nối sống gửi ping định kỳ chuẩn SignalR (type = 6)
    socket.setInterval(function () {
      socket.send(`{"type":6}${RECORD_SEPARATOR}`);
    }, 15000);

    socket.setTimeout(function () {
      socket.close();
    }, 170000);
  });

  check(response, { 'ws status 101': (r) => r && r.status === 101 });
}
