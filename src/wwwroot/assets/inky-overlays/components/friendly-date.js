import { LitElement, html, css } from '../../../lib/lit-core.min.js';

class FriendlyDate extends LitElement {

    static styles = css`
        .date-text {
            font-size: var(--date-font-size, 16px);
            font-family: var(--date-font-family, system-ui);
            color: var(--date-color, #000);
        }
`;

    static properties = {
        date: { type: Date }
    };

    constructor() {
        super();

        this.date = new Date();
    }

    render() {
        const dayNames = ['zondag', 'maandag', 'dinsdag', 'woensdag', 'donderdag', 'vrijdag', 'zaterdag'];
        const monthNames = ['januari', 'februari', 'maart', 'april', 'mei', 'juni', 
                           'juli', 'augustus', 'september', 'oktober', 'november', 'december'];

        const dayName = dayNames[this.date.getDay()];
        const day = this.date.getDate();
        const monthName = monthNames[this.date.getMonth()];
        const year = this.date.getFullYear();

        const capitalizedDay = dayName.charAt(0).toUpperCase() + dayName.slice(1);

        return html`
            <div class="date-text">${capitalizedDay} ${day} ${monthName} ${year}</div>
        `;
    }
}

customElements.define('friendly-date', FriendlyDate);