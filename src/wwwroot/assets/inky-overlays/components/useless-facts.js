import { LitElement, html, css } from '../../../lib/lit-core.min.js';

class UselessFacts extends LitElement {

    static styles = css`
        :host {
            display: block;
        }
        .fact-container {
            padding: 1rem;
        }
        .fact-container p {
            margin: 0;
            font-size: var(--fact-font-size, 45px);
            font-family: var(--fact-font-family, sans-serif);
            color: var(--fact-color, #fff);
            text-align: center;
            text-wrap: pretty;
        }
`;

    static properties = {
        factText: { type: String, state: true }
    };

    constructor() {
        super();
        this.factText = '';
    }

    async connectedCallback() {
        super.connectedCallback();
        await this.fetchFact();
    }

    async fetchFact() {
        try {
            const response = await fetch('https://uselessfacts.jsph.pl/api/v2/facts/today');
            const data = await response.json();
            this.factText = data.text;
        } catch (error) {
            console.error('Error fetching useless fact:', error);
            this.factText = 'Failed to load fact';
        }
    }

    render() {
        return html`
            <div class="fact-container">
                <p>${this.factText}</p>
            </div>
        `;
    }
}

customElements.define('useless-facts', UselessFacts);