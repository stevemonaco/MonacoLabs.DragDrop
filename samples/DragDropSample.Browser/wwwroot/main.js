import { dotnet } from './_framework/dotnet.js'

const is_browser = typeof window != "undefined";
if (!is_browser) throw new Error(`Expected to be running in a browser`);

let failed = false;

function onUnhandledError(error) {
    if (failed) return;
    failed = true;

    const splash = document.querySelector('.avalonia-splash');
    const message = splash.querySelector('.splash-error');
    splash.classList.remove('splash-close');
    message.textContent = String(error);
    message.hidden = false;
}

// Avalonia's screen probe queries 'window-management' without a catch, and Firefox rejects names it doesn't know.
const queryPermission = navigator.permissions?.query.bind(navigator.permissions);
if (queryPermission)
    navigator.permissions.query = async descriptor => {
        try { return await queryPermission(descriptor); }
        catch (error) { if (error instanceof TypeError) return { state: 'denied' }; throw error; }
    };

window.addEventListener('error', e => onUnhandledError(e.error ?? e.message));
window.addEventListener('unhandledrejection', e => onUnhandledError(e.reason));

const rootStyle = document.documentElement.style;

const dotnetRuntime = await dotnet
    .withDiagnosticTracing(false)
    .withApplicationArgumentsFromQuery()
    // withModuleConfig is missing from dotnet.d.ts but is where dotnet.js reads the progress hook.
    .withModuleConfig({
        onDownloadResourceProgress: (loaded, total) =>
            rootStyle.setProperty('--wasm-load-percentage', `${Math.round(loaded / total * 100)}%`)
    })
    .create();

rootStyle.setProperty('--wasm-load-percentage', '100%');

const config = dotnetRuntime.getConfig();
await dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href]);
