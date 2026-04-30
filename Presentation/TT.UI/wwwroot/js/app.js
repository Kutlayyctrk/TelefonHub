// Sidebar toggle for mobile
document.addEventListener('DOMContentLoaded', function () {
    const toggleBtn = document.getElementById('sidebarToggle');
    const collapseBtn = document.getElementById('sidebarCollapseBtn');
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');
    const body = document.body;
    const STORAGE_KEY = 'sidebar-collapsed';

    // --- Mobile open/close ---
    function closeSidebar() {
        if (sidebar) sidebar.classList.remove('show');
        if (overlay) overlay.classList.add('d-none');
    }

    function openSidebar() {
        if (sidebar) sidebar.classList.add('show');
        if (overlay) overlay.classList.remove('d-none');
    }

    if (toggleBtn) {
        toggleBtn.addEventListener('click', function () {
            if (sidebar.classList.contains('show')) {
                closeSidebar();
            } else {
                openSidebar();
            }
        });
    }

    if (overlay) {
        overlay.addEventListener('click', closeSidebar);
    }

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') closeSidebar();
    });

    if (sidebar) {
        sidebar.querySelectorAll('.sidebar-menu a:not(.sidebar-submenu__toggle)').forEach(function (link) {
            link.addEventListener('click', function () {
                if (window.innerWidth < 992) closeSidebar();
            });
        });
    }

    // --- Desktop collapse/expand ---
    function applyCollapsed(collapsed) {
        if (collapsed) {
            body.classList.add('sidebar-collapsed');
        } else {
            body.classList.remove('sidebar-collapsed');
        }
    }

    // Restore preference on desktop
    if (window.innerWidth >= 992 && localStorage.getItem(STORAGE_KEY) === '1') {
        applyCollapsed(true);
    }

    if (collapseBtn) {
        collapseBtn.addEventListener('click', function (e) {
            e.preventDefault();
            var isCollapsed = body.classList.toggle('sidebar-collapsed');
            localStorage.setItem(STORAGE_KEY, isCollapsed ? '1' : '0');
        });
    }

    // --- Section toggle (Main Categories) ---
    document.querySelectorAll('.sidebar-section__toggle').forEach(function (toggle) {
        toggle.addEventListener('click', function (e) {
            // Check if sidebar is collapsed, if so don't allow toggling visually?
            // Actually it's fine, CSS handles hiding the list max-height in collapsed mode.
            e.preventDefault();
            e.stopPropagation();
            var parent = toggle.closest('.sidebar-section');
            if (parent) parent.classList.toggle('sidebar-section--open');
        });
    });

    // --- Submenu toggle ---
    document.querySelectorAll('.sidebar-submenu__toggle').forEach(function (toggle) {
        var chevron = toggle.querySelector('.sidebar-submenu__arrow');
        if (!chevron) return;

        chevron.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            var parent = toggle.closest('.sidebar-submenu');
            if (parent) parent.classList.toggle('sidebar-submenu--open');
        });

        // For non-navigable toggles, clicking anywhere expands/collapses
        if (toggle.getAttribute('href') === 'javascript:void(0)') {
            toggle.addEventListener('click', function (e) {
                e.preventDefault();
                var parent = toggle.closest('.sidebar-submenu');
                if (parent) parent.classList.toggle('sidebar-submenu--open');
            });
        }
    });

    // --- 4.3: Loading state on form submit ---
    document.querySelectorAll('form').forEach(function (form) {
        // Skip forms that are used for AJAX, search filters, or inline delete forms
        if (form.dataset.noLoading === 'true') return;

        form.addEventListener('submit', function (e) {
            // If jQuery validation is present, check if form is valid before proceeding
            if (typeof $ !== 'undefined' && typeof $.fn.valid === 'function') {
                if (!$(form).valid()) return;
            }

            var submitBtn = form.querySelector('button[type="submit"]:not(.btn-outline-danger)');
            if (!submitBtn) return;

            // Only show spinner for non-delete forms (Create/Edit forms)
            var isDeleteForm = form.querySelector('button[type="submit"].btn-outline-danger') !== null
                            && form.querySelectorAll('input, select, textarea').length <= 2; // Only hidden fields + AntiForgery
            if (isDeleteForm) return;

            submitBtn.disabled = true;
            var originalHtml = submitBtn.innerHTML;
            var loadingText = submitBtn.classList.contains('auth-btn-submit')
                ? 'Giri\u015f yap\u0131l\u0131yor...'
                : '\u0130\u015fleniyor...';
            submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1" role="status"></span>' + loadingText;

            // Re-enable after 10s as safety net
            setTimeout(function () {
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalHtml;
            }, 10000);
        });
    });

    // --- 4.4: Delete confirmation modal ---
    var deleteModal = document.getElementById('deleteConfirmModal');
    if (deleteModal) {
        var pendingDeleteForm = null;
        var confirmBtn = document.getElementById('deleteConfirmBtn');
        var messageEl = document.getElementById('deleteConfirmMessage');
        var bsDeleteModal = new bootstrap.Modal(deleteModal);

        // Intercept all delete form submissions
        document.addEventListener('click', function (e) {
            var deleteBtn = e.target.closest('form[action*="Delete"] button[type="submit"], form[data-delete-confirm] button[type="submit"]');
            if (!deleteBtn) return;

            var form = deleteBtn.closest('form');
            if (!form) return;

            e.preventDefault();
            e.stopPropagation();

            pendingDeleteForm = form;

            // Try to get a meaningful entity name from the row
            var row = form.closest('tr') || form.closest('.brand-item') || form.closest('.category-card')?.parentElement;
            var entityName = '';
            if (row) {
                var nameCell = row.querySelector('.fw-semibold, .fw-bold, .category-card__name');
                if (nameCell) entityName = nameCell.textContent.trim();
            }

            if (entityName) {
                messageEl.innerHTML = '<strong>' + entityName + '</strong> kayd\u0131n\u0131 pasife almak istedi\u011finize emin misiniz?';
            } else {
                messageEl.textContent = 'Bu kayd\u0131 pasife almak istedi\u011finize emin misiniz?';
            }

            bsDeleteModal.show();
        });

        confirmBtn.addEventListener('click', function () {
            if (pendingDeleteForm) {
                // Show loading overlay
                var loadingOverlay = document.getElementById('loadingOverlay');
                if (loadingOverlay) loadingOverlay.classList.remove('d-none');
                bsDeleteModal.hide();
                pendingDeleteForm.submit();
                pendingDeleteForm = null;
            }
        });

        deleteModal.addEventListener('hidden.bs.modal', function () {
            pendingDeleteForm = null;
        });
    }

    // --- 4.3: AJAX loading overlay ---
    var _origFetch = window.fetch;
    window.fetch = function () {
        var loadingOverlay = document.getElementById('loadingOverlay');
        var url = arguments[0];
        var opts = arguments[1] || {};

        // Only show overlay for POST/PUT/DELETE AJAX calls (not GETs like notification bell)
        var method = (opts.method || 'GET').toUpperCase();
        var showOverlay = method !== 'GET' && loadingOverlay;

        // Auto-attach anti-forgery token for unsafe methods (skip external domains like iyzico)
        if (method !== 'GET' && method !== 'HEAD') {
            var reqUrl = typeof arguments[0] === 'string' ? arguments[0] : (arguments[0] && arguments[0].url ? arguments[0].url : '');
            var isExternal = reqUrl && (reqUrl.indexOf('://') !== -1) && reqUrl.indexOf(location.origin) !== 0;
            if (!isExternal) {
                var tokenMeta = document.querySelector('meta[name="RequestVerificationToken"]');
                if (tokenMeta) {
                    opts.headers = opts.headers || {};
                    if (opts.headers instanceof Headers) {
                        if (!opts.headers.has('RequestVerificationToken')) {
                            opts.headers.append('RequestVerificationToken', tokenMeta.content);
                        }
                    } else {
                        if (!opts.headers['RequestVerificationToken']) {
                            opts.headers['RequestVerificationToken'] = tokenMeta.content;
                        }
                    }
                    arguments[1] = opts;
                }
            }
        }

        if (showOverlay) loadingOverlay.classList.remove('d-none');

        return _origFetch.apply(this, arguments).finally(function () {
            if (showOverlay && loadingOverlay) loadingOverlay.classList.add('d-none');
        });
    };

    // --- Auto-dismiss alerts after 5 seconds ---
    document.querySelectorAll('.alert-dismissible').forEach(function (alert) {
        setTimeout(function () {
            var bsAlert = bootstrap.Alert.getOrCreateInstance(alert);
            if (bsAlert) bsAlert.close();
        }, 5000);
    });

    // --- Header Search ---
    (function () {
        var menuItems = [
            { label: 'Dashboard',                                    icon: 'fa-solid fa-house',               url: '/' },
            { label: 'Yeni Sat\u0131\u015f',                         icon: 'fa-solid fa-cash-register',       url: '/Sales/Create' },
            { label: 'Sat\u0131\u015f Ge\u00e7mi\u015fi',            icon: 'fa-solid fa-clock-rotate-left',   url: '/Sales/History' },
            { label: 'Yeni Al\u0131m',                               icon: 'fa-solid fa-cart-plus',           url: '/Purchase/Create' },
            { label: 'Al\u0131m Ge\u00e7mi\u015fi',                  icon: 'fa-solid fa-clipboard-list',      url: '/Purchase' },
            { label: 'Tamirler',                                     icon: 'fa-solid fa-screwdriver-wrench',  url: '/Repair' },
            { label: 'M\u00fc\u015fteriler',                         icon: 'fa-solid fa-users',               url: '/Customer' },
            { label: 'Tedarik\u00e7iler',                            icon: 'fa-solid fa-truck-field',         url: '/Supplier' },
            { label: '2. El Cihazlar',                               icon: 'fa-solid fa-mobile-retro',        url: '/SecondHandDevice' },
            { label: 'S\u0131f\u0131r Cihazlar',                     icon: 'fa-solid fa-box-open',            url: '/NewDevice' },
            { label: 'Aksesuar Kategorileri',                        icon: 'fa-solid fa-tags',                url: '/AccessoryCategory' },
            { label: 'Aksesuarlar',                                  icon: 'fa-solid fa-headphones',          url: '/Accessory' },
            { label: 'Yedek Par\u00e7a Kategorileri',                icon: 'fa-solid fa-layer-group',         url: '/PartCategory' },
            { label: 'Yedek Par\u00e7alar',                          icon: 'fa-solid fa-microchip',           url: '/Part' },
            { label: 'Raporlar',                                     icon: 'fa-solid fa-chart-pie',           url: '/Report' },
            { label: 'Giderler',                                     icon: 'fa-solid fa-money-bill-trend-up', url: '/Expense' },
            { label: 'Hedefler',                                     icon: 'fa-solid fa-bullseye',            url: '/Target' },
            { label: 'Ekip Y\u00f6netimi',                           icon: 'fa-solid fa-users-gear',          url: '/Team/Manage' },
            { label: '\u0130ptaller',                                 icon: 'fa-solid fa-ban',                 url: '/Cancellation' },
            { label: 'Zayiler',                                      icon: 'fa-solid fa-triangle-exclamation', url: '/Waste' }
        ];

        var searchInput    = document.getElementById('headerSearchInput');
        var searchDropdown = document.getElementById('headerSearchDropdown');
        var searchList     = document.getElementById('headerSearchList');
        var searchEmpty    = document.getElementById('headerSearchEmpty');

        // Mobile search elements
        var mobileSearchInput    = document.getElementById('mobileSearchInput');
        var mobileSearchDropdown = document.getElementById('mobileSearchDropdown');
        var mobileSearchList     = document.getElementById('mobileSearchList');
        var mobileSearchEmpty    = document.getElementById('mobileSearchEmpty');

        if (!searchInput && !mobileSearchInput) return;

        var activeIndex = -1;

        function normalize(str) {
            return str
                .replace(/I/g, '\u0131')
                .replace(/\u0130/g, 'i')
                .toLocaleLowerCase('tr-TR');
        }

        function renderResultsFor(query, list, dropdown, empty) {
            var q = normalize(query.trim());
            list.innerHTML = '';
            activeIndex = -1;

            if (!q) {
                dropdown.classList.add('d-none');
                return;
            }

            var matches = menuItems.filter(function (item) {
                return normalize(item.label).indexOf(q) !== -1;
            });

            if (matches.length === 0) {
                empty.classList.remove('d-none');
                list.innerHTML = '';
            } else {
                empty.classList.add('d-none');
                matches.forEach(function (item) {
                    var li = document.createElement('li');
                    var a = document.createElement('a');
                    a.href = item.url;
                    a.innerHTML = '<i class="' + item.icon + '"></i>' + item.label;
                    li.appendChild(a);
                    list.appendChild(li);
                });
            }

            dropdown.classList.remove('d-none');
        }

        function renderResults(query) {
            renderResultsFor(query, searchList, searchDropdown, searchEmpty);
        }

        function renderMobileResults(query) {
            renderResultsFor(query, mobileSearchList, mobileSearchDropdown, mobileSearchEmpty);
        }

        function closeDropdown() {
            if (searchDropdown) searchDropdown.classList.add('d-none');
            activeIndex = -1;
        }

        function closeMobileDropdown() {
            if (mobileSearchDropdown) mobileSearchDropdown.classList.add('d-none');
            activeIndex = -1;
        }

        function setActive(index) {
            var items = searchList.querySelectorAll('a');
            items.forEach(function (a) { a.classList.remove('header-search-active'); });
            if (index >= 0 && index < items.length) {
                items[index].classList.add('header-search-active');
                items[index].scrollIntoView({ block: 'nearest' });
            }
            activeIndex = index;
        }

        function setMobileActive(index) {
            var items = mobileSearchList.querySelectorAll('a');
            items.forEach(function (a) { a.classList.remove('header-search-active'); });
            if (index >= 0 && index < items.length) {
                items[index].classList.add('header-search-active');
                items[index].scrollIntoView({ block: 'nearest' });
            }
            activeIndex = index;
        }

        // Desktop search events
        if (searchInput) {
            searchInput.addEventListener('input', function () {
                renderResults(this.value);
            });

            searchInput.addEventListener('focus', function () {
                if (this.value.trim()) renderResults(this.value);
            });

            searchInput.addEventListener('keydown', function (e) {
                var items = searchList.querySelectorAll('a');
                if (e.key === 'ArrowDown') {
                    e.preventDefault();
                    setActive(Math.min(activeIndex + 1, items.length - 1));
                } else if (e.key === 'ArrowUp') {
                    e.preventDefault();
                    setActive(Math.max(activeIndex - 1, 0));
                } else if (e.key === 'Enter') {
                    if (activeIndex >= 0 && items[activeIndex]) {
                        e.preventDefault();
                        window.location.href = items[activeIndex].href;
                    }
                } else if (e.key === 'Escape') {
                    closeDropdown();
                    searchInput.blur();
                }
            });

            document.addEventListener('click', function (e) {
                var wrapper = document.getElementById('headerSearchWrapper');
                if (wrapper && !wrapper.contains(e.target)) {
                    closeDropdown();
                }
            });

            searchList.addEventListener('click', function () {
                closeDropdown();
                searchInput.value = '';
            });
        }

        // Mobile search events
        if (mobileSearchInput) {
            var mobileSearchBar    = document.getElementById('mobileSearchBar');
            var mobileSearchToggle = document.getElementById('mobileSearchToggle');
            var mobileSearchClose  = document.getElementById('mobileSearchClose');

            function openMobileSearch() {
                mobileSearchBar.classList.add('open');
                mobileSearchToggle.classList.add('active');
                mobileSearchInput.focus();
            }

            function closeMobileSearch() {
                mobileSearchBar.classList.remove('open');
                mobileSearchToggle.classList.remove('active');
                mobileSearchInput.value = '';
                closeMobileDropdown();
            }

            mobileSearchToggle.addEventListener('click', function (e) {
                e.stopPropagation();
                if (mobileSearchBar.classList.contains('open')) {
                    closeMobileSearch();
                } else {
                    openMobileSearch();
                }
            });

            mobileSearchClose.addEventListener('click', function () {
                closeMobileSearch();
            });

            mobileSearchInput.addEventListener('input', function () {
                renderMobileResults(this.value);
            });

            mobileSearchInput.addEventListener('focus', function () {
                if (this.value.trim()) renderMobileResults(this.value);
            });

            mobileSearchInput.addEventListener('keydown', function (e) {
                var items = mobileSearchList.querySelectorAll('a');
                if (e.key === 'ArrowDown') {
                    e.preventDefault();
                    setMobileActive(Math.min(activeIndex + 1, items.length - 1));
                } else if (e.key === 'ArrowUp') {
                    e.preventDefault();
                    setMobileActive(Math.max(activeIndex - 1, 0));
                } else if (e.key === 'Enter') {
                    if (activeIndex >= 0 && items[activeIndex]) {
                        e.preventDefault();
                        window.location.href = items[activeIndex].href;
                    }
                } else if (e.key === 'Escape') {
                    closeMobileSearch();
                }
            });

            document.addEventListener('click', function (e) {
                if (mobileSearchBar.classList.contains('open') &&
                    !mobileSearchBar.contains(e.target) &&
                    !mobileSearchToggle.contains(e.target)) {
                    closeMobileSearch();
                }
            });

            mobileSearchList.addEventListener('click', function () {
                closeMobileSearch();
            });
        }
    }());
});

