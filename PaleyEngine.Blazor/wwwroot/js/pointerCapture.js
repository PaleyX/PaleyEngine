window.pointerCapture = {

    capture(element, pointerId) {
        element.setPointerCapture(pointerId);
    },

    release(element, pointerId) {
        element.releasePointerCapture(pointerId);
    }
};

