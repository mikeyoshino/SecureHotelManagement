window.appModal = (() => {
    const states = new WeakMap();
    return {
        open(dialog) {
            if (!dialog?.isConnected || dialog.open) return;
            const state = { opener: document.activeElement, y: window.scrollY, dirty: false };
            states.set(dialog, state);
            dialog.addEventListener('input', () => state.dirty = true);
            dialog.addEventListener('cancel', event => {
                event.preventDefault();
                dialog.querySelector('.bar button').click();
            });
            const gutter = window.innerWidth - document.documentElement.clientWidth;
            document.body.style.setProperty('--modal-gutter', gutter + 'px');
            dialog.showModal();
        },
        dirty: dialog => states.get(dialog)?.dirty ?? false,
        saved(dialog) {
            const state = states.get(dialog);
            if (state) state.dirty = false;
        },
        discard: dialog => !states.get(dialog)?.dirty || confirm('ยกเลิกการเปลี่ยนแปลงที่ยังไม่ได้บันทึก?'),
        async close(dialog) {
            if (!dialog?.open) return;
            const state = states.get(dialog);
            dialog.classList.add('closing');
            await Promise.allSettled(dialog.getAnimations().map(animation => animation.finished));
            dialog.close();
            states.delete(dialog);
            document.body.style.removeProperty('--modal-gutter');
            state?.opener?.focus({preventScroll:true});
            if (state) window.scrollTo(0, state.y);
        }
    };
})();
