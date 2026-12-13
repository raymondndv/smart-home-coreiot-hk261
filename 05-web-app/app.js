/* SmartHome CoreIoT Web App — Client Controller + Web Crypto AES-128-CBC */

const state = {
  token: null,
  deviceId: null,
  deviceName: 'SmartHome',
  aesKeyStr: 'SmartHome24Key16',
  pollTimer: null,
  pollSeq: 0,
  isPolling: false,
  holdUntil: {},       /* attrKey -> timestamp ms: prevent stale polls from reverting recent user clicks */
  isInteracting: false,
  lastEncPayload: '',
  demoMode: false,
  demoAttrs: {
    living_tv: 0, living_ac: 0, living_ac_set: 25, living_fan: 0, living_light1: 1, living_light2: 0,
    bed1_ac: 0, bed1_ac_set: 24, bed1_fan: 0, bed1_tv: 0, bed1_light: 0,
    bed2_ac: 0, bed2_ac_set: 24, bed2_fan: 0, bed2_tv: 0, bed2_light: 0,
    kitchen_stove: 1, kitchen_stove_level: 5, kitchen_oven: 0, kitchen_oven_set: 180, kitchen_fridge: 1,
    wc1_light: 0, wc2_light: 0
  }
};

const ROOM_DEV_TO_ATTR = {
  '0_1': 'living_tv', '0_2': 'living_ac', '0_10': 'living_ac_set', '0_3': 'living_fan', '0_4': 'living_light1', '0_5': 'living_light2',
  '1_2': 'bed1_ac', '1_10': 'bed1_ac_set', '1_3': 'bed1_fan', '1_1': 'bed1_tv', '1_4': 'bed1_light',
  '2_2': 'bed2_ac', '2_10': 'bed2_ac_set', '2_3': 'bed2_fan', '2_1': 'bed2_tv', '2_4': 'bed2_light',
  '3_6': 'kitchen_stove_level', '3_7': 'kitchen_oven', '3_11': 'kitchen_oven_set', '3_8': 'kitchen_fridge',
  '4_9': 'wc1_light', '5_9': 'wc2_light'
};

function holdAttr(room, dev, ms = 4500) {
  const attr = ROOM_DEV_TO_ATTR[`${room}_${dev}`];
  if (attr) state.holdUntil[attr] = Date.now() + ms;
  if (Number(room) === 3 && Number(dev) === 6) {
    state.holdUntil['kitchen_stove'] = Date.now() + ms;
  }
}

function scheduleNextPoll() {
  clearTimeout(state.pollTimer);
  if (!state.token || !state.deviceId || state.demoMode) return;
  state.pollTimer = setTimeout(async () => {
    await refreshAll();
    scheduleNextPoll();
  }, 2500);
}

const TELEMETRY_KEYS = [
  'living_temp', 'living_hum', 'bed1_lux', 'bed2_lux',
  'kitchen_gas', 'fridge_temp', 'wc1_motion', 'wc2_motion', 'enc_payload'
].join(',');

const ATTRIBUTE_KEYS = [
  'living_tv', 'living_ac', 'living_ac_set', 'living_fan', 'living_light1', 'living_light2',
  'bed1_ac', 'bed1_ac_set', 'bed1_fan', 'bed1_tv', 'bed1_light',
  'bed2_ac', 'bed2_ac_set', 'bed2_fan', 'bed2_tv', 'bed2_light',
  'kitchen_stove', 'kitchen_stove_level', 'kitchen_oven', 'kitchen_oven_set', 'kitchen_fridge',
  'wc1_light', 'wc2_light'
].join(',');

/* ==================== API Helpers ==================== */
async function apiFetch(path, options = {}) {
  const headers = { 'Content-Type': 'application/json', ...(options.headers || {}) };
  if (state.token) headers['X-Authorization'] = `Bearer ${state.token}`;
  const res = await fetch(path, { ...options, headers });
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }
  if (!res.ok) {
    throw new Error((data && data.message) || `HTTP ${res.status}`);
  }
  return data;
}

/* ==================== Web Crypto AES-128-CBC Decrypt ==================== */
async function decryptAes128CbcB64(b64Str, keyStr) {
  const binStr = atob(b64Str);
  const raw = new Uint8Array(binStr.length);
  for (let i = 0; i < binStr.length; i++) raw[i] = binStr.charCodeAt(i);
  if (raw.length < 32) throw new Error('Payload too short');

  const iv = raw.slice(0, 16);
  const ciphertext = raw.slice(16);
  const keyBytes = new TextEncoder().encode(keyStr);

  const cryptoKey = await crypto.subtle.importKey(
    'raw', keyBytes, { name: 'AES-CBC' }, false, ['decrypt']
  );
  const plainBuf = await crypto.subtle.decrypt(
    { name: 'AES-CBC', iv }, cryptoKey, ciphertext
  );
  const ivHex = Array.from(iv).map(b => b.toString(16).padStart(2, '0')).join('');
  const plaintext = new TextDecoder().decode(plainBuf);
  return { ivHex, plaintext };
}

/* ==================== Login & Device Discovery ==================== */
document.getElementById('login-form').addEventListener('submit', async (e) => {
  e.preventDefault();
  const errBox = document.getElementById('login-error');
  const btn = document.getElementById('login-btn');
  errBox.classList.add('hidden');
  btn.disabled = true;
  btn.textContent = 'Đang kết nối CoreIoT...';

  try {
    const email = document.getElementById('login-email').value.trim();
    const password = document.getElementById('login-pass').value;
    const manualJwt = document.getElementById('login-jwt').value.trim();
    state.deviceName = document.getElementById('login-device').value.trim();
    state.aesKeyStr = document.getElementById('login-aes-key').value;

    if (manualJwt) {
      state.token = manualJwt.replace(/^Bearer\s+/i, '');
    } else {
      const auth = await apiFetch('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ username: email, password })
      });
      state.token = auth.token;
    }

    // Resolve Device UUID (works for both Tenant Admin and Customer User)
    const user = await apiFetch('/api/auth/user');
    let dev = null;
    if (user.authority === 'TENANT_ADMIN') {
      dev = await apiFetch(`/api/tenant/devices?deviceName=${encodeURIComponent(state.deviceName)}`);
    } else if (user.customerId && user.customerId.id) {
      const page = await apiFetch(`/api/customer/${user.customerId.id}/devices?pageSize=20&page=0&textSearch=${encodeURIComponent(state.deviceName)}`);
      dev = (page.data || []).find(d => d.name === state.deviceName) || (page.data || [])[0];
    }
    if (!dev || !dev.id || !dev.id.id) {
      throw new Error(`Không tìm thấy thiết bị "${state.deviceName}" trên tài khoản này.`);
    }
    state.deviceId = dev.id.id;

    document.getElementById('device-meta').textContent =
      `Device: ${dev.name} (${state.deviceId.slice(0, 8)}...) • ${user.authority}`;
    document.getElementById('login-screen').classList.add('hidden');
    document.getElementById('app-shell').classList.remove('hidden');

    await refreshAll();
    scheduleNextPoll();
  } catch (err) {
    errBox.textContent = 'Lỗi đăng nhập: ' + err.message;
    errBox.classList.remove('hidden');
  } finally {
    btn.disabled = false;
    btn.textContent = 'Đăng nhập CoreIoT';
  }
});

document.getElementById('demo-offline-btn').addEventListener('click', async () => {
  state.demoMode = true;
  state.aesKeyStr = document.getElementById('login-aes-key').value;
  document.getElementById('device-meta').textContent = 'Device: SmartHome-01 • OFFLINE DEMO MODE';
  document.getElementById('login-screen').classList.add('hidden');
  document.getElementById('app-shell').classList.remove('hidden');
  await refreshDemo();
  addRpcLog(true, 'Offline Demo active — AES-128 ciphertext decrypted via Web Crypto API');
});

async function refreshDemo() {
  /* Real ciphertext produced by 04-lib-crypto C++ test_crypto_aes.exe */
  const ts = {
    living_temp: [{ value: '26.5' }],
    living_hum:  [{ value: '64.0' }],
    bed1_lux:    [{ value: '55' }],
    bed2_lux:    [{ value: '40' }],
    kitchen_gas: [{ value: '18' }],
    fridge_temp: [{ value: '4' }],
    wc1_motion:  [{ value: '0' }],
    wc2_motion:  [{ value: '0' }],
    enc_payload: [{ value: 'AQIDBAUGBwgJCgsMDQ4PEFY0fAOonHbDLvQzB/7OzgFi5ykhvHU4wEu/rtnL91nu32SxhVidFV770BMQ8uwWwqzJxGV8Q7Z1jgeo0EAHY14=' }]
  };
  await renderTelemetry(ts);
  renderAttributes(Object.entries(state.demoAttrs).map(([key, value]) => ({ key, value })));
  renderAlarms([]);
  const syncEl = document.getElementById('sync-status');
  syncEl.textContent = 'Demo Offline Ready';
  syncEl.className = 'pill pill-ok';
}

document.getElementById('btn-logout').addEventListener('click', () => {
  clearTimeout(state.pollTimer);
  state.token = null;
  state.deviceId = null;
  state.demoMode = false;
  state.holdUntil = {};
  document.getElementById('app-shell').classList.add('hidden');
  document.getElementById('login-screen').classList.remove('hidden');
});

document.getElementById('btn-refresh').addEventListener('click', () => state.demoMode ? refreshDemo() : refreshAll());

/* ==================== RPC setDevice ==================== */
async function sendSetDevice(room, dev, value) {
  const t0 = performance.now();
  if (state.demoMode) {
    const r = Number(room), d = Number(dev), v = Number(value);
    const mapKey = ROOM_DEV_TO_ATTR[`${r}_${d}`];
    if (r === 3 && d === 6) { state.demoAttrs.kitchen_stove = v > 0 ? 1 : 0; state.demoAttrs.kitchen_stove_level = v; }
    else if (mapKey) state.demoAttrs[mapKey] = v;
    const ms = Math.round(performance.now() - t0) + 12;
    addRpcLog(true, `[DEMO] setDevice(r=${r}, d=${d}, v=${v}) -> {"ok":true} (${ms}ms)`);
    await refreshDemo();
    return true;
  }
  /* Hold this attribute against stale poll overwrites while RPC is in flight + 4s grace after ACK */
  holdAttr(room, dev, 15000);
  state.pollSeq++;
  const payload = {
    method: 'setDevice',
    params: { room: Number(room), dev: Number(dev), value: Number(value) },
    timeout: 12000
  };
  try {
    const resp = await apiFetch(`/api/plugins/rpc/twoway/${state.deviceId}`, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
    const ms = Math.round(performance.now() - t0);
    const ok = resp && resp.ok !== false;
    addRpcLog(ok, `setDevice(r=${room}, d=${dev}, v=${value}) -> ${JSON.stringify(resp)} (${ms}ms)`);
    if (ok) {
      holdAttr(room, dev, 4000); /* give CoreIoT time to index CLIENT_SCOPE attribute */
    } else {
      holdAttr(room, dev, 0);
    }
    return ok;
  } catch (err) {
    const ms = Math.round(performance.now() - t0);
    holdAttr(room, dev, 0);
    addRpcLog(false, `setDevice(r=${room}, d=${dev}, v=${value}) FAIL (kiểm tra Wokwi đang chạy?): ${err.message} (${ms}ms)`);
    return false;
  }
}

window.sendNumeric = async function(room, dev, inputId) {
  const val = Number(document.getElementById(inputId).value);
  await sendSetDevice(room, dev, val);
};

/* Bind all toggle switches */
document.querySelectorAll('input[type="checkbox"][data-room]').forEach((cb) => {
  cb.addEventListener('change', async () => {
    const targetVal = cb.checked ? 1 : 0;
    const room = Number(cb.dataset.room);
    const dev = Number(cb.dataset.dev);
    cb.disabled = true;
    const ok = await sendSetDevice(room, dev, targetVal);
    if (!ok) cb.checked = !cb.checked; // revert if ACK failed
    cb.disabled = false;
  });
});

/* Bind Stove PWM slider (0..9) */
const stoveSlider = document.getElementById('inp-stove-level');
stoveSlider.addEventListener('input', () => {
  state.isInteracting = true;
  document.getElementById('lbl-stove-lvl').textContent = stoveSlider.value;
});
stoveSlider.addEventListener('change', async () => {
  state.isInteracting = false;
  await sendSetDevice(3, 6, Number(stoveSlider.value));
});

/* ==================== Data Sync & UI Update ==================== */
async function refreshAll() {
  if (!state.token || !state.deviceId || state.isPolling) return;
  state.isPolling = true;
  const mySeq = ++state.pollSeq;
  const syncEl = document.getElementById('sync-status');
  try {
    const [ts, attrs, alarms] = await Promise.all([
      apiFetch(`/api/plugins/telemetry/DEVICE/${state.deviceId}/values/timeseries?keys=${encodeURIComponent(TELEMETRY_KEYS)}`),
      apiFetch(`/api/plugins/telemetry/DEVICE/${state.deviceId}/values/attributes/CLIENT_SCOPE?keys=${encodeURIComponent(ATTRIBUTE_KEYS)}`),
      apiFetch(`/api/alarm/DEVICE/${state.deviceId}?pageSize=10&page=0&searchStatus=ACTIVE`)
    ]);

    /* Discard stale poll response if a user action or newer poll started while waiting */
    if (mySeq !== state.pollSeq) return;

    renderTelemetry(ts || {});
    renderAttributes(attrs || []);
    renderAlarms((alarms && alarms.data) || []);

    const nowStr = new Date().toLocaleTimeString('vi-VN');
    syncEl.textContent = `Đồng bộ ${nowStr}`;
    syncEl.className = 'pill pill-ok';
  } catch (err) {
    syncEl.textContent = 'Lỗi đồng bộ: ' + err.message;
    syncEl.className = 'pill pill-danger';
  } finally {
    state.isPolling = false;
  }
}

function getTsVal(ts, key) {
  return (ts[key] && ts[key][0]) ? ts[key][0].value : null;
}

async function renderTelemetry(ts) {
  const lt = getTsVal(ts, 'living_temp');
  const lh = getTsVal(ts, 'living_hum');
  const l1 = getTsVal(ts, 'bed1_lux');
  const l2 = getTsVal(ts, 'bed2_lux');
  const gas = getTsVal(ts, 'kitchen_gas');
  const ft = getTsVal(ts, 'fridge_temp');
  const w1 = getTsVal(ts, 'wc1_motion');
  const w2 = getTsVal(ts, 'wc2_motion');
  const enc = getTsVal(ts, 'enc_payload');

  const elLt = document.getElementById('val-living_temp');
  elLt.textContent = lt !== null ? `${lt} °C` : '-- °C';
  elLt.className = 'sensor-pill' + (Number(lt) > 30 ? ' alert' : '');

  document.getElementById('val-living_hum').textContent = lh !== null ? `${lh} %` : '-- %';
  document.getElementById('val-bed1_lux').textContent = l1 !== null ? `Ánh sáng: ${l1} %` : 'Ánh sáng: -- %';
  document.getElementById('val-bed2_lux').textContent = l2 !== null ? `Ánh sáng: ${l2} %` : 'Ánh sáng: -- %';

  const elGas = document.getElementById('val-kitchen_gas');
  elGas.textContent = gas !== null ? `Gas: ${gas} %` : 'Gas: -- %';
  elGas.className = 'sensor-pill' + (Number(gas) > 60 ? ' alert' : '');

  const elFt = document.getElementById('val-fridge_temp');
  elFt.textContent = ft !== null ? `Tủ lạnh: ${ft} °C` : 'Tủ lạnh: -- °C';
  elFt.className = 'sensor-pill' + (Number(ft) > 8 ? ' alert' : '');

  const elW1 = document.getElementById('val-wc1_motion');
  elW1.textContent = Number(w1) === 1 ? 'Người: CÓ' : 'Người: Không';
  elW1.className = 'sensor-pill' + (Number(w1) === 1 ? ' active' : '');

  const elW2 = document.getElementById('val-wc2_motion');
  elW2.textContent = Number(w2) === 1 ? 'Người: CÓ' : 'Người: Không';
  elW2.className = 'sensor-pill' + (Number(w2) === 1 ? ' active' : '');

  if (enc && enc !== state.lastEncPayload) {
    state.lastEncPayload = enc;
    document.getElementById('aes-raw').textContent = enc;
    const statusEl = document.getElementById('aes-status');
    try {
      const { ivHex, plaintext } = await decryptAes128CbcB64(enc, state.aesKeyStr);
      document.getElementById('aes-iv').textContent = ivHex;
      document.getElementById('aes-plain').textContent = plaintext;
      statusEl.textContent = 'AES-128 Verified';
      statusEl.className = 'pill pill-ok';
    } catch (err) {
      document.getElementById('aes-plain').textContent = 'Giải mã lỗi: ' + err.message;
      statusEl.textContent = 'Sai khóa / lỗi';
      statusEl.className = 'pill pill-danger';
    }
  }
}

function renderAttributes(attrList) {
  const map = {};
  for (const item of attrList) map[item.key] = item.value;
  const now = Date.now();

  document.querySelectorAll('input[type="checkbox"][data-attr]').forEach((cb) => {
    const k = cb.dataset.attr;
    const held = (state.holdUntil[k] || 0) > now;
    if (!cb.disabled && !held && map[k] !== undefined) {
      cb.checked = Number(map[k]) === 1;
    }
  });

  const stoveHeld = (state.holdUntil['kitchen_stove_level'] || 0) > now;
  if (!state.isInteracting && !stoveHeld && map['kitchen_stove_level'] !== undefined) {
    stoveSlider.value = Number(map['kitchen_stove_level']);
    document.getElementById('lbl-stove-lvl').textContent = stoveSlider.value;
  }

  ['living_ac_set', 'bed1_ac_set', 'bed2_ac_set', 'kitchen_oven_set'].forEach((k) => {
    const inp = document.getElementById('inp-' + k);
    const held = (state.holdUntil[k] || 0) > now;
    if (inp && document.activeElement !== inp && !held && map[k] !== undefined) {
      inp.value = Number(map[k]);
    }
  });
}

function renderAlarms(alarms) {
  const badge = document.getElementById('alarm-badge');
  const box = document.getElementById('alarm-list');
  badge.textContent = `${alarms.length} Cảnh báo`;
  badge.className = alarms.length > 0 ? 'pill pill-danger' : 'pill pill-neutral';

  if (alarms.length === 0) {
    box.className = 'log-box empty-state';
    box.textContent = 'Không có cảnh báo đang hoạt động.';
    return;
  }

  box.className = 'log-box';
  box.innerHTML = alarms.map(a => {
    const t = new Date(a.createdTime).toLocaleTimeString('vi-VN');
    return `
      <div class="alarm-row">
        <div>
          <strong>${a.type}</strong>
          <small>${a.severity} • ${a.status} • ${t}</small>
        </div>
        <button class="btn-mini" onclick="clearAlarm('${a.id.id}')">Xác nhận</button>
      </div>
    `;
  }).join('');
}

window.clearAlarm = async function(alarmId) {
  try {
    await apiFetch(`/api/alarm/${alarmId}/clear`, { method: 'POST' });
    refreshAll();
  } catch (err) {
    addRpcLog(false, 'Clear alarm error: ' + err.message);
  }
};

function addRpcLog(ok, text) {
  const box = document.getElementById('rpc-log');
  const div = document.createElement('div');
  div.className = 'log-item ' + (ok ? 'ok' : 'err');
  div.textContent = `[${new Date().toLocaleTimeString('vi-VN')}] ${text}`;
  box.prepend(div);
}
