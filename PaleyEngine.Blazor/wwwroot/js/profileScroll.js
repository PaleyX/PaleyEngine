export function scrollToProfile(id) {
    const element = document.getElementById(id);

    if (!element) {
        return;
    }

    const grid = element.closest(".profiles-grid");

    if (!grid) {
        return;
    }

    const elementRect = element.getBoundingClientRect();
    const gridRect = grid.getBoundingClientRect();

    const top =
        grid.scrollTop +
        elementRect.top -
        gridRect.top -
        32;

    grid.scrollTo({
        top: Math.max(0, top),
        behavior: "smooth"
    });
}