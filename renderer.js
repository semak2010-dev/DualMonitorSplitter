const { ipcRenderer } = require('electron');

// Store application state
let gameState = {
  mode: 'office', // 'office' or 'gamepad'
  activeMonitor: 'left',
  hotkeyEnabled: true
};

// Hotkey configuration (Windows)
const HOTKEYS = {
  TOGGLE_GAMEPAD: 'Control+G',
  SWITCH_LEFT: 'Alt+Left',
  SWITCH_RIGHT: 'Alt+Right',
  OFFICE_MODE: 'Control+. (period)'
};

// Listen for hotkey events
document.addEventListener('keydown', (e) => {
  // Check for toggling gamepad mode (Ctrl+G)
  if (e.ctrlKey && e.key === 'g') {
    e.preventDefault();
    toggleGamepadMode();
    return;
  }

  // Check for monitor switching (Alt + Arrow)
  if (e.altKey) {
    if (e.key === 'ArrowLeft') {
      switchMonitor('left');
    } else if (e.key === 'ArrowRight') {
      switchMonitor('right');
    }
    return;
  }

  // In gamepad mode, route keyboard inputs to virtual gamepad
  if (gameState.mode === 'gamepad' && gameState.hotkeyEnabled) {
    routeInputToGamepad(e);
  }
});

// Toggle between office and gamepad modes
function toggleGamepadMode() {
  gameState.mode = gameState.mode === 'office' ? 'gamepad' : 'office';
  
  // Notify main process to update virtual gamepad
  ipcRenderer.send('toggle-gamepad-mode', gameState.mode === 'gamepad');
  
  updateUI();
}

// Switch active monitor
function switchMonitor(side) {
  // This would implement proper monitor switching logic
  console.log(`Switching monitor to: ${side}`);
  gameState.activeMonitor = side;
  updateUI();
}

// Route keyboard input to virtual gamepad in gamepad mode
function routeInputToGamepad(e) {
  const keyMap = {
    'KeyA': 'leftClick',
    'KeyD': 'rightClick',
    'KeyS': 'middleClick',
    'KeyW': 'axis0', // Left stick X
    'KeyE': 'axis1'   // Right stick Y
  };

  if (keyMap[e.key]) {
    const buttonOrAxis = keyMap[e.key];
    
    if (['leftClick', 'rightClick', 'middleClick'].includes(buttonOrAxis)) {
      ipcRenderer.send('set-virtual-gamepad-button', 
        ['leftClick', 'rightClick', 'middleClick'].indexOf(buttonOrAxis),
        e.type === 'keydown' ? true : false
      );
    } else if (buttonOrAxis === 'axis0') {
      // Left stick X axis
      const x = e.clientX - window.innerWidth / 2;
      ipcRenderer.send('set-virtual-gamepad-axis', 0, Math.abs(x) / window.innerWidth * 32767, true);
    } else if (buttonOrAxis === 'axis1') {
      // Right stick Y axis
      const y = window.innerHeight - e.clientY;
      ipcRenderer.send('set-virtual-gamepad-axis', 1, Math.abs(y) / window.innerHeight * 32767, false);
    }
  }
}

// Mouse click handling in gamepad mode
document.addEventListener('mousedown', (e) => {
  if (gameState.mode === 'gamepad' && gameState.hotkeyEnabled) {
    const buttonMap = {
      0: 'leftClick',
      2: 'rightClick',
      4: 'middleClick'
    };

    if (buttonMap[e.button] !== undefined) {
      ipcRenderer.send('set-virtual-gamepad-button', 
        ['leftClick', 'rightClick', 'middleClick'].indexOf(buttonMap[e.button]),
        true
      );
    }
  }
});

// Update UI to show current mode
function updateUI() {
  const statusEl = document.getElementById('status');
  if (statusEl) {
    const modeText = gameState.mode === 'office' ? 'Office Mode' : 'Gamepad Mode';
    const monitorText = gameState.activeMonitor === 'left' ? 'Left Monitor (Office)' : 'Right Monitor (Gaming)';
    statusEl.textContent = `[${modeText}] | ${monitorText}`;
  }

  if (document.getElementById('mode-indicator')) {
    document.getElementById('mode-indicator').checked = gameState.mode === 'gamepad';
  }
}

// Listen for IPC messages from main process
window.addEventListener('message', (e) => {
  switch(e.data.type) {
    case 'gamepad-mode-enabled':
      gameState.mode = 'gamepad';
      updateUI();
      break;
    case 'gamepad-mode-disabled':
      gameState.mode = 'office';
      updateUI();
      break;
  }
});

// Initial UI setup
document.addEventListener('DOMContentLoaded', () => {
  updateUI();
  
  const statusEl = document.getElementById('status');
  if (statusEl) {
    statusEl.textContent = '[Office Mode] | Left Monitor (Office)';
  }
});
