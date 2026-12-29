/*
 * VSPC loads this script in the portal's own page. The portal builds its menu from the layout files of the package,
 * which the plugin cannot change at run time. So this hides, in the "Vault Advisor" group and nowhere else, the entries
 * that the Getting started page turns off.
 * The choice is in localStorage: every page of the plugin writes it when it opens.
 */
(function () {
    'use strict';
    var KEY = 'vaultadvisor.portal-menu';
    var PAGE = '/plugins/325cdeea-af68-4304-8acb-cf19503d04ba/vaultAdvisorDashboard';
    var REFRESH_MS = 12 * 60 * 60 * 1000;
    var refreshed = false;

    function read() {
        try { return JSON.parse(localStorage.getItem(KEY)) || null; } catch (e) { return null; }
    }

    function show(element, visible) {
        var display = visible ? '' : 'none';
        if (element.style.display !== display) { element.style.display = display; }
    }

    // Another browser, or an old choice: a page of the plugin reads the settings, out of sight. Only for a user who
    // has the entries at all, so that nobody else loads the plugin.
    function refresh(value) {
        if (refreshed || (value && Date.now() - value.at < REFRESH_MS)) { return; }
        refreshed = true;
        var frame = document.createElement('iframe');
        frame.src = PAGE;
        frame.setAttribute('aria-hidden', 'true');
        frame.style.display = 'none';
        document.body.appendChild(frame);
        setTimeout(function () { frame.remove(); }, 30000);
    }

    function apply() {
        var value = read();
        var entries = {
            'Dashboard': value ? value.dashboard !== false : true,
            'Opportunities': value ? value.opportunities !== false : false,
            'Vaults': value ? value.vaults !== false : false,
            'Simulator': value ? value.simulator !== false : false,
            'Settings': value ? value.settings !== false : false,
        };
        document.querySelectorAll('.vm-NavigationMenu [data-selector-id="navigation-group"]').forEach(function (group) {
            var title = group.querySelector('h3');
            if (!title || title.textContent.trim() !== 'Vault Advisor') { return; }
            group.querySelectorAll('button').forEach(function (button) {
                var text = button.textContent.trim();
                if (Object.prototype.hasOwnProperty.call(entries, text)) { show(button.closest('li') || button, entries[text]); }
            });
            show(group, Object.keys(entries).some(function (name) { return entries[name]; }));
            refresh(value);
        });
    }

    var pending = false;
    new MutationObserver(function () {
        if (pending) { return; }
        pending = true;
        requestAnimationFrame(function () { pending = false; apply(); });
    }).observe(document.body, { childList: true, subtree: true });
    window.addEventListener('storage', function (event) { if (event.key === KEY) { apply(); } });
    apply();
})();
