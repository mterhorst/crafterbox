import { html, LitElement, css } from './lib/lit-core.min.js';

export class CoreIcon extends LitElement {
    static properties = {
        name: { type: String }
    };

    static styles = css`
            :host {
              display: inline-block;
              width: 24px;
              height: 24px;
            }
            .icon {
              width: 100%;
              height: 100%;
              background-color: currentColor;
              -webkit-mask-size: contain;
              mask-size: contain;
              -webkit-mask-repeat: no-repeat;
              mask-repeat: no-repeat;
              -webkit-mask-position: center;
              mask-position: center;
            }
`;

    render() {
        return html`
            <div class="icon" style="mask-image: url('./assets/icons/${this.name}.svg'); -webkit-mask-image: url('./assets/icons/${this.name}.svg');"></div>
`;
    }
}

customElements.define('core-icon', CoreIcon);