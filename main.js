const { app, BrowserWindow, ipcMain } = require('electron');
const path = require('path');

let mainWindow;

function createWindow() {
  mainWindow = new BrowserWindow({
    width: 1400,
    height: 900,
    minWidth: 1280,
    minHeight: 720,
    frame: false,
    backgroundColor: '#1e1e1e',
    webPreferences: {
      nodeIntegration: true,
      contextIsolation: false,
      enableRemoteModule: true
    }
  });

  mainWindow.loadFile('index.html');
  
  // Listen for IPC messages from renderer
  mainWindow.webContents.on('ipc-message', (event, channel, arg) => {
    switch(channel) {
      case 'update-status':
        event.sender.send('main-window-update', arg);
        break;
      case 'toggle-gamepad-mode':
        if (arg === true) {
          mainWindow.webContents.send('gamepad-mode-enabled');
        } else {
          mainWindow.webContents.send('gamepad-mode-disabled');
        }
        break;
    }
  });
}

app.whenReady().then(() => {
  createWindow();

  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) createWindow();
  });
});

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});

// IPC handlers for input isolation
ipcMain.handle('get-monitor-info', async () => {
  const { system } = require('systeminformation');
  return system.monitors.map(m => ({
    id: m.id,
    x1: m.x1, y1: m.y1, x2: m.x2, y2: m.y2,
    name: m.name || `Monitor ${m.id}`
  }));
});

ipcMain.handle('get-joystick-inputs', async () => {
  // Get all joystick/gamepad inputs
  return []; // Placeholder - implement with proper HID access
});

ipcMain.handle('set-virtual-gamepad-button', (event, buttonIndex, pressed) => {
  console.log(`Set virtual gamepad button ${buttonIndex} to ${pressed}`);
  return true;
});

ipcMain.handle('set-virtual-gamepad-axis', (event, axisIndex, value, isX) => {
  console.log(`Set virtual gamepad axis ${axisIndex} to ${value} (${isX ? 'X' : 'Y'})`);
  return true;
});
