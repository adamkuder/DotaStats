document.querySelectorAll('[data-match-board]').forEach(board => {
    const controls = board.querySelector('.board-options');
    const buttons = controls.querySelectorAll('button[data-mode]');

    function selectView(button) {
        board.dataset.view = button.dataset.mode;
        buttons.forEach(option => option.setAttribute('aria-pressed', String(option === button)));
        board.querySelectorAll('.match-team-table').forEach(table => { table.scrollLeft = 0; });
    }

    buttons.forEach(button => button.addEventListener('click', () => selectView(button)));
    selectView(controls.querySelector('[aria-pressed="true"]'));
    controls.hidden = false;
});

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
