import { html, LitElement, css } from './lib/lit-core.min.js';

export class ButtonIcon extends LitElement {
    static properties = {
        name: { type: String },
        text: { type: String },
        disabled: { type: Boolean, reflect: true }
    };

    static styles = css`
        .primary {
            display: inline-flex;
            align-items: center;
        }
        button[disabled] core-icon {
            opacity: 0.5;
        }
`;

    render() {
        return html`
            <button class="primary" @click=${this.handleClick} ?disabled=${this.disabled}>
                <core-icon name="${this.name}"></core-icon>
                <span>${this.text}</span>
            </button>
`;
    }

    handleClick(event) {
        this.dispatchEvent(new CustomEvent('button-click', {
            detail: { name: this.name },
            bubbles: true,
            composed: true
        }));
    }
}

customElements.define('button-icon', ButtonIcon);