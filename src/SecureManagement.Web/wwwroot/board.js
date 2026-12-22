window.roomBoard = { visible: () => !document.hidden };

document.addEventListener('keydown', event => {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k' && !document.querySelector('dialog[open]')) {
        const search = document.getElementById('room-shortcut');
        if (search) { event.preventDefault(); search.focus(); search.select(); }
    }
});
