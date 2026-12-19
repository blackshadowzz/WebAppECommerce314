(function () {
    'use strict';

    const STORAGE_KEY = 'commerce314.sidebar.collapsed';
    const body = document.body;
    const mobileToggle = document.getElementById('sidebarMobileToggle');
    const collapseToggle = document.getElementById('sidebarCollapseToggle');
    const closeBtn = document.getElementById('sidebarCloseBtn');
    const backdrop = document.getElementById('sidebarBackdrop');

    // Restore desktop sidebar collapse preference
    try {
        if (window.matchMedia('(min-width: 992px)').matches && localStorage.getItem(STORAGE_KEY) === '1') {
            body.classList.add('sidebar-collapsed');
            if (collapseToggle) {
                collapseToggle.setAttribute('aria-expanded', 'false');
            }
        }
    } catch {
        // Ignore storage restrictions
    }

    function openMobileSidebar() {
        body.classList.add('sidebar-mobile-open');
        if (backdrop) backdrop.hidden = false;
        if (mobileToggle) mobileToggle.setAttribute('aria-expanded', 'true');
        if (closeBtn) closeBtn.focus();
    }

    function closeMobileSidebar(restoreFocus) {
        if (!body.classList.contains('sidebar-mobile-open')) return;
        body.classList.remove('sidebar-mobile-open');
        if (backdrop) backdrop.hidden = true;
        if (mobileToggle) {
            mobileToggle.setAttribute('aria-expanded', 'false');
            if (restoreFocus) mobileToggle.focus();
        }
    }

    if (mobileToggle) {
        mobileToggle.addEventListener('click', () => {
            if (body.classList.contains('sidebar-mobile-open')) {
                closeMobileSidebar(true);
            } else {
                openMobileSidebar();
            }
        });
    }

    if (closeBtn) {
        closeBtn.addEventListener('click', () => closeMobileSidebar(true));
    }

    if (backdrop) {
        backdrop.addEventListener('click', () => closeMobileSidebar(true));
    }

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape' && body.classList.contains('sidebar-mobile-open')) {
            closeMobileSidebar(true);
        }
    });

    if (collapseToggle) {
        collapseToggle.addEventListener('click', () => {
            const collapsed = body.classList.toggle('sidebar-collapsed');
            collapseToggle.setAttribute('aria-expanded', String(!collapsed));
            try {
                localStorage.setItem(STORAGE_KEY, collapsed ? '1' : '0');
            } catch {
                // Ignore storage restrictions
            }
        });
    }

    // Close mobile drawer when resizing up to desktop
    const mqDesktop = window.matchMedia('(min-width: 992px)');
    mqDesktop.addEventListener('change', (e) => {
        if (e.matches) {
            closeMobileSidebar(false);
        }
    });

    // Unobtrusive print buttons
    document.querySelectorAll('[data-action="print"]').forEach((btn) => {
        btn.addEventListener('click', () => window.print());
    });

    // Unobtrusive confirm dialogs on destructive forms
    document.querySelectorAll('form[data-confirm]').forEach((form) => {
        form.addEventListener('submit', (e) => {
            const message = form.getAttribute('data-confirm');
            if (message && !window.confirm(message)) {
                e.preventDefault();
            }
        });
    });
})();
