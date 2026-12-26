// =========================================================================
// Nexus Service Marketing System - Global UI script
// Handles the responsive sidebar drawer and Black & Gold toast dismissals.
// =========================================================================
document.addEventListener('DOMContentLoaded', function () {
    var body = document.body;
    var toggleButton = document.getElementById('sidebarToggle');
    var sidebar = document.getElementById('nexusSidebar');
    var backdrop = document.getElementById('sidebarBackdrop');

    // Toggle the mobile off-canvas sidebar open/closed.
    function setSidebarOpen(isOpen) {
        body.classList.toggle('sidebar-open', isOpen);
        if (toggleButton) {
            toggleButton.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
        }
    }

    if (toggleButton) {
        toggleButton.addEventListener('click', function () {
            setSidebarOpen(!body.classList.contains('sidebar-open'));
        });
    }

    // Tapping the dimmed backdrop closes the sidebar.
    if (backdrop) {
        backdrop.addEventListener('click', function () {
            setSidebarOpen(false);
        });
    }

    // Navigating to a link from the mobile sidebar closes the drawer.
    if (sidebar) {
        sidebar.querySelectorAll('.nav-link').forEach(function (link) {
            link.addEventListener('click', function () {
                if (window.matchMedia('(max-width: 991.98px)').matches) {
                    setSidebarOpen(false);
                }
            });
        });
    }

    // Pressing Escape closes the sidebar on any screen size.
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
            setSidebarOpen(false);
        }
    });

    // Black & Gold TempData notification toast: close button and auto-dismiss.
    var toast = document.getElementById('nexusToast');
    if (toast) {
        var dismissToast = function () {
            toast.classList.add('toast-hide');
            window.setTimeout(function () {
                if (toast && toast.parentNode) {
                    toast.parentNode.removeChild(toast);
                }
            }, 320);
        };

        var closeButton = toast.querySelector('[data-dismiss-toast]');
        if (closeButton) {
            closeButton.addEventListener('click', dismissToast);
        }

        window.setTimeout(dismissToast, 6500);
    }
});
