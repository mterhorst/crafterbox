export default class Helpers {
    static async sendPushRequest(type, data) {
        const subscription = (await (await navigator.serviceWorker.getRegistration()).pushManager.getSubscription()).toJSON();
        var id = this.createGuid();

        await fetch('/api/push', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                id,
                subscription,
                type,
                data
            })
        });

        const response = await this.waitForServiceWorkerData(id);

        const dataIsBlob = Boolean(response["dataIsBlob"]);
        if (dataIsBlob) {
            const blobData = await fetch(response.resourceUri);
            return (await blobData.json()).data;
        } else {
            return response;
        }
    }

    static waitForServiceWorkerData(id) {
        return new Promise((resolve) => {
            navigator.serviceWorker.addEventListener("message", (event) => {
                if (event.data?.id === id) {
                    resolve(event.data.data);
                }
            });
        });
    }

    static isAzureWebsiteHost(hostname) {
        return hostname.endsWith('.azurewebsites.net');
    }

    static isLoopbackHost(hostname) {
        return ['localhost', '127.0.0.1', '[::1]', '::1'].includes(hostname);
    }

    static isLocalOrPrivateNetworkHost(hostname) {
        if (this.isLoopbackHost(hostname)) {
            return true;
        }

        return /^10\.\d{1,3}\.\d{1,3}\.\d{1,3}$/.test(hostname)
            || /^172\.(1[6-9]|2\d|3[01])\.\d{1,3}\.\d{1,3}$/.test(hostname)
            || /^192\.168\.\d{1,3}\.\d{1,3}$/.test(hostname);
    }

    static createGuid() {
        const buf = new Uint8Array(16);
        crypto.getRandomValues(buf);
        buf[6] = (buf[6] & 0x0f) | 0x40;
        buf[8] = (buf[8] & 0x3f) | 0x80;
        const hex = [...buf].map(b => b.toString(16).padStart(2, "0"));
        return (
            hex.slice(0, 4).join("") + "-" +
            hex.slice(4, 6).join("") + "-" +
            hex.slice(6, 8).join("") + "-" +
            hex.slice(8, 10).join("") + "-" +
            hex.slice(10, 16).join("")
        );
    }

    static Mixin = (SuperClass) => class extends SuperClass {

        static properties = {
            _activeDropdownId: { state: true }
        };

        constructor() {
            super();
            this._activeDropdownId = null;
            // Bind the function once so we can add/remove it cleanly
            this.__boundGlobalClick = this.closeAllMenus.bind(this);
        }

        connectedCallback() {
            super.connectedCallback();
            window.addEventListener('click', this.__boundGlobalClick);
        }

        disconnectedCallback() {
            window.removeEventListener('click', this.__boundGlobalClick);
            super.disconnectedCallback();
        }

        /**
         * Call this from your button @click
         * @param {Event} e - The click event
         * @param {String|Number} id - Unique ID for the menu (e.g. index)
         */
        toggleMenu(e, id) {
            // Stop the click from bubbling up to the window (which would close it)
            if (e) e.stopPropagation();

            if (this._activeDropdownId === id) {
                this._activeDropdownId = null;
            } else {
                this._activeDropdownId = id;
            }
        }

        isMenuOpen(id) {
            return this._activeDropdownId === id;
        }

        closeAllMenus() {
            // Only update if something is actually open (prevents unnecessary re-renders)
            if (this._activeDropdownId !== null) {
                this._activeDropdownId = null;
            }
        }
    }
}