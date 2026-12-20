import { css } from './lib/lit-core.min.js';

export const formStyles = css`
    .input-group {
        margin-bottom: 15px;
        display: flex;
        flex-direction: column;
        align-items: flex-start;
        max-width: 400px;
        margin-left: auto;
        margin-right: auto;
    }
    .input-group label {
        font-weight: bold;
        margin-bottom: 5px;
    }
    .input-group input[type="text"],
    .input-group input[type="number"],
    .input-group input[type="time"],
    .input-group select {
        width: 100%;
        padding: 8px;
        border: 1px solid #ccc;
        border-radius: 4px;
        box-sizing: border-box;
    }

    .checkbox-group {
        flex-direction: row;
        align-items: center;
        gap: 10px;
    }
    .checkbox-group input {
        width: auto;
        margin: 0;
    }
    .checkbox-group label {
        margin-bottom: 0;
    }

    .status-msg {
        font-style: italic;
        font-size: 14px;
        white-space: nowrap;
        color: #666;
        position: absolute;
        left: 50%;
        transform: translateX(-50%);
        margin-top: 6px;
    }

    .status-bar {
        position: relative;
        display: flex;
        justify-content: flex-end;
        margin-top: 15px;
    }
`;
