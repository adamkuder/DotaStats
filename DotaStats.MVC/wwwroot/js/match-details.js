document.querySelectorAll('[data-match-scroll]').forEach(section => {
    const top = section.querySelector('.match-scroll-top');
    const viewport = section.querySelector('.match-team-table');
    const table = viewport.querySelector('table');
    const spacer = top.firstElementChild;
    const resize = () => {
        top.hidden = table.scrollWidth <= viewport.clientWidth;
        if (!top.hidden) spacer.style.width = `${viewport.scrollWidth + top.clientWidth - viewport.clientWidth}px`;
    };
    top.addEventListener('scroll', () => {
        if (viewport.scrollLeft !== top.scrollLeft) viewport.scrollLeft = top.scrollLeft;
    });
    viewport.addEventListener('scroll', () => {
        if (top.scrollLeft !== viewport.scrollLeft) top.scrollLeft = viewport.scrollLeft;
    });
    new ResizeObserver(resize).observe(viewport);
    new ResizeObserver(resize).observe(table);
    resize();
});
