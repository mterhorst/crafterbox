import { LitElement, html, css } from './lib/lit-core.min.js';
import Helpers from "./helpers.js";
import './core-icon.js';
import './button-icon.js';
import { formStyles } from './shared-styles.js';

class PlasmaController extends Helpers.Mixin(LitElement) {
    static styles = [formStyles, css`
        :host {
            display: block;
            text-align: center;
            font-family: sans-serif;
            max-width: 800px;
            margin: 0 auto;
        }

        .range-row {
            display: flex;
            align-items: center;
            gap: 10px;
            width: 100%;
        }
        .range-row input[type="range"] {
            flex: 1;
        }
        .range-value {
            min-width: 36px;
            text-align: right;
            font-size: 14px;
        }

        .error-banner {
            background: #fff3cd;
            border: 1px solid #ffc107;
            border-radius: 4px;
            padding: 10px 16px;
            margin-bottom: 16px;
            color: #856404;
            text-align: left;
            max-width: 400px;
            margin-left: auto;
            margin-right: auto;
        }

        .show-actions {
            flex-direction: row;
            gap: 8px;
        }

        .animation-start {
            font-size: 14px;
            color: #888;
            padding: 6px 0;
        }

        .color-swatch {
            display: inline-block;
            width: 14px;
            height: 14px;
            border: 1px solid #888;
            border-radius: 3px;
            vertical-align: middle;
            margin-right: 4px;
        }

        .input-group input[type="color"] {
            width: 100%;
            height: 40px;
            padding: 2px;
            border: 1px solid #ccc;
            border-radius: 4px;
            box-sizing: border-box;
            cursor: pointer;
        }

        .show-description {
            font-size: 14px;
            line-height: 1.4;
            color: #444;
            text-align: left;
            margin-top: 8px;
            padding: 8px 10px;
            border: 1px solid #e0e0e0;
            border-radius: 4px;
            background: #fafafa;
            width: 100%;
            box-sizing: border-box;
        }
    `];

    static properties = {
        status: { type: String },
        settings: { type: Object },
        brightnessPct: { type: Number },
    };

    get isError() {
        return !!this.settings.spiError;
    }

    constructor() {
        super();
        this.status = "Initializing...";
        this.settings = {};
        this.brightnessPct = 100;
    }

    render() {
        const shows = this.settings.shows ?? [];
        const animations = Object.entries(this.settings.animations ?? {});
        const animationsEnabled = this.settings.currentShow === 'Animation';
        const isColorShow = this.settings.currentShow === 'Color';
        const selectedAnimationDescription = animations.find(([animation]) => animation === this.settings.currentAnimation)?.[1] ?? '';

        return html`
            <div class="status-bar">
                <p class="status-msg">${this.status}</p>
                <button-icon name="save_24dp" text="Save" @button-click=${this.updateSettings}></button-icon>
            </div>

            <div class="animation-start">Showing: ${this.renderShowing()}</div>

            ${this.settings.spiError ? html`
                <div class="error-banner">
                    <strong>Hardware Error:</strong> ${this.settings.spiError}
                </div>
            ` : ''}

            <div class="controls">
                <div class="input-group checkbox-group">
                    <input
                        type="checkbox"
                        id="chkAutoStart"
                        ?checked=${this.settings.autoStart}
                        @change=${e => this.settings = { ...this.settings, autoStart: e.target.checked }}>
                    <label for="chkAutoStart">Auto Start</label>
                </div>

                <div class="input-group">
                    <label>SPI Device Path:</label>
                    <input
                        type="text"
                        .value=${this.settings.spiDevicePath ?? ''}
                            @input=${e => this.settings = { ...this.settings, spiDevicePath: e.target.value }}>
                </div>

                <div class="input-group">
                    <label>Number of LEDs:</label>
                    <input
                        type="number"
                        min="0"
                        .value=${this.settings.numberOfLeds ?? 0}
                        @change=${e => this.settings = { ...this.settings, numberOfLeds: parseInt(e.target.value) || 0 }}>
                </div>

                <div class="input-group">
                    <label>Max Brightness: ${this.brightnessPct}%</label>
                    <div class="range-row">
                        <input
                            type="range"
                            min="1"
                            max="100"
                            .value=${this.brightnessPct}
                            @input=${e => this.brightnessPct = parseInt(e.target.value)}>
                        <span class="range-value">${this.brightnessPct}%</span>
                    </div>
                </div>

                <div class="input-group">
                    <label>Current Show:</label>
                    <select
                        .value=${this.settings.currentShow ?? ''}
                        @change=${e => this.settings = { ...this.settings, currentShow: e.target.value }}>
                        ${shows.map(show => html`
                            <option value="${show}" ?selected=${show === this.settings.currentShow}>${this.formatShowName(show)}</option>
                        `)}
                    </select>
                </div>

                ${isColorShow ? html`
                    <div class="input-group">
                        <label>Color:</label>
                        <input
                            type="color"
                            .value=${this.settings.currentColor ?? '#ffffff'}
                            @input=${e => this.settings = { ...this.settings, currentColor: e.target.value }}>
                        <div class="show-description">${this.settings.currentColor ?? '#ffffff'}</div>
                    </div>
                ` : html`
                    <div class="input-group">
                        <label>Animation:</label>
                        <select
                            .value=${this.settings.currentAnimation}
                            ?disabled=${!animationsEnabled}
                            @change=${e => this.settings = { ...this.settings, currentAnimation: e.target.value }}>
                            ${animations.map(([animation, description]) => html`
                                <option value="${animation}" title="${description}" ?selected=${animation === this.settings.currentAnimation}>${this.formatShowName(animation)}</option>
                            `)}
                        </select>
                        ${selectedAnimationDescription ? html`
                            <div class="show-description">${selectedAnimationDescription}</div>
                        ` : ''}
                    </div>
                `}

                <div class="input-group show-actions">
                    <button-icon name="play_circle_24dp" text="Start" ?disabled=${this.isError} @button-click=${this.startShow}></button-icon>
                    <button-icon name="stop_circle_24dp" text="Stop" ?disabled=${this.isError} @button-click=${this.stopShow}></button-icon>
                </div>
            </div>
        `;
    }

    renderShowing() {
        const running = this.settings.running;

        if (running?.kind === 'Color') {
            return html`<span class="color-swatch" style="background:${running.value}"></span>Color ${running.value}`;
        }

        if (running?.kind === 'Animation') {
            return `Animation ${this.formatShowName(running.value)}`;
        }

        return 'Nothing';
    }

    formatShowName(show) {
        return show.charAt(0).toUpperCase() + show.slice(1).replace(/([A-Z])/g, ' $1');
    }

    async startShow() {
        this.status = "Starting show...";
        try {
            const response = await Helpers.sendPushRequest("StartShow", {});
            this.status = response?.error ? "Error: " + response.error : "Show started.";
            await this.refreshRunning();
        } catch (e) {
            this.status = "Error starting show.";
            console.error(e);
        }
    }

    async stopShow() {
        this.status = "Stopping show...";
        try {
            const response = await Helpers.sendPushRequest("StopShow", {});
            this.status = response?.error ? "Error: " + response.error : "Show stopped.";
            await this.refreshRunning();
        } catch (e) {
            this.status = "Error stopping show.";
            console.error(e);
        }
    }

    firstUpdated() {
        this.init();
    }

    async updateSettings() {
        this.status = "Saving settings...";
        try {
            const response = await Helpers.sendPushRequest("UpdatePlasmaSettings", {
                ...this.settings,
                maxBrightness: Math.round((this.brightnessPct / 100) * 255)
            });

            if (response && response.error) {
                this.status = "Error saving: " + response.error;
            } else {
                this.status = "Settings saved successfully.";
                await this.refreshRunning();
            }
        } catch (e) {
            this.status = "Error saving settings.";
            console.error(e);
        }
    }

    async refreshRunning() {
        try {
            const response = await Helpers.sendPushRequest("GetPlasmaSettings", {});
            if (!response?.code && !response?.error) {
                this.settings = { ...this.settings, running: response.running };
            }
        } catch (e) {
            console.error(e);
        }
    }

    async init() {
        try {
            const response = await Helpers.sendPushRequest("GetPlasmaSettings", {});

            if (response.code || response.error) {
                this.status = response.error || "Error fetching settings";
                return;
            }

            this.settings = response;
            this.brightnessPct = Math.max(1, Math.round((response.maxBrightness / 255) * 100));
            this.status = "Ready";
        } catch (e) {
            this.status = "Connection error";
            console.error(e);
        }
    }
}

customElements.define('plasma-controller', PlasmaController);