if (window.top === window && location.origin === 'http://127.0.0.1:8193') {
  const send = (command, payload) => {
    window.chrome.webview.postMessage({ command, payload });
    return Promise.resolve();
  };
  window.__TAURI__ = {
    core: { invoke: send },
    window: { getCurrentWindow: () => ({ close: () => send('close') }) },
  };
}
