import { LitElement, html, css } from './lib/lit-core.min.js';
import Helpers from './helpers.js';
import './button-icon.js';

class Updater extends LitElement {
    static styles = css`
        :host {
            display: block;
            font-family: sans-serif;
        }

        .update-msg {
            font-size: 0.85rem;
            color: #666;
            margin: 4px 0;
        }
    `;

    static properties = {
        updateInfo: { type: Object },
        checking: { type: Boolean },
        message: { type: String },
    };

    constructor() {
        super();
        this.updateInfo = null;
        this.checking = false;
        this.message = "";
        this.enabled = Helpers.isLocalOrPrivateNetworkHost(window.location.hostname);
    }

    async checkForUpdate() {
        this.checking = true;
        this.message = "";
        this.updateInfo = null;
        try {
            const response = await fetch('/api/device/check_update');
            if (response.ok) {
                this.updateInfo = await response.json();
                if (!this.updateInfo.isAvailable) {
                    this.message = `You are up to date (version ${this.updateInfo.currentVersion}).`;
                }
            } else {
                const error = await response.json().catch(() => null);
                this.message = error?.error ?? "Failed to check for updates.";
            }
        } catch (e) {
            this.message = "Error checking for updates.";
            console.error(e);
        } finally {
            this.checking = false;
        }
    }

    render() {
        if (!this.enabled) {
            return '';
        }

        return html`
            <button-icon name="update_24dp" text="Check for Updates..." ?disabled=${this.checking} @button-click=${this.checkForUpdate}></button-icon>
            ${this.message ? html`<p class="update-msg">${this.message}</p>` : ''}
            ${this.updateInfo?.isAvailable ? html`
                <p class="update-msg">
                    Current version: ${this.updateInfo.currentVersion}<br>
                    New version available: ${this.updateInfo.newVersion}
                </p>
                <button-icon name="published_with_changes_24dp" text="Update to ${this.updateInfo.newVersion}" @button-click=${this.startUpdate}></button-icon>
            ` : ''}
        `;
    }

    startUpdate() {
        // Intentionally does nothing for now.
    }
}

customElements.define('app-updater', Updater);
