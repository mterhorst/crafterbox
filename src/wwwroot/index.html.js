import { LitElement, html, css } from './lib/lit-core.min.js';
import Helpers from './helpers.js';
import './button-icon.js';
import './updater.js';

class IndexController extends LitElement {
    static styles = css`
        :host {
            display: block;
            text-align: center;
            font-family: sans-serif;
            max-width: 800px;
            margin: 20px auto 0;
        }

        .status-msg {
            font-style: italic;
            color: #666;
        }

        .system-info {
            font-size: 0.85rem;
            color: #666;
        }

        .system-section {
            margin: 16px 0;
        }

        .system-section h2 {
            font-size: 1rem;
            margin: 0 0 8px;
        }

        .system-cards {
            display: flex;
            flex-wrap: wrap;
            justify-content: center;
        }

        .system-actions {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 4px;
            margin-top: 8px;
        }

        .system-card .system-info {
            margin: 0;
        }

        .system-actions .status-msg {
            margin: 4px 0;
        }

        .system-card {
            display: block;
            min-width: 260px;
            margin: 4px;
            padding: 8px 12px;
            border: 1px solid #ddd;
            border-radius: 6px;
            text-align: left;
        }
    `;

    static properties = {
        status: { type: String },
        statusTarget: { type: String },
        server: { type: Object },
        devices: { type: Array },
        serverLoaded: { type: Boolean },
        devicesLoaded: { type: Boolean },
    };

    constructor() {
        super();
        this.status = "";
        this.statusTarget = "";
        this.server = null;
        this.devices = [];
        this.serverLoaded = false;
        this.devicesLoaded = false;
        this.showClearCache = Helpers.isAzureWebsiteHost(window.location.hostname);
        this.showForceSubscribe = Helpers.isLocalOrPrivateNetworkHost(window.location.hostname);
        this.isLocalHost = Helpers.isLocalOrPrivateNetworkHost(window.location.hostname);
    }

    canShowUpdater(device) {
        return device.isLocal && this.isLocalHost && device.buildEnvironment === 'PRODUCTION';
    }

    firstUpdated() {
        this.loadLocalSystemInfo();
        this.loadPushedSystemInfo();
    }

    async loadLocalSystemInfo() {
        try {
            const response = await fetch('/api/system_info');
            if (response.ok) {
                this.addSystemInfo(await response.json(), true);
            }
        } catch (e) {
            console.error(e);
        } finally {
            this.serverLoaded = true;
        }
    }

    async loadPushedSystemInfo() {
        try {
            this.addSystemInfo(await Helpers.sendPushRequest("GetSystemInfo", {}));
        } catch (e) {
            console.error(e);
        } finally {
            this.devicesLoaded = true;
        }
    }

    addSystemInfo(info, isLocal = false) {
        if (info?.role === 'Server') {
            this.server = info;
        } else if (info?.role === 'Device') {
            isLocal ||= Helpers.isLoopbackHost(window.location.hostname);
            const index = this.devices.findIndex(d => d.url === info.url);
            if (index === -1) {
                this.devices = [...this.devices, { ...info, isLocal }];
            } else if (isLocal) {
                this.devices = this.devices.map((d, i) => i === index ? { ...d, isLocal } : d);
            }
        }
    }

    renderSystemCard(info, actions = '') {
        return html`
            <div class="system-card">
                <p class="system-info">
                    ${info.url ? html`Address: <a href=${info.url} target="_blank" rel="noopener">${info.url}</a><br>` : ''}
                    Operating System: ${info.operatingSystem}<br>
                    CPU Architecture: ${info.architecture}<br>
                    .NET Version: ${info.dotNetVersion}<br>
                    Available Memory: ${info.availableMemory}<br>
                    Is AOT: ${info.isAot ? 'true' : 'false'}
                    ${info.buildDate ? html`<br>Build: ${info.buildDate} · Environment: ${info.buildEnvironment}` : ''}
                </p>
                ${actions}
            </div>
        `;
    }

    renderStatus(target) {
        return this.status && this.statusTarget === target ? html`<p class="status-msg">${this.status}</p>` : '';
    }

    renderServerActions() {
        if (!this.showClearCache) {
            return '';
        }

        return html`
            <div class="system-actions">
                <button-icon name="delete_24dp" text="Clear Cache" @button-click=${this.clearCache}></button-icon>
                ${this.renderStatus('server')}
            </div>
        `;
    }

    renderDeviceActions(device) {
        const showForceSubscribe = device.isLocal && this.showForceSubscribe;
        const showUpdater = this.canShowUpdater(device);

        return html`
            <div class="system-actions">
                ${showForceSubscribe ? html`<button-icon name="published_with_changes_24dp" text="Force subscribe" @button-click=${this.forceSubscribe}></button-icon>` : ''}
                ${showUpdater ? html`<app-updater></app-updater>` : ''}
                ${html`<button-icon name="power_settings_new_24dp" text="Shutdown" @button-click=${() => this.shutdown(device)}></button-icon>`}
                ${device.isLocal ? this.renderStatus('device') : ''}
                ${this.renderStatus(device.url)}
            </div>
        `;
    }

    renderServerSection() {
        return html`
            <section class="system-section">
                <h2>Server</h2>
                <div class="system-cards">
                    ${this.server
                        ? this.renderSystemCard(this.server, this.renderServerActions())
                        : html`<p class="system-info">${this.serverLoaded ? 'Server information unavailable.' : 'Loading...'}</p>`}
                </div>
            </section>
        `;
    }

    renderDevicesSection() {
        return html`
            <section class="system-section">
                <h2>Devices</h2>
                <div class="system-cards">
                    ${this.devices.length
                        ? this.devices.map(device => this.renderSystemCard(device, this.renderDeviceActions(device)))
                        : html`<p class="system-info">${this.devicesLoaded ? 'No device information available.' : 'Loading...'}</p>`}
                </div>
            </section>
        `;
    }

    render() {
        return html`
            ${this.renderServerSection()}
            ${this.renderDevicesSection()}
        `;
    }

    async clearCache() {
        this.statusTarget = "server";
        this.status = "Clearing cache...";
        try {
            const response = await fetch('/api/clear_cache', { method: 'POST' });

            if (response.ok) {
                this.status = "Cache cleared successfully.";
            } else {
                this.status = `Failed to clear cache. Server responded with status ${response.status}`;
            }
        } catch (e) {
            this.status = "Error clearing cache.";
            console.error(e);
        }
    }

    async shutdown(device) {
        if (!confirm('Shut down the device? It will need to be powered on again manually.')) {
            return;
        }

        this.statusTarget = device.url;
        this.status = "Shutting down...";
        try {
            const response = await Helpers.sendPushRequest("ShutdownDevice", {});

            if (response?.error) {
                this.status = `Failed to shut down: ${response.error}`;
            } else {
                this.status = "Device is shutting down.";
            }
        } catch (e) {
            this.status = "Error shutting down.";
            console.error(e);
        }
    }

    async forceSubscribe() {
        this.statusTarget = "device";
        this.status = "Forcing subscribe...";
        try {
            const response = await fetch('/api/device/force_subscribe', { method: 'POST' });

            if (response.ok) {
                this.status = "Subscription re-registered successfully.";
            } else {
                const error = await response.json().catch(() => null);
                this.status = error?.error
                    ? `Failed to force subscribe: ${error.error}`
                    : `Failed to force subscribe. Server responded with status ${response.status}`;
            }
        } catch (e) {
            this.status = "Error forcing subscribe.";
            console.error(e);
        }
    }
}

customElements.define('index-controller', IndexController);
