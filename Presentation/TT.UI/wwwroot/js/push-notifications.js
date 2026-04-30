// TamirTown Push Notifications Client
(function () {
    'use strict';

    if (!('serviceWorker' in navigator)) {
        console.log('[Push] Service Worker not supported.');
        return;
    }

    var antiForgeryToken = document.querySelector('meta[name="RequestVerificationToken"]');
    var token = antiForgeryToken ? antiForgeryToken.getAttribute('content') : '';
    var swRegistration = null;

    navigator.serviceWorker.register('/sw.js').then(function (registration) {
        console.log('[Push] SW registered, scope:', registration.scope);
        swRegistration = registration;

        if ('PushManager' in window && Notification.permission === 'granted') {
            registration.pushManager.getSubscription().then(function (sub) {
                if (sub) {
                    sendSubscriptionToServer(sub);
                } else {
                    subscribeUser(registration);
                }
            });
        } else if ('PushManager' in window && Notification.permission === 'default') {
            showNotificationBanner();
        }
    }).catch(function (err) {
        console.warn('[Push] SW registration failed:', err);
    });

    function showNotificationBanner() {
        if (sessionStorage.getItem('pushBannerDismissed')) return;

        var banner = document.createElement('div');
        banner.id = 'pushPermissionBanner';
        banner.style.cssText = 'position:fixed;bottom:0;left:0;right:0;z-index:9999;background:#1e293b;color:#e2e8f0;padding:14px 16px;box-shadow:0 -4px 20px rgba(0,0,0,.3);border-top:2px solid #6366f1;transition:transform .3s ease;transform:translateY(100%);';

        var wrapper = document.createElement('div');
        wrapper.style.cssText = 'display:flex;align-items:center;gap:12px;max-width:600px;margin:0 auto;';

        var icon = document.createElement('div');
        icon.style.cssText = 'width:36px;height:36px;background:#6366f1;border-radius:10px;display:flex;align-items:center;justify-content:center;flex-shrink:0;font-size:1.1rem;';
        icon.innerHTML = '<i class="fa-solid fa-bell" style="color:#fff;font-size:.9rem;"></i>';

        var textDiv = document.createElement('div');
        textDiv.style.cssText = 'flex:1;min-width:0;';

        var title = document.createElement('div');
        title.style.cssText = 'font-size:.85rem;font-weight:700;';
        title.textContent = 'Bildirimleri A\u00e7';

        var desc = document.createElement('div');
        desc.style.cssText = 'font-size:.75rem;opacity:.8;margin-top:1px;';
        desc.textContent = 'Yeni bildirimlerden an\u0131nda haberdar ol.';

        textDiv.appendChild(title);
        textDiv.appendChild(desc);

        var btnGroup = document.createElement('div');
        btnGroup.style.cssText = 'display:flex;gap:8px;flex-shrink:0;';

        var acceptBtn = document.createElement('button');
        acceptBtn.style.cssText = 'background:#6366f1;color:#fff;border:none;border-radius:8px;padding:8px 16px;font-size:.8rem;font-weight:600;cursor:pointer;white-space:nowrap;';
        acceptBtn.textContent = '\u0130zin Ver';

        var dismissBtn = document.createElement('button');
        dismissBtn.style.cssText = 'background:transparent;color:#94a3b8;border:1px solid #475569;border-radius:8px;padding:8px 12px;font-size:.8rem;cursor:pointer;white-space:nowrap;';
        dismissBtn.textContent = 'Sonra';

        btnGroup.appendChild(acceptBtn);
        btnGroup.appendChild(dismissBtn);

        wrapper.appendChild(icon);
        wrapper.appendChild(textDiv);
        wrapper.appendChild(btnGroup);
        banner.appendChild(wrapper);
        document.body.appendChild(banner);

        requestAnimationFrame(function () {
            requestAnimationFrame(function () {
                banner.style.transform = 'translateY(0)';
            });
        });

        acceptBtn.addEventListener('click', function () {
            Notification.requestPermission().then(function (permission) {
                console.log('[Push] Permission result:', permission);
                if (permission === 'granted' && swRegistration) {
                    subscribeUser(swRegistration);
                }
            });
            removeBanner();
        });

        dismissBtn.addEventListener('click', function () {
            sessionStorage.setItem('pushBannerDismissed', '1');
            removeBanner();
        });

        function removeBanner() {
            banner.style.transform = 'translateY(100%)';
            setTimeout(function () { if (banner.parentNode) banner.parentNode.removeChild(banner); }, 300);
        }
    }

    function subscribeUser(registration) {
        fetch('/PushNotification/GetVapidPublicKey')
            .then(function (response) {
                if (!response.ok) {
                    console.warn('[Push] VAPID key fetch failed:', response.status);
                    return null;
                }
                return response.json();
            })
            .then(function (data) {
                if (!data || !data.publicKey) {
                    console.warn('[Push] No VAPID public key received');
                    return;
                }
                console.log('[Push] Subscribing with VAPID key...');
                var applicationServerKey = urlBase64ToUint8Array(data.publicKey);
                return registration.pushManager.subscribe({
                    userVisibleOnly: true,
                    applicationServerKey: applicationServerKey
                });
            })
            .then(function (subscription) {
                if (subscription) {
                    console.log('[Push] Subscription successful');
                    sendSubscriptionToServer(subscription);
                }
            })
            .catch(function (err) {
                console.warn('[Push] Subscription failed:', err);
            });
    }

    function sendSubscriptionToServer(subscription) {
        var key = subscription.getKey('p256dh');
        var auth = subscription.getKey('auth');

        var body = JSON.stringify({
            endpoint: subscription.endpoint,
            p256dh: key ? btoa(String.fromCharCode.apply(null, new Uint8Array(key))) : '',
            auth: auth ? btoa(String.fromCharCode.apply(null, new Uint8Array(auth))) : ''
        });

        fetch('/PushNotification/Subscribe', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token
            },
            body: body
        }).then(function (r) {
            if (r.ok) console.log('[Push] Subscription saved to server');
            else console.warn('[Push] Server save failed:', r.status);
        }).catch(function (err) {
            console.warn('[Push] Failed to send subscription to server:', err);
        });
    }

    function urlBase64ToUint8Array(base64String) {
        var padding = '='.repeat((4 - base64String.length % 4) % 4);
        var base64 = (base64String + padding).replace(/\-/g, '+').replace(/_/g, '/');
        var rawData = window.atob(base64);
        var outputArray = new Uint8Array(rawData.length);
        for (var i = 0; i < rawData.length; ++i) {
            outputArray[i] = rawData.charCodeAt(i);
        }
        return outputArray;
    }
})();
