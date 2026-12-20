import { LitElement, html, css } from '../../../lib/lit-core.min.js';

// Tzolk'in day glyph slugs indexed by (mayaDays % 20)
const tzolkinGlyphs = ['ajaw','imix','ik','akbal','kan','chikchan','kimi','manik','lamat','muluk','ok','chuwen','eb','ben','ix','men','kib','kaban','etznab','kawak'];

// Haab' month glyph slugs indexed by month index (0-18)
const haabGlyphs = ['pop','wo','sip','sotz','sek','xul','yaxkin','mol','chen','yax','sak','keh','mak','kankin','muwan','pax','kayab','kumku','wayeb'];

class MayaCalendar extends LitElement {

    static styles = css`
        .maya-calendar {
            display: grid;
            grid-template-columns: repeat(2, auto);
            row-gap: var(--grid-gap);
            column-gap: 0;
            justify-content: start;
            width: 100%;
        }
        .item {
            display: flex;
            align-items: flex-start;
            gap: 5px;
        }
        .numeral, .glyph {
            display: block;
            fill: var(--icon-fill, #000);
        }
        .numeral {
            width: var(--icon-numeral-width);
            height: var(--icon-numeral-height);
        }
        .glyph {
            width: var(--icon-glyph-width);
            height: var(--icon-glyph-height);
            margin-left: auto;
        }
`;

    static properties = {
        date: { type: Date },
        longBaktun: { type: Number },
        longKatun: { type: Number },
        longKin: { type: Number },
        longTun: { type: Number },
        longUinal: { type: Number },
        haabValue: { type: Number },
        haabGlyph: { type: String },
        tzolkinValue: { type: Number },
        tzolkinGlyph: { type: String },
        lotnGlyph: { type: Number }
    };

    constructor() {
        super();

        this.date = new Date();
        this._calculate();
    }

    _calculate() {
        const year = this.date.getFullYear();
        const month = this.date.getMonth() + 1;
        const day = this.date.getDate();

        // Gregorian to Julian Day Number
        const a = Math.floor((14 - month) / 12);
        const y = year + 4800 - a;
        const m = month + 12 * a - 3;
        const jdn = day
            + Math.floor((153 * m + 2) / 5)
            + 365 * y
            + Math.floor(y / 4)
            - Math.floor(y / 100)
            + Math.floor(y / 400)
            - 32045;

        // Maya day count (GMT correlation)
        const mayaDays = jdn - 584283;

        // Long Count decomposition
        let left = mayaDays;
        this.longBaktun = Math.floor(left / 144000); left -= this.longBaktun * 144000;
        this.longKatun  = Math.floor(left / 7200);   left -= this.longKatun * 7200;
        this.longTun    = Math.floor(left / 360);     left -= this.longTun * 360;
        this.longUinal  = Math.floor(left / 20);      left -= this.longUinal * 20;
        this.longKin    = Math.floor(left);

        // Tzolk'in
        this.tzolkinValue = ((4 + mayaDays) % 13) || 13;
        this.tzolkinGlyph = tzolkinGlyphs[((mayaDays % 20) + 20) % 20];

        // Haab'
        const haabVal = ((mayaDays - 17) % 365 + 365) % 365;
        this.haabValue = haabVal % 20;
        this.haabGlyph = haabGlyphs[Math.floor(haabVal / 20)];

        // Lord of the Night (G1-G9)
        this.lotnGlyph = ((this.longUinal * 2 + this.longKin) % 9) || 9;
    }

    render() {
        return html`
            <div class="maya-calendar">
                <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.longBaktun}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#long-baktun"></use>
                    </svg>
                </div>

                <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.longKatun}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#long-katun"></use>
                    </svg>
                </div>

               <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.longTun}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#long-tun"></use>
                    </svg>
                </div>

                <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.longUinal}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#long-uinal"></use>
                    </svg>
                </div>

                <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.longKin}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#long-kin"></use>
                    </svg>
                </div>

                <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.tzolkinValue}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#tzolkin-${this.tzolkinGlyph}"></use>
                    </svg>
                </div>

                <div class="item">
                    <svg class="numeral" viewBox="0 0 18 18" preserveAspectRatio="none">
                        <use href="../fonts/maya-glyphs.svg#numeral-${this.haabValue}"></use>
                    </svg>
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#haab-${this.haabGlyph}"></use>
                    </svg>
                </div>

                <div class="item">
                    <svg class="glyph" viewBox="0 0 16 16">
                        <use href="../fonts/maya-glyphs.svg#lotn-${this.lotnGlyph}"></use>
                    </svg>
                </div>
            </div>
        `;
    }
}

customElements.define('maya-calendar', MayaCalendar);