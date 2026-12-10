window.foxMieldPreferences = (() => {
    const instances = new Map();

    function clamp(value, min, max) {
        return Math.min(max, Math.max(min, value));
    }

    function initialize(id, isCustom, x, y) {
        dispose(id);

        const element = document.getElementById(id);

        if (!element) {
            return;
        }

        const state = {
            element,
            x: clamp(x, 0, 100),
            y: clamp(y, 0, 100),
            dragging: false,
            offsetX: 0,
            offsetY: 0
        };

        function availableSpace() {
            const rect = element.getBoundingClientRect();

            return {
                x: Math.max(0, window.innerWidth - rect.width),
                y: Math.max(0, window.innerHeight - rect.height)
            };
        }

        function render() {
            const space = availableSpace();

            element.style.left =
                `${space.x * state.x / 100}px`;

            element.style.top =
                `${space.y * state.y / 100}px`;
        }

        if (!isCustom) {
            const space = availableSpace();

            state.x = space.x > 0
                ? clamp((space.x - 24) / space.x * 100, 0, 100)
                : 0;

            state.y = 50;
        }

        function pointerDown(event) {
            if (event.button !== 0) {
                return;
            }

            const rect = element.getBoundingClientRect();

            state.dragging = true;
            state.offsetX = event.clientX - rect.left;
            state.offsetY = event.clientY - rect.top;

            element.setPointerCapture(event.pointerId);

            event.preventDefault();
        }

        function pointerMove(event) {
            if (!state.dragging) {
                return;
            }

            const space = availableSpace();

            const left = clamp(
                event.clientX - state.offsetX,
                0,
                space.x
            );

            const top = clamp(
                event.clientY - state.offsetY,
                0,
                space.y
            );

            state.x = space.x > 0
                ? left / space.x * 100
                : 0;

            state.y = space.y > 0
                ? top / space.y * 100
                : 0;

            render();
        }

        function pointerUp(event) {
            state.dragging = false;

            if (element.hasPointerCapture(event.pointerId)) {
                element.releasePointerCapture(event.pointerId);
            }
        }

        element.addEventListener("pointerdown", pointerDown);
        element.addEventListener("pointermove", pointerMove);
        element.addEventListener("pointerup", pointerUp);
        element.addEventListener("pointercancel", pointerUp);

        window.addEventListener("resize", render);

        state.cleanup = () => {
            element.removeEventListener("pointerdown", pointerDown);
            element.removeEventListener("pointermove", pointerMove);
            element.removeEventListener("pointerup", pointerUp);
            element.removeEventListener("pointercancel", pointerUp);
            window.removeEventListener("resize", render);
        };

        instances.set(id, state);

        render();
    }

    function read(id) {
        const state = instances.get(id);

        if (!state) {
            return { X: 0, Y: 50 };
        }

        return {
            X: Math.round(state.x * 100) / 100,
            Y: Math.round(state.y * 100) / 100
        };
    }

    function dispose(id) {
        const state = instances.get(id);

        if (state) {
            state.cleanup();
            instances.delete(id);
        }
    }

    function applyLanguage(language) {
        const page = document.querySelector(".page");

        if (!page) {
            return;
        }

        page.classList.toggle(
            "language-galactic",
            language === "galactic"
        );
    }

    function applyAppearance(accent, theme) {
        const page = document.querySelector(".page");

        if (!page) {
            return;
        }

        page.style.setProperty("--fx-accent", accent);
        page.classList.toggle("theme-light", theme === "light");
        page.classList.toggle("theme-dark", theme !== "light");
    }

    function applyPopupPosition(mode, x, y, size) {
        const page = document.querySelector(".page");

        if (!page) {
            return;
        }

        const popupSize = Number(size);

        if (Number.isFinite(popupSize)) {
            page.style.setProperty(
                "--fx-popup-size",
                `${clamp(popupSize, 160, 480)}px`
            );
        }

        const isCustom =
            mode === "custom" &&
            x !== null &&
            y !== null &&
            Number.isFinite(Number(x)) &&
            Number.isFinite(Number(y));

        page.classList.toggle("popup-custom", isCustom);

        if (isCustom) {
            page.style.setProperty(
                "--fx-popup-x",
                String(clamp(Number(x), 0, 100) / 100)
            );

            page.style.setProperty(
                "--fx-popup-y",
                String(clamp(Number(y), 0, 100) / 100)
            );
        } else {
            page.style.removeProperty("--fx-popup-x");
            page.style.removeProperty("--fx-popup-y");
        }
    }

    return {
        initialize,
        read,
        dispose,
        applyAppearance,
        applyPopupPosition,
        applyLanguage
    };
})();