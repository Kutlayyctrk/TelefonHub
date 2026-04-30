(function () {
    'use strict';

    var ALERT_MINUTES = 60;
    var CHECK_INTERVAL = 60000; // 1 minute
    var deadlines = [];

    function getAlertedKey(id, type) {
        return 'repairAlert_' + id + '_' + type;
    }

    function isAlerted(id, type) {
        try { return sessionStorage.getItem(getAlertedKey(id, type)) === '1'; } catch (e) { return false; }
    }

    function markAlerted(id, type) {
        try { sessionStorage.setItem(getAlertedKey(id, type), '1'); } catch (e) { }
    }

    // Generate beep using Web Audio API
    function playBeep(ctx, frequency, startTime, duration, volume) {
        var osc = ctx.createOscillator();
        var gain = ctx.createGain();
        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.frequency.value = frequency;
        osc.type = 'square';
        gain.gain.setValueAtTime(volume, startTime);
        gain.gain.setValueAtTime(volume, startTime + duration * 0.8);
        gain.gain.exponentialRampToValueAtTime(0.01, startTime + duration);
        osc.start(startTime);
        osc.stop(startTime + duration);
    }

    // Teslim: Triple rapid beeps - 3 rounds (more urgent)
    function playDeliveryAlert() {
        try {
            var ctx = new (window.AudioContext || window.webkitAudioContext)();
            var t = ctx.currentTime;
            var vol = 0.7;
            var freq = 1200;
            // Round 1
            playBeep(ctx, freq, t, 0.3, vol);
            playBeep(ctx, freq, t + 0.50, 0.3, vol);
            playBeep(ctx, freq, t + 1.00, 0.3, vol);
            // Round 2
            playBeep(ctx, freq, t + 1.60, 0.3, vol);
            playBeep(ctx, freq, t + 2.10, 0.3, vol);
            playBeep(ctx, freq, t + 2.60, 0.3, vol);
            // Round 3
            playBeep(ctx, freq, t + 3.20, 0.3, vol);
            playBeep(ctx, freq, t + 3.70, 0.3, vol);
            playBeep(ctx, freq, t + 4.20, 0.3, vol);
        } catch (e) { }
    }

    function escHtml(s) { var d = document.createElement('div'); d.textContent = s; return d.innerHTML; }

    function showToast(title, message, type) {
        var container = document.getElementById('repairTimerToasts');
        if (!container) {
            container = document.createElement('div');
            container.id = 'repairTimerToasts';
            container.style.cssText = 'position:fixed;top:80px;right:20px;z-index:10000;display:flex;flex-direction:column;gap:8px;max-width:380px;';
            document.body.appendChild(container);
        }

        var bgColor = type === 'inspection' ? '#3b82f6' : '#f59e0b';
        var icon = type === 'inspection' ? 'fa-magnifying-glass' : 'fa-truck';

        var toast = document.createElement('div');
        toast.style.cssText = 'background:#fff;border-radius:12px;box-shadow:0 8px 32px rgba(0,0,0,.15);padding:14px 18px;display:flex;align-items:flex-start;gap:12px;border-left:4px solid ' + bgColor + ';animation:slideInRight .3s ease;min-width:300px;';
        toast.innerHTML =
            '<div style="width:36px;height:36px;border-radius:10px;background:' + bgColor + '15;color:' + bgColor + ';display:flex;align-items:center;justify-content:center;flex-shrink:0;font-size:.9rem;">' +
            '<i class="fa-solid ' + icon + '"></i></div>' +
            '<div style="flex:1;min-width:0;">' +
            '<div style="font-weight:700;font-size:.8125rem;color:#1e293b;margin-bottom:2px;">' + escHtml(title) + '</div>' +
            '<div style="font-size:.75rem;color:#64748b;">' + escHtml(message) + '</div>' +
            '</div>' +
            '<button onclick="this.parentElement.remove()" style="background:none;border:none;color:#94a3b8;cursor:pointer;font-size:.85rem;padding:0;line-height:1;">&times;</button>';

        container.appendChild(toast);

        setTimeout(function () {
            if (toast.parentElement) {
                toast.style.opacity = '0';
                toast.style.transition = 'opacity .3s';
                setTimeout(function () { toast.remove(); }, 300);
            }
        }, 10000);
    }

    function showBrowserNotification(title, body) {
        if ('Notification' in window && Notification.permission === 'granted') {
            try { new Notification(title, { body: body, icon: '/favicon.ico' }); } catch (e) { }
        }
    }

    function requestNotificationPermission() {
        if ('Notification' in window && Notification.permission === 'default') {
            Notification.requestPermission();
        }
    }

    function checkDeadlines() {
        var now = new Date();
        deadlines.forEach(function (r) {
            // Check delivery deadline
            var delDiff = new Date(r.deliveryDeadline) - now;
            var delMin = delDiff / 60000;
            if (delMin > 0 && delMin <= ALERT_MINUTES && !isAlerted(r.id, 'delivery')) {
                markAlerted(r.id, 'delivery');
                playDeliveryAlert();
                var title2 = 'Tamir #' + r.id + ' - ' + r.customerName;
                var msg2 = 'Teslim s\u00fcresi 1 saate dolacak!';
                showToast(title2, msg2, 'delivery');
                showBrowserNotification(title2, msg2);
            }
        });
    }

    function fetchDeadlines() {
        fetch('/Repair/GetActiveDeadlines')
            .then(function (res) { return res.json(); })
            .then(function (data) {
                deadlines = data || [];
                checkDeadlines();
            })
            .catch(function () { });
    }

    // Add CSS animation
    var style = document.createElement('style');
    style.textContent = '@keyframes slideInRight{from{transform:translateX(100%);opacity:0}to{transform:translateX(0);opacity:1}}';
    document.head.appendChild(style);

    // Initialize
    requestNotificationPermission();
    fetchDeadlines();
    setInterval(checkDeadlines, CHECK_INTERVAL);
    // Refresh data every 5 minutes
    setInterval(fetchDeadlines, 300000);
})();
