import { LitElement, html, css } from '../../../lib/lit-core.min.js';

class FullDate extends LitElement {

    static styles = css`
        :host {
            display: block;
        }

        .container {
            display: flex;
            flex-direction: column;
            gap: var(--row-gap, 16px);
            padding: var(--container-padding, 24px);
        }

        .row {
            display: flex;
            align-items: center;
            gap: var(--item-gap, 16px);
        }

        .label {
            font-size: var(--date-font-size, 32px);
            font-family: var(--date-font-family, system-ui);
            color: var(--date-color, #fff);
            min-width: var(--label-min-width, 280px);
            white-space: nowrap;
        }

        .progress-bar {
            flex: 1;
            height: var(--progress-height, 20px);
            background: var(--progress-bg, rgba(255, 255, 255, 0.2));
            border-radius: var(--progress-border-radius, 10px);
            overflow: hidden;
        }

        .progress-fill {
            height: 100%;
            background: var(--progress-color, var(--date-color, #fff));
            border-radius: var(--progress-border-radius, 10px);
        }

        .percentage {
            font-size: var(--date-font-size, 32px);
            font-family: var(--date-font-family, system-ui);
            color: var(--date-color, #fff);
            min-width: var(--percentage-min-width, 80px);
            text-align: right;
        }
    `;

    static properties = {
        date: { type: Object },
        isoWeekNumber: { type: Number, state: true },
        dayOfYear: { type: Number, state: true },
        daysInMonth: { type: Number, state: true },
        daysInYear: { type: Number, state: true },
        weekProgress: { type: Number, state: true },
        monthProgress: { type: Number, state: true },
        yearProgress: { type: Number, state: true }
    };

    constructor() {
        super();

        this.date = new Date();

        const date = this.date;

        const d = new Date(Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()));
        d.setUTCDate(d.getUTCDate() + 4 - (d.getUTCDay() || 7));
        const yearStart = new Date(Date.UTC(d.getUTCFullYear(), 0, 1));
        this.isoWeekNumber = Math.ceil((((d - yearStart) / 86400000) + 1) / 7);

        const start = new Date(date.getFullYear(), 0, 0);
        this.dayOfYear = Math.floor((date - start) / 86400000);

        this.daysInMonth = new Date(date.getFullYear(), date.getMonth() + 1, 0).getDate();

        const year = date.getFullYear();
        this.daysInYear = ((year % 4 === 0 && year % 100 !== 0) || year % 400 === 0) ? 366 : 365;

        const isoDayOfWeek = date.getDay() === 0 ? 7 : date.getDay();
        this.weekProgress = Math.floor((isoDayOfWeek / 7) * 100);

        this.monthProgress = Math.floor((date.getDate() / this.daysInMonth) * 100);

        this.yearProgress = Math.floor((this.dayOfYear / this.daysInYear) * 100);
    }

    render() {
        const monthNames = ['januari', 'februari', 'maart', 'april', 'mei', 'juni',
                           'juli', 'augustus', 'september', 'oktober', 'november', 'december'];

        return html`
            <div class="container">
                ${this.renderRow(`WEEK ${this.isoWeekNumber}`, this.weekProgress)}
                ${this.renderRow(monthNames[this.date.getMonth()].toUpperCase(), this.monthProgress)}
                ${this.renderRow(String(this.date.getFullYear()), this.yearProgress)}
            </div>
        `;
    }

    renderRow(label, percentage) {
        return html`
            <div class="row">
                <span class="label">${label}</span>
                <div class="progress-bar">
                    <div class="progress-fill" style="width: ${percentage}%"></div>
                </div>
                <span class="percentage">${percentage}%</span>
            </div>
        `;
    }
}

customElements.define('full-date', FullDate);