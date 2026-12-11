window.logicBoxCapture = {

    capture(element, pointerId) {
        element.setPointerCapture(pointerId);
    },

    release(element, pointerId) {
        element.releasePointerCapture(pointerId);
    }
};

window.logicCanvasGeometry = {

    getBounds: function (element) {

        const r = element.getBoundingClientRect();

        return {
            left: r.left,
            top: r.top,
            width: r.width,
            height: r.height
        };
    }
};