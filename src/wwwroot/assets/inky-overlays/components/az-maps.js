import { LitElement, html, css } from '../../../lib/lit-core.min.js';

class AzureMaps extends LitElement {

    static styles = css`
        :host {
            display: block;
            font-family: var(--text-font-family, system-ui);
            padding: 16px;
        }

        .weather-container {
            display: flex;
            flex-direction: column;
            gap: 8px;
        }

        .weather-phrase {
            font-size: var(--phrase-font-size, 16px);
            color: var(--phrase-color, #000);
        }

        .weather-temp {
            font-size: var(--temp-font-size, 20px);
            color: var(--temp-color, #000);
            display: flex;
            align-items: center;
            gap: 4px;
        }

        .weather-icon {
            width: 28px;
            height: 28px;
            fill: var(--weather-icon-color, #000);
        }

        .celsius-icon {
            width: 42px;
            height: 42px;
            fill: var(--celsius-color, #000);
        }

        .precipitation-icon {
            width: 42px;
            height: 42px;
            vertical-align: middle;
            fill: var(--precipitation-color, #000);
        }

        .precipitation-measure {
            padding-left: 2px;
            height: 32px;
            vertical-align: middle;
            fill: var(--precipitation-measure-color, #000);
        }

        .divider {
            border-top: 1px solid #ddd;
            margin: 16px 0;
        }

        .last-year {
            font-size: var(--last-year-font-size, 20px);
            color: var(--last-year-color, #000);
        }
    `;

    static properties = {
        overlayInfo: { type: Object },
        weatherData: { type: Object, state: true },
        historicalWeatherData: { type: Object, state: true }
    };

    constructor() {
        super();
    }

    firstUpdated() {
        if (this.overlayInfo) {
            this.fetchWeather();
        }
    }

    async fetchWeather() {

        if (this.overlayInfo.useDummyData) {
            this.weatherData = {
                dateTime: new Date().toISOString(),
                phrase: 'Bewolkt',
                hasPrecipitation: false,
                precipitationType: null,
                iconCode: 7,
                temperature: {
                    value: 0.5,
                    unit: 'C'
                }
            }

            this.historicalWeatherData = {
                date: new Date(Date.now() - 365 * 24 * 60 * 60 * 1000).toISOString(),
                temperature: {
                    average: {
                        value: -2,
                        unit: 'C'
                    }
                },
                precipitation: {
                    value: 0.0,
                    unit: 'mm'
                },
                snowfall: {
                    value: 1.0,
                    unit: 'cm'
                }
            }

            return;
        }

        await this.fetchCurrentWeather();
        await this.fetchHistoricalWeather();
    }

    async fetchCurrentWeather() {
        const url = `https://atlas.microsoft.com/weather/currentConditions/json?api-version=1.1&query=${this.overlayInfo.azMaps.latitude},${this.overlayInfo.azMaps.longitude}&details=false&language=${this.overlayInfo.azMaps.language}&subscription-key=${this.overlayInfo.azMaps.apiKey}`;

        const response = await fetch(url);

        if (response.ok) {
            const data = await response.json();

            if (data.results && data.results.length > 0) {
                this.weatherData = data.results[0];
            }
        }
    }

    async fetchHistoricalWeather() {
        const oneYearAgo = new Date();
        oneYearAgo.setFullYear(oneYearAgo.getFullYear() - 1);
        const dateStr = oneYearAgo.toISOString().split('T')[0];

        const url = `https://atlas.microsoft.com/weather/historical/actuals/daily/json?api-version=1.1&query=${this.overlayInfo.azMaps.latitude},${this.overlayInfo.azMaps.longitude}&startDate=${dateStr}&endDate=${dateStr}&subscription-key=${this.overlayInfo.azMaps.apiKey}`;

        const response = await fetch(url);

        if (response.ok) {
            const data = await response.json();

            if (data.results && data.results.length > 0) {
                this.historicalWeatherData = data.results[0];
            }
        }
    }

    getMaxPrecipitation(precipitation, snowfall) {
        const precipValue = precipitation?.value || 0;
        const snowfallValue = snowfall?.value || 0;

        if (snowfallValue > precipValue) {
            return { value: snowfallValue, unit: snowfall.unit, type: 'snowflake' };
        }

        return { value: precipValue, unit: precipitation.unit, type: 'raindrop' };
    }

    render() {
        if (!this.weatherData || !this.historicalWeatherData) {
            return;
        }

        console.log("weatherData", this.weatherData)
        console.log("historicalWeatherData", this.historicalWeatherData)

        const maxPrecip = this.getMaxPrecipitation(this.historicalWeatherData.precipitation, this.historicalWeatherData.snowfall);

        return html`
            <div class="weather-container">
                <div class="weather-temp">
                    <svg viewBox="0 0 48 48" class="weather-icon">
                        <use href="../fonts/weather-icons.svg#icon-${this.weatherData.iconCode}"></use>
                    </svg>
                    ${Math.ceil(this.weatherData.temperature.value)}
                    <svg viewBox="0 0 32 32" class="celsius-icon">
                        <use href="../fonts/weather-icons.svg#celsius"></use>
                    </svg>
                </div>
                <div class="weather-phrase">${this.weatherData.phrase}</div>

                <div class="divider"></div>

                <div class="last-year">
                    <div>Vorig Jaar</div>
                    <div>
                        <div>
                            <div>${Math.ceil(this.historicalWeatherData.temperature.average.value)}
                                <svg viewBox="0 0 32 32" class="precipitation-icon">
                                    <use href="../fonts/weather-icons.svg#celsius"></use>
                                </svg>
                            </div>
                            <div>
                                ${Math.ceil(maxPrecip.value)}
                                <svg viewBox="0 0 16 16" class="precipitation-measure">
                                    <use href="../fonts/weather-icons.svg#measure-${maxPrecip.unit}"></use>
                                </svg>
                                <svg viewBox="0 0 32 32" class="precipitation-icon">
                                    <use href="../fonts/weather-icons.svg#${maxPrecip.type}"></use>
                                </svg>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        `;
    }
}

customElements.define('az-maps', AzureMaps);