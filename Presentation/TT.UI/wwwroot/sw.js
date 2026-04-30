// TamirTown Service Worker - Push Notifications

self.addEventListener('install', function (event) {
    console.log('[SW] Installing...');
    self.skipWaiting();
});

self.addEventListener('activate', function (event) {
    console.log('[SW] Activated');
    event.waitUntil(clients.claim());
});

// Push event - show notification
self.addEventListener('push', function (event) {
    console.log('[SW] Push received');
    var data = { title: 'TamirTown', body: 'Yeni bir bildiriminiz var.', icon: '/icons/icon-192x192.png', badge: '/icons/icon-192x192.png', url: '/Notification' };

    if (event.data) {
        try {
            data = event.data.json();
        } catch (e) {
            data.body = event.data.text();
        }
    }

    var options = {
        body: data.body,
        icon: data.icon || '/icons/icon-192x192.png',
        badge: data.badge || '/icons/icon-192x192.png',
        vibrate: [200, 100, 200],
        data: { url: data.url || '/Notification' },
        tag: 'TamirTown-notification'
    };

    event.waitUntil(
        self.registration.showNotification(data.title || 'TamirTown', options).then(function () {
            if (navigator.setAppBadge) {
                navigator.setAppBadge().catch(function () { });
            }
        })
    );
});

// Notification click - open app
self.addEventListener('notificationclick', function (event) {
    console.log('[SW] Notification clicked');
    event.notification.close();

    var urlToOpen = event.notification.data && event.notification.data.url ? event.notification.data.url : '/Notification';

    event.waitUntil(
        clients.matchAll({ type: 'window', includeUncontrolled: true }).then(function (clientList) {
            for (var i = 0; i < clientList.length; i++) {
                var client = clientList[i];
                if (client.url.indexOf(self.location.origin) !== -1 && 'focus' in client) {
                    client.navigate(urlToOpen);
                    return client.focus();
                }
            }
            if (clients.openWindow) {
                return clients.openWindow(urlToOpen);
            }
        })
    );
});
