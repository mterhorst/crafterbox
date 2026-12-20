import { LitElement, html, css } from './lib/lit-core.min.js';
import uPlot from './lib/uPlot.esm.js';
import Helpers from "./helpers.js";
import { formStyles } from './shared-styles.js';
import './core-icon.js';
import './button-icon.js';

class KitronikController extends Helpers.Mixin(LitElement) {
    static styles = [formStyles, css`
        :host {
            display: block;
            text-align: center;
            font-family: sans-serif;
            max-width: 800px;
            margin: 0 auto;
        }

        .auto-refresh {
            display: flex;
            flex-direction: row;
            justify-content: center;
            align-items: center;
            width: 100%;
            max-width: none;
            margin: 4px 0 0;
        }

        .tabs {
            display: flex;
            flex-wrap: wrap;
            justify-content: center;
            margin-top: 20px;
            border-top: 1px solid #eee;
        }

        .tabs input[type="radio"] {
            display: none;
        }

        .tab-label {
            padding: 12px 24px;
            font-weight: bold;
        }

        .tabs input[type="radio"]:checked + label {
            border-bottom: 3px solid #333;
        }

        .tab-content {
            display: none;
            width: 100%;
            padding: 20px 0;
            order: 1;
            text-align: left;
        }

        #tab-live:checked ~ .live-panel {
            display: block;
        }

        #tab-history:checked ~ .history-panel {
            display: block;
        }

        #tab-settings:checked ~ .settings-panel {
            display: block;
        }

        .metrics {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
            gap: 12px;
        }

        .metric {
            border: 1px solid #ddd;
            border-radius: 8px;
            padding: 12px;
            text-align: center;
        }

        .metric .value {
            font-size: 1.5em;
            font-weight: bold;
        }

        .metric .name {
            color: #666;
            font-size: 0.85em;
        }

        .ago {
            text-align: center;
            color: #666;
            margin-bottom: 12px;
        }

        .error {
            color: #b00020;
            text-align: center;
        }

        .chart-title {
            text-align: center;
            font-weight: bold;
            margin: 20px 0 8px;
        }

        .chart {
            display: flex;
            justify-content: center;
        }

        .u-select {
            background: rgba(255, 255, 255, 0.15);
        }

        .u-legend {
            color: #ccc;
        }
        `];

    static properties = {
        live: { type: Object, state: true },
        liveError: { type: String, state: true },
        now: { type: Date, state: true },
        history: { type: String, state: true },
        historyError: { type: String, state: true },
        settings: { type: Object, state: true },
        settingsStatus: { type: String, state: true },
        autoRefresh: { type: Boolean, state: true }
    };

    static metrics = [
        { key: "temperatureC", label: "Temperature", unit: "\u00B0C", digits: 1 },
        { key: "pressurePa", label: "Pressure", unit: "Pa", digits: 0 },
        { key: "humidityPercent", label: "Humidity", unit: "%", digits: 1 },
        { key: "gasResistanceOhm", label: "Gas resistance", unit: "\u03A9", digits: 0 },
        { key: "iaqPercent", label: "IAQ", unit: "%", digits: 0 },
        { key: "eco2Ppm", label: "eCO2", unit: "ppm", digits: 0 }
    ];

    static timeAxisStamps = (() => {
        const hm = "{HH}:{mm}";
        const md = "{DD}-{MM}";
        const mdyy = "\n{DD}-{MM}-{YYYY}";
        return [
            [31536000, "{YYYY}", null, null, null, null, null, null, 1],
            [2419200, "{MMM}", "\n{YYYY}", null, null, null, null, null, 1],
            [86400, md, "\n{YYYY}", null, null, null, null, null, 1],
            [3600, hm, mdyy, null, "\n" + md, null, null, null, 1],
            [60, hm, mdyy, null, "\n" + md, null, null, null, 1],
            [1, ":{ss}", mdyy + " " + hm, null, "\n" + md + " " + hm, null, "\n" + hm, null, 1],
            [0.001, ":{ss}.{fff}", mdyy + " " + hm, null, "\n" + md + " " + hm, null, "\n" + hm, null, 1]
        ];
    })();

    static readingColor = "#ff6b6b";
    static snapshotColors = ["#4dabf7", "#69db7c", "#ffd43b", "#da77f2", "#ffa94d", "#3bc9db"];

    constructor() {
        super();
        this.live = null;
        this.liveError = null;
        this.now = Date.now();
        this.history = null;
        this.historyError = null;
        this.plots = [];
        this.settings = {};
        this.settingsStatus = "Initializing...";
        this.autoRefresh = true;
    }

    connectedCallback() {
        super.connectedCallback();
        this.tick = setInterval(() => this.now = Date.now(), 1000);
        this.liveTimer = setInterval(() => {
                    if (this.autoRefresh) {
                        this.refreshLive();
                    }
                }, 10000);
    }

    disconnectedCallback() {
        clearInterval(this.tick);
        clearInterval(this.liveTimer);
        this.destroyPlots();
        super.disconnectedCallback();
    }

    formatAgo(date) {
        const seconds = Math.max(0, Math.floor((this.now - new Date(date).getTime()) / 1000));
        if (seconds < 60) return `${seconds} second${seconds === 1 ? "" : "s"} ago`;
        const minutes = Math.floor(seconds / 60);
        if (minutes < 60) return `${minutes} minute${minutes === 1 ? "" : "s"} ago`;
        const hours = Math.floor(minutes / 60);
        if (hours < 24) return `${hours} hour${hours === 1 ? "" : "s"} ago`;
        const days = Math.floor(hours / 24);
        return `${days} day${days === 1 ? "" : "s"} ago`;
    }

    renderLive() {
        if (this.liveError) {
            return html`<div class="error">${this.liveError}</div>`;
        }
        if (!this.live) {
            return html`<div class="ago">Loading...</div>`;
        }
        return html`
          <div class="ago">Recorded ${this.formatAgo(this.live.timestamp)}</div>
          <div class="metrics">
            ${KitronikController.metrics.map(m => html`
              <div class="metric">
                <div class="value">${this.live.measurement[m.key].toFixed(m.digits)} ${m.unit}</div>
                <div class="name">${m.label}</div>
              </div>
            `)}
          </div>
        `;
    }

    renderHistory() {
        return html`
          <link rel="stylesheet" href="./lib/uPlot.min.css">
          ${this.historyError
                    ? html`<div class="error">${this.historyError}</div>`
                    : !this.history
                        ? html`<div class="ago">Loading...</div>`
                        : html`<div class="ago">${this.history.readings?.length ?? 0} readings, ${this.history.snapshots?.length ?? 0} snapshots</div>`}
          ${KitronikController.metrics.map(m => html`
            <div class="chart-title">${m.label} (${m.unit})</div>
            <div class="chart" data-key=${m.key}></div>
          `)}
        `;
    }

    renderSettings() {
        return html`
          <div class="input-group checkbox-group">
            <input type="checkbox" id="chkEnableIngest"
                   ?checked=${this.settings.enableIngest}
                   @change=${e => this.settings = { ...this.settings, enableIngest: e.target.checked }}>
            <label for="chkEnableIngest">Enable Ingest</label>
          </div>
          <div class="input-group">
            <label for="maxReadings">Maximum readings:</label>
            <input type="number" id="maxReadings" min="2" step="1"
                   .value=${this.settings.maxReadings}
                   @change=${e => this.settings = { ...this.settings, maxReadings: Number(e.target.value) }}>
          </div>
          <div class="input-group">
            <label for="maxDaysSnapshots">Maximum days of snapshots:</label>
            <input type="number" id="maxDaysSnapshots" min="2" step="1"
                   .value=${this.settings.maxDaysSnapshots}
                   @change=${e => this.settings = { ...this.settings, maxDaysSnapshots: Number(e.target.value) }}>
          </div>
        `;
    }

    render() {
        return html`
          <div class="status-bar">
            <p class="status-msg">${this.settingsStatus}</p>
            <button-icon name="save_24dp" text="Save" @button-click=${this.updateSettings}></button-icon>
          </div>
          <div class="input-group checkbox-group auto-refresh">
            <input type="checkbox" id="chkAutoRefresh"
                   .checked=${this.autoRefresh}
                   @change=${this.onAutoRefreshChange}>
            <label for="chkAutoRefresh">Auto refresh</label>
          </div>

          <div class="tabs">
            <input type="radio" name="kitronik-tab-group" id="tab-live" checked>
            <label for="tab-live" class="tab-label">Live</label>
            <input type="radio" name="kitronik-tab-group" id="tab-history" @change=${this.onHistoryTabSelected}>
            <label for="tab-history" class="tab-label">History</label>
            <input type="radio" name="kitronik-tab-group" id="tab-settings">
            <label for="tab-settings" class="tab-label">Settings</label>

            <div class="tab-content live-panel">${this.renderLive()}</div>
            <div class="tab-content history-panel">${this.renderHistory()}</div>
            <div class="tab-content settings-panel">${this.renderSettings()}</div>
          </div>
        `;
    }

    updated(changed) {
        if (changed.has("history")) {
            this.drawCharts();
        }
    }

    destroyPlots() {
        this.plots.forEach(p => p.destroy());
        this.plots = [];
    }

    drawCharts() {
        this.destroyPlots();
        const readings = this.history?.readings ?? [];
        const snapshots = this.history?.snapshots ?? [];
        if (!readings.length && !snapshots.length) {
            return;
        }

        const readingPoints = readings.map(r => ({ x: new Date(r.timestamp).getTime() / 1000, m: r.measurement }));
        const slots = new Map();
        for (const s of snapshots) {
            const x = new Date(`${s.date}T${s.time}`).getTime() / 1000;
            if (!slots.has(s.index)) {
                slots.set(s.index, { time: s.time, points: [] });
            }
            slots.get(s.index).points.push({ x, m: s.measurement });
        }
        const slotList = [...slots.entries()].sort((a, b) => a[0] - b[0]).map(([, slot]) => slot);

        const xs = [...new Set([...readingPoints, ...slotList.flatMap(s => s.points)].map(p => p.x))].sort((a, b) => a - b);
        const xIndex = new Map(xs.map((x, i) => [x, i]));

        const text = "#ccc";
        const grid = { stroke: "rgba(255, 255, 255, 0.12)", width: 1 };
        const ticks = { stroke: "rgba(255, 255, 255, 0.3)", width: 1 };

        const buildColumn = (points, key) => {
            const column = new Array(xs.length).fill(null);
            for (const p of points) {
                column[xIndex.get(p.x)] = p.m[key];
            }
            return column;
        };

        for (const metric of KitronikController.metrics) {
            const el = this.renderRoot.querySelector(`.chart[data-key="${metric.key}"]`);
            if (!el) {
                continue;
            }

            const data = [xs, buildColumn(readingPoints, metric.key), ...slotList.map(s => buildColumn(s.points, metric.key))];
            const series = [
                {
                    value: "{DD}-{MM}-{YYYY} {HH}:{mm}"
                },
                {
                    label: "Readings", stroke: KitronikController.readingColor, width: 2, spanGaps: true
                },
                ...slotList.map((s, i) => ({
                    label: `Snapshots ${s.time.slice(0, 5)}`,
                    stroke: KitronikController.snapshotColors[i % KitronikController.snapshotColors.length],
                    width: 2,
                    show: false,
                    spanGaps: true,
                    points: {
                        show: true
                    }
                }))
            ];

            this.plots.push(new uPlot({
                width: 760,
                height: 300,
                scales: {
                    x: {
                        time: true
                    }
                },
                series,
                axes: [
                    {
                        stroke: text,
                        grid,
                        ticks,
                        values: KitronikController.timeAxisStamps
                    },
                    {
                        stroke: text,
                        grid,
                        ticks,
                        label: metric.unit,
                        labelFont: "12px sans-serif"
                    }
                ],
                cursor: {
                    drag: {
                        x: true,
                        y: false
                    },
                    points: {
                        fill: "#fff",
                        stroke: "#fff"
                    }
                }
            }, data, el));
        }
    }
    firstUpdated() {
        this.init();
    }

    async init() {
        await Promise.all([this.refreshLive(), this.refreshSettings()]);
    }

    async refreshLive() {
        try {
            const response = await Helpers.sendPushRequest("GetKitronikLive", {});
            if (response?.error || response?.code) {
                this.liveError = response.error ?? "Error fetching live data";
                return;
            }
            this.liveError = null;
            this.live = response;
        } catch (e) {
            this.liveError = "Error fetching live data";
            console.error(e);
        }
    }

    onAutoRefreshChange(e) {
        this.autoRefresh = e.target.checked;
        if (this.autoRefresh) {
            this.refreshLive();
        }
    }

    onHistoryTabSelected() {
        this.autoRefresh = false;
        this.refreshHistory();
    }

    async refreshHistory() {
        try {
            const response = await Helpers.sendPushRequest("GetKitronikHistory", {});
            if (response?.error || response?.code) {
                this.historyError = response.error ?? "Error fetching history";
                return;
            }
            this.historyError = null;
            this.history = response;
        } catch (e) {
            this.historyError = "Error fetching history";
            console.error(e);
        }
    }

    async refreshSettings() {
        try {
            const response = await Helpers.sendPushRequest("GetKitronikSettings", {});
            if (response?.code || response?.error) {
                this.settingsStatus = response.error ?? "Error fetching settings";
                return;
            }
            this.settings = response;
            this.settingsStatus = "Ready";
        } catch (e) {
            this.settingsStatus = "Connection error";
            console.error(e);
        }
    }

    async updateSettings() {
        this.settingsStatus = "Saving settings...";
        try {
            const response = await Helpers.sendPushRequest("UpdateKitronikSettings", { ...this.settings });
            if (response?.code || response?.error) {
                this.settingsStatus = `Error saving: ${response.error}`;
            } else {
                this.settingsStatus = "Settings saved successfully.";
            }
        } catch (e) {
            this.settingsStatus = "Error saving settings.";
            console.error(e);
        }
    }
}

customElements.define("kitronik-controller", KitronikController);