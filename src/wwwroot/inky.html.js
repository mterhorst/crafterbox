import { LitElement, html, css } from './lib/lit-core.min.js';
import Helpers from "./helpers.js";
import './core-icon.js';
import './button-icon.js';
import { formStyles } from './shared-styles.js';

class InkyController extends Helpers.Mixin(LitElement) {
    static styles = [formStyles, css`
        :host {
            display: block;
            text-align: center;
            font-family: sans-serif;
            max-width: 800px;
            margin: 0 auto;
        }

        /* EEPROM Info Styles */

        .eeprom-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
            gap: 10px;
        }
        .eeprom-item {
            font-size: 14px;
        }
        .eeprom-item strong {
            display: block;
            color: #555;
            font-size: 12px;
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
            border-bottom: 3px solid #333; /* Changed to dark for visibility */
        }

        .tab-content {
            display: none;
            width: 100%;
            padding: 20px 0;
            order: 1; 
            text-align: left; /* Align form content */
        }

        #tab-images:checked ~ .image-list {
            display: flex;
        }

        #tab-timer:checked ~ .timer-panel {
            display: block;
        }

        #tab-scene:checked ~ .scene-panel {
            display: block;
        }

        #tab-info:checked ~ .info-panel {
            display: block;
        }

        /* Image List Styles */
        .image-list {
            flex-wrap: wrap;
            gap: 16px;
            justify-content: center;
        }
        .image-item {
            border: 1px solid #ccc;
            padding: 8px;
            border-radius: 8px;
            width: 150px;
            display: flex;
            flex-direction: column;
            align-items: center;
            cursor: pointer;
            transition: transform 0.1s ease, box-shadow 0.1s ease;
            position: relative;
        }
        .image-item:hover {
            transform: scale(1.03);
        }
        .image-item.selected {
            border: 2px solid #4caf50;
            box-shadow: 0 0 0 2px rgba(76,175,80,0.3);
        }
        .image-item img {
            width: 100%;
            height: 100px;
            object-fit: cover;
            border-radius: 4px;
            margin-bottom: 8px;
            background-color: #eee;
        }
        .image-item span {
            font-size: 12px;
            word-break: break-all;
            margin-bottom: 5px;
        }
        
        /* Dropdown/Menu Styles (Same as before) */
        .image-item .action-menu {
            position: absolute;
            bottom: 4px;
            right: 4px;
            z-index: 2;
            display: flex;
            flex-direction: column;
            align-items: flex-end;
        }
        .image-item .menu-btn {
            background: transparent;
            border: none;
            border-radius: 50%;
            display: flex;
            cursor: pointer;
            padding: 0;
            transition: background 0.15s;
        }
        .image-item .menu-btn:hover {
            background: rgba(0,0,0,0.1);
        }
        .image-item .dropdown {
            position: absolute;
            bottom: 30px;
            right: 0;
            background: #282828;
            border-radius: 4px;
            min-width: 90px;
            padding: 4px 0;
            display: none;
            z-index: 10;
        }
        .image-item .dropdown.open {
            display: block;
        }
        .image-item .dropdown button {
            background: none;
            border: none;
            width: 100%;
            text-align: left;
            padding: 8px 16px;
            font-size: 14px;
            cursor: pointer;
            color: #fff;
        }
        .image-item .dropdown button:hover {
            background: #303030;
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

        /* Helper for empty states */
        .empty-state {
            color: #888;
            font-style: italic;
            text-align: center;
            width: 100%;
        }
    `];

    static properties = {
        status: { type: String },
        showSetImage: { type: Boolean },
        images: { type: Array },
        settings: { type: Object },
        eepromData: { type: Object },
        imageLocation: { type: String },
        presets: { type: Array },
        selectedImage: { type: Object },
        previewImage: { type: String }
    };

    constructor() {
        super();
        this.status = "Initializing...";
        this.showSetImage = true;
        this.images = [];
        this.settings = {};
        this.eepromData = null;
        this.imageLocation = "";
        this.presets = [];
        this.selectedImage = null;
        this.openMenuIndex = -1;
        this.previewImage = null;
    }

    render() {
        return html`
            <div class="status-bar">
                <p class="status-msg">${this.status}</p>
                <button-icon name="save_24dp" text="Save" @button-click=${this.updateSettings}></button-icon>
            </div>

            ${this.settings.eepromError ? html`
                <div class="error-banner">
                    <strong>Hardware Error:</strong> ${this.settings.eepromError}
                </div>
            ` : ''}

            ${this.showSetImage ? html`
                <div class="controls">
                    <div class="input-group">
                        <label>Image Location Path:</label>
                        <input 
                            id="imgLoc" 
                            type="text" 
                            .value="${this.imageLocation}"
                            @input=${e => this.imageLocation = e.target.value}
                        />
                    </div>

                    <div class="input-group">
                        <label>Profile:</label>
                        <div style="display: flex; gap: 8px; align-items: center; width: 100%;">
                            <select style="flex-grow:1;" .value=${this.settings.activePreset} @change=${e => this.settings.activePreset = e.target.value}>
                                ${this.presets.map(x => html`<option value="${x.name}" ?selected=${x.name === this.settings.activePreset}>${x.name}</option>`)}
                            </select>
                            <button-icon name="add_24dp" title="Create new profile" @button-click=${this.addPreset}></button-icon>
                            <button-icon name="delete_24dp" title="Delete profile" @button-click=${this.deletePreset} ?disabled=${this.presets.length <= 1}></button-icon>
                        </div>
                    </div>

                    <div class="input-group">
                        <label>Upload New Image:</label>
                        <div style="display: flex; gap: 8px; width: 100%;">
                            <input id="fileInput" type="file" accept="image/*" @change=${this.onFileChange} style="flex-grow:1;" />
                            <button-icon name="list_alt_add_24dp" text="Add" @button-click=${this.addImageToList} ?disabled=${!this.selectedImage}></button-icon>
                        </div>
                    </div>
                </div>
            ` : null}

            <div class="tabs">
                
                <input type="radio" name="tab-group" id="tab-images" checked>
                <label for="tab-images" class="tab-label">Images</label>

                <input type="radio" name="tab-group" id="tab-timer">
                <label for="tab-timer" class="tab-label">Timer</label>

                <input type="radio" name="tab-group" id="tab-scene">
                <label for="tab-scene" class="tab-label">Scene</label>

                <input type="radio" name="tab-group" id="tab-info">
                <label for="tab-info" class="tab-label">Info</label>

                <div class="tab-content image-list">
                    ${this.images.length === 0 ? html`<div class="empty-state">No images uploaded yet.</div>` : ''}
                    ${this.images.map((img, idx) => html`
                        <div class="image-item ${this.isImageSelected(img.name) ? 'selected' : ''}"
                             @click=${() => this.toggleImageSelection(img.name)}>
                            <div class="action-menu">
                                <button class="menu-btn" title="More actions" @click=${e => this.toggleMenu(e, idx)}>
                                    <core-icon name="more_vert_24dp"></core-icon>
                                </button>
                                <div class="dropdown${this.openMenuIndex === idx ? ' open' : ''}">
                                    <button @click=${e => this.onDeleteImage(idx, e)}>Delete</button>
                                </div>
                            </div>
                            <img src="${img.dataUri}" />
                            <span>${img.name}</span>
                            ${img.resolution ? html`<span><small>${img.resolution.width} × ${img.resolution.height}</small></span>` : ''}
                        </div>
                    `)}
                </div>

                <div class="tab-content timer-panel">
                    ${!this.currentPreset?.imageRotation ? html`<div class="empty-state">No profile selected</div>` : html`
                        
                        <div class="input-group checkbox-group">
                            <input 
                                type="checkbox" 
                                id="chkEnabled" 
                                ?checked=${this.currentPreset.imageRotation.enabled}
                                @change=${e => this.currentPreset.imageRotation.enabled = e.target.checked}>
                            <label for="chkEnabled">Enable Image Rotation</label>
                        </div>

                        <div class="input-group">
                            <label>Start Time:</label>
                            <input 
                                type="time" 
                                .value=${this.currentPreset.imageRotation.startTime}
                                @change=${e => this.currentPreset.imageRotation.startTime = e.target.value}>
                        </div>

                        <div class="input-group">
                            <label>Interval:</label>
                            <select
                                .value=${this.currentPreset.imageRotation.rotationInterval}
                                @change=${e => this.currentPreset.imageRotation.rotationInterval = e.target.value}>
                                <option value="00:01:00">1 min</option>
                                <option value="00:10:00">10 min</option>
                                <option value="00:30:00">30 min</option>
                                <option value="01:00:00">1 hour</option>
                                <option value="06:00:00">6 hour</option>
                                <option value="24:00:00">1 day</option>
                            </select>
                        </div>

                        <div class="input-group checkbox-group">
                            <input 
                                type="checkbox" 
                                id="chkRandom" 
                                ?checked=${this.currentPreset.imageRotation.isRotationRandom}
                                @change=${e => this.currentPreset.imageRotation.isRotationRandom = e.target.checked}>
                            <label for="chkRandom">Randomize Order</label>
                        </div>
                    `}
                </div>

                <div class="tab-content scene-panel">
                    ${!this.currentPreset?.scene ? html`<div class="empty-state">No profile selected</div>` : html`

                        <div class="input-group checkbox-group">
                            <input 
                                type="checkbox" 
                                id="chkSceneEnabled" 
                                ?checked=${this.currentPreset.scene.enabled}
                                @change=${e => this.currentPreset.scene.enabled = e.target.checked}>
                            <label for="chkSceneEnabled">Enable Scene</label>
                        </div>

                        <div class="input-group">
                            <label>Scene:</label>
                            <div style="display: flex; gap: 8px; align-items: center; width: 100%;">
                                <select style="flex-grow:1;"
                                    .value=${this.currentPreset.scene.sceneName}
                                    @change=${e => this.currentPreset.scene.sceneName = e.target.value}>
                                    <option value="basic.html">basic.html</option>
                                </select>
                                <button-icon name="preview_24dp" title="Preview scene" @button-click=${this.previewScene}></button-icon>
                            </div>
                        </div>

                        ${this.previewImage ? html`
                            <div style="text-align: center; margin-bottom: 15px;">
                                <img src="${this.previewImage}" style="max-width: 100%; border-radius: 4px; border: 1px solid #ccc;" />
                            </div>
                        ` : ''}

                        <div class="input-group">
                            <label>Start Time:</label>
                            <input 
                                type="time" 
                                .value=${this.currentPreset.scene.startTime}
                                @change=${e => this.currentPreset.scene.startTime = e.target.value}>
                        </div>

                        <div class="input-group">
                            <label>Duration:</label>
                            <select
                                .value=${this.currentPreset.scene.duration}
                                @change=${e => this.currentPreset.scene.duration = e.target.value}>
                                <option value="00:30:00">30 min</option>
                                <option value="01:00:00">1 hour</option>
                                <option value="03:00:00">3 hours</option>
                                <option value="06:00:00">6 hours</option>
                                <option value="12:00:00">12 hours</option>
                                <option value="24:00:00">1 day</option>
                            </select>
                        </div>
                    `}
                </div>

                ${this.settings.eeprom ? html`
                <div class="tab-content info-panel">
                    <div class="eeprom-container">
                    <div class="eeprom-grid">
                        <div class="eeprom-item"><strong>Variant</strong> ${this.settings.eeprom.variantName}</div>
                        <div class="eeprom-item"><strong>Dimensions</strong> ${this.settings.eeprom.width} x ${this.settings.eeprom.height}</div>
                        <div class="eeprom-item"><strong>Color</strong> ${this.settings.eeprom.color}</div>
                        <div class="eeprom-item"><strong>Color Index</strong> ${this.settings.eeprom.colorIndex}</div>
                        <div class="eeprom-item"><strong>PCB Variant</strong> ${this.settings.eeprom.pcbVariant}</div>
                        <div class="eeprom-item"><strong>Write Time</strong> ${new Date(this.settings.eeprom.eepromWriteTime).toLocaleDateString()}</div>
                    </div>
                </div>
                </div>
                ` : null}
            </div>
        `;
    }

    get currentPreset() {
        return this.presets.find(p => p.name === this.settings.activePreset);
    }

    isImageSelected(name) {
        return this.currentPreset?.images?.includes(name);
    }

    toggleImageSelection(name) {
        const preset = this.currentPreset;
        if (!preset) {
            this.status = "Please create or select a profile first.";
            return;
        }

        const exists = preset.images.includes(name);

        const updatedPreset = {
            ...preset,
            images: exists ? preset.images.filter(n => n !== name) : [...preset.images, name]
        };

        this.presets = this.presets.map(p =>
            p.name === preset.name ? updatedPreset : p
        );

        this.status = exists
            ? `Removed ${name} from ${preset.name}`
            : `Added ${name} to ${preset.name}`;
    }

    // --- Menu Handling ---

    toggleMenu(e, idx) {
        e.stopPropagation();
        // If clicking the already open menu, close it. Otherwise open the new one.
        this.openMenuIndex = this.openMenuIndex === idx ? -1 : idx;
        this.requestUpdate();
    }

    isMenuOpen(idx) {
        return this.openMenuIndex === idx;
    }

    // Close menu when clicking elsewhere
    connectedCallback() {
        super.connectedCallback();
        this.boundClickListener = () => {
            if (this.openMenuIndex !== -1) {
                this.openMenuIndex = -1;
                this.requestUpdate();
            }
        };
        window.addEventListener('click', this.boundClickListener);
    }

    disconnectedCallback() {
        super.disconnectedCallback();
        window.removeEventListener('click', this.boundClickListener);
    }

    // --- CRUD Operations ---

    addPreset() {
        const name = prompt("Enter name for new profile:");
        if (!name) return;

        if (this.presets.some(p => p.name === name)) {
            alert("Name already exists!");
            return;
        }

        this.presets = [...this.presets, {
            name: name,
            images: [],
            scene: {
                enabled: false,
                sceneName: "basic.html",
                startTime: "00:00",
                duration: "03:00:00"
            },
            imageRotation: {
                enabled: false,
                startTime: "00:00",
                rotationInterval: "00:01:00",
                isRotationRandom: false
            }
        }];
        this.settings.activePreset = name;
        this.status = `Created profile: ${name}`;
    }

    deletePreset() {
        if (this.presets.length <= 1) return;

        if (!confirm(`Are you sure you want to delete '${this.settings.activePreset}'?`))
            return;

        const index = this.presets.findIndex(p => p.name === this.settings.activePreset);
        this.presets = this.presets.filter(p => p.name !== this.settings.activePreset);

        // Select the previous one, or the first one
        const newIndex = index > 0 ? index - 1 : 0;
        this.settings.activePreset = this.presets[newIndex].name;
        this.status = "Profile deleted.";
    }

    async previewScene() {
        const sceneName = this.currentPreset?.scene?.sceneName;
        if (!sceneName) return;

        this.previewImage = null;
        this.status = "Generating preview...";

        try {
            const response = await Helpers.sendPushRequest("PreviewScene", { sceneName });

            if (response && response.error) {
                this.status = "Preview error: " + response.error;
            } else {
                this.previewImage = response.dataUri;
                this.status = "Preview ready.";
            }
        } catch (e) {
            this.status = "Error generating preview.";
            console.error(e);
        }
    }

    firstUpdated() {
        this.init();
    }

    async onFileChange(e) {
        const file = e.target.files && e.target.files[0];
        this.selectedImage = file || null;
        this.requestUpdate();
    }

    async addImageToList() {
        if (!this.selectedImage) return;

        this.status = "Processing image...";

        try {
            const imageDataUrl = await new Promise((resolve, reject) => {
                const reader = new FileReader();
                reader.onload = () => resolve(reader.result);
                reader.onerror = (error) => reject(error);
                reader.readAsDataURL(this.selectedImage);
            });

            const [header, base64Data] = imageDataUrl.split(',');
            const mimeType = header.split(':')[1].split(';')[0];
            
            this.images = [
                ...this.images,
                {
                    name: this.selectedImage.name,
                    mimeType: mimeType,
                    dataUri: imageDataUrl
                }
            ];

            this.status = `Added ${this.selectedImage.name} to list.`;

            this.selectedImage = null;
            const input = this.renderRoot.querySelector('#fileInput');
            if (input) input.value = '';

        } catch (error) {
            this.status = "Error processing image";
            console.error(error);
        }
    }

    async updateSettings() {
        this.status = "Saving settings...";
        try {
            
            let response = await Helpers.sendPushRequest("UpdateInkySettings", {
                imageLocation: this.imageLocation,
                activeImage: this.settings.activeImage,
                activePreset: this.settings.activePreset,
                images: this.images,
                presets: this.presets,
                azMaps: this.settings.azMaps
                
            });

            if (response && response.error) {
                this.status = "Error saving: " + response.error;
            } else {
                this.status = "Settings saved successfully.";
            }
        } catch (e) {
            this.status = "Error saving settings.";
            console.error(e);
        }
    }

    removeImage(indexToRemove) {
        const imgName = this.images[indexToRemove].name;

        this.images = this.images.filter((_, index) => index !== indexToRemove);

        this.presets = this.presets.map(preset => ({
            ...preset,
            images: preset.images.filter(name => name !== imgName)
        }));

        this.requestUpdate();
    }

    onDeleteImage(idx, e) {
        e.stopPropagation();
        if (confirm("Delete this image permanently?")) {
            this.removeImage(idx);
        }
    }

    async init() {
        try {
            let response = await Helpers.sendPushRequest("GetInkySettings", {});

            if (response.code || response.error) {
                this.status = response.error || "Error fetching settings";
                return;
            }

            this.settings = response;
            this.eepromData = response.eeprom;
            this.imageLocation = response.imageLocation;

            if (response.presets && response.presets.length) {
                this.presets = response.presets;
            }

            this.images = response.images || [];

            this.status = "Ready";
            this.showSetImage = true;
        } catch (e) {
            this.status = "Connection error";
            console.error(e);
        }
    }
}

customElements.define('inky-controller', InkyController);