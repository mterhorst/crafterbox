import { LitElement, html, css } from './lib/lit-core.min.js';

const BUILD_DATE = 'dev build';
const BUILD_ENV = 'LOCAL';

class BuildInfo extends LitElement {
    static styles = css`
        :host {
            display: inline-block;
            font-size: 0.7rem;
            color: #888;
            white-space: nowrap;
        }
    `;

    render() {
        return html`
            <span title="Build date">Build: ${BUILD_DATE} · Environment: ${BUILD_ENV}</span>
        `;
    }
}

customElements.define('build-info', BuildInfo);
