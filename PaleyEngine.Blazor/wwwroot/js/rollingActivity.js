export function scrollToBottom(element) {
    const container = element.closest(".lower-panel-content");

    if (container) {
        container.scrollTop = container.scrollHeight;
    }
}