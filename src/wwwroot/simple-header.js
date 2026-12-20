import { LitElement, html, css } from './lib/lit-core.min.js';
import './core-icon.js';
import './build-info.js';
import './register_subscription.js';

class SimpleHeader extends LitElement {
    static styles = css`
        header {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            padding: 0.75rem 1rem;
            border-bottom: 1px solid #fff;
            background: #191a1b;
        }

        .header-item {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 0.5rem 1rem;
            cursor: pointer;
            transition: background 0.3s, color 0.3s;
            text-decoration: none;
            color: inherit;
            gap: 0.5rem;
            flex: 1 1 auto;
            white-space: nowrap;
        }

        .header-item:hover {
            background: #242526;
            color: #fff;
        }

        .status-row {
            display: flex;
            align-items: center;
            flex: 1 0 100%;
            box-sizing: border-box;
            min-width: 0;
        }

        build-info, register-subscription {
            box-sizing: border-box;
            display: flex;
            min-width: 0;
        }

        build-info {
            flex: 0 0 auto;
            justify-content: flex-end;
        }

        register-subscription {
            flex: 1 1 auto;
            justify-content: flex-start;
        }

        @media (max-width: 480px) {
            .header-item {
                flex: 0 0 50%;
                box-sizing: border-box;
                justify-content: center;
            }
        }
  `;

    render() {
        return html`
            <header>
                <div class="status-row">
                    <register-subscription></register-subscription>
                    <build-info></build-info>
                </div>
                <a class="header-item" href="/"><core-icon name="home_24dp"></core-icon> Home</a>
                <a class="header-item" href="/kitronik.html"><core-icon name="aq_indoor_24dp"></core-icon> Kitronik</a>
                <a class="header-item" href="/watch3.html"><core-icon name="camera_indoor_24dp"></core-icon> Watch3</a>
                <a class="header-item" href="/inky.html"><core-icon name="photo_prints_24dp"></core-icon> Inky</a>
                <a class="header-item" href="/plasma.html"><core-icon name="lightstrip_24dp"></core-icon> Plasma</a>
            </header>
    `;
    }
}

customElements.define('simple-header', SimpleHeader);