// Simple JS front end logic

const STORAGE_KEY = 'battleship.gameId';

//
// API
//

async function send(path, init) {
  const resp = await fetch(path, {
    headers: { 'Content-Type': 'application/json' },
    ...init,
  });

  if (!resp.ok) {
    let detail = `${resp.status} ${resp.statusText}`;

    try {
      const body = await resp.json();

      if (body?.detail) detail = body.detail; // ProblemDetails
    }
    catch{ /* ignore non-JSON bodies */ }

    throw new Error(detail);
  }

  return resp.json();
}

const api = {
  createGame: (req) => send('/games', { method: 'POST', body: JSON.stringify(req) }),
  getGame: (id) => send(`/games/${id}`),
  fireShot: (id, x, y) => send(`/games/${id}/shots`, { method: 'POST', body: JSON.stringify({ x, y }) }),
  getSummaries: () => send('/summaries'),
};

//
// State
//

const state = {
  gameId: null,
  size: 10,
  shots: new Map(),
  isWon: false,
};

//
// DOM helpers
//

const el = (id) => document.getElementById(id);

function glyph(outcome) {
  if (outcome === 'hit') return '💣';
  if (outcome === 'sunk') return '💥';
  return '';
}

function renderBoard() {
  const board = el('board');
  board.style.gridTemplateColumns = `repeat(${state.size}, 36px)`;
  board.style.gridTemplateRows = `repeat(${state.size}, 36px)`;
  board.replaceChildren();

  for (let y = 0; y < state.size; y++) {
    for (let x = 0; x < state.size; x++) {
      const outcome = state.shots.get(`${x},${y}`);
      const cell = document.createElement('div');
      cell.className = 'cell';

      if (outcome) {
        cell.classList.add('shot', outcome);
        cell.textContent = glyph(outcome);
      }

      cell.addEventListener('click', () => fire(x, y));
      board.appendChild(cell);
    }
  }
}

function setSunk(list) {
  const wrap = el('sunkWrap');
  if (list && list.length) {
    el('sunkShips').textContent = list.join(', ');
    wrap.hidden = false;
  }
  else {
    wrap.hidden = true;
  }
}

function showToast(message, win = false) {
  const toast = el('toast');
  toast.textContent = message;
  toast.classList.toggle('win', win);
  toast.hidden = false;
}

function clearToast() { el('toast').hidden = true; }

function showError(message) {
  const error = el('error');
  error.textContent = message;
  error.hidden = false;
}

function clearError() { el('error').hidden = true; }

//
// Actions
//

async function newGame() {
  clearError();
  clearToast();

  try {
    const resp = await api.createGame({
      boardSize: Number(el('boardSize').value),
      noAdjacency: el('noAdjacency').checked,
    });

    state.gameId = resp.gameId;
    state.size = resp.boardSize;
    state.shots = new Map();
    state.isWon = false;

    el('shotsFired').textContent = '0';
    el('shipsRemaining').textContent = resp.shipCount;

    setSunk([]);
    renderBoard();

    localStorage.setItem(STORAGE_KEY, resp.gameId);
  }
  catch (e) {
    showError(e.message);
  }
}

async function fire(x, y) {
  if (!state.gameId || state.isWon) return;
  if (state.shots.has(`${x},${y}`)) return;

  clearError();

  try {
    const resp = await api.fireShot(state.gameId, x, y);
    if (resp.alreadyShot) return;

    state.shots.set(`${x},${y}`, resp.outcome);

    el('shotsFired').textContent = resp.shotsFired;
    el('shipsRemaining').textContent = resp.shipsRemaining;

    setSunk(resp.shipsSunkSoFar);
    renderBoard();

    if (resp.outcome === 'sunk' && resp.sunkShipName) {
      showToast(`You sunk the ${resp.sunkShipName}!`);
    }
    else if (resp.outcome === 'hit') {
      showToast('Hit!');
    }
    else {
      showToast('Miss.');
    }

    if (resp.isWon) {
      state.isWon = true;
      showToast(`Victory! Fleet sunk in ${resp.shotsFired} shots.`, true);
      await loadSummaries();
    }
  }
  catch (e) {
    showError(e.message);
  }
}

// Restore an in-progress (or finished) game from the server so a page reload
// doesn't lose state. Returns false if the saved id is gone (e.g. server restart).
async function rehydrate(id) {
  try {
    const s = await api.getGame(id);

    state.gameId = id;
    state.size = s.boardSize;
    state.shots = new Map(s.shots.map((shot) => [`${shot.x},${shot.y}`, shot.outcome]));
    state.isWon = s.isWon;

    el('shotsFired').textContent = s.shotsFired;
    el('shipsRemaining').textContent = s.shipsRemaining;

    setSunk(s.sunkShips ?? []);
    renderBoard();

    return true;
  }
  catch {
    localStorage.removeItem(STORAGE_KEY);
    return false;
  }
}

async function loadSummaries() {
  const loading = el('lbLoading');
  const empty = el('lbEmpty');
  const table = el('lbTable');

  loading.hidden = false;
  empty.hidden = true;
  table.hidden = true;

  try {
    const rows = await api.getSummaries();
    if (rows.length === 0) {
      empty.hidden = false;
      return;
    }

    const body = el('lbBody');
    body.replaceChildren();

    rows.forEach((s, i) => {
      const tr = document.createElement('tr');
      const cells = [i + 1, s.totalShots, `${s.boardSize}×${s.boardSize}`, `${s.durationSeconds.toFixed(1)}s`];
      for (const value of cells) {
        const td = document.createElement('td');
        td.textContent = value;
        tr.appendChild(td);
      }
      body.appendChild(tr);
    });

    table.hidden = false;
  }
  catch (e) {
    showError(e.message);
  }
  finally {
    loading.hidden = true;
  }
}

//
// Initialization
//

el('newGame').addEventListener('click', newGame);

(async function init() {
  await loadSummaries();
  const saved = localStorage.getItem(STORAGE_KEY);

  if (saved && (await rehydrate(saved))) return;

  await newGame();
})();
