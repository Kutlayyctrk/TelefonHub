/**
 * TamirTown — Shared WebUSB Printer Helper
 * ──────────────────────────────────────────
 * Single source of truth for XPrinter USB label printing (TSPL).
 *
 * IMPORTANT: ensureUsbDevice() MUST be called while the user gesture
 * (button click) is still active — i.e. BEFORE any async fetch() call.
 * Otherwise Chrome/Edge will block navigator.usb.requestDevice() with a
 * SecurityError ("Must be handling a user gesture").
 *
 * Usage pattern:
 *   1. User clicks "Yazdır"
 *   2. await window.ensureUsbDevice();   // ← gesture still live
 *   3. const data = await fetch(...);     // ← server roundtrip
 *   4. await window.printToUsbDevice(data.commands);  // ← device already cached
 */
(function () {
    'use strict';

    // Prevent double-init (partial views may include this multiple times)
    if (typeof window.__tpUsbDevice !== 'undefined') return;

    /** @type {USBDevice|null} Cached USB device reference */
    window.__tpUsbDevice = null;

    /**
     * Ensures a USB device is selected and authorized.
     * Must be called within a live user gesture context.
     *
     * - If a device is already cached, returns immediately.
     * - If a previously authorized device exists (getDevices), caches it.
     * - Otherwise prompts the user to select a device (requestDevice).
     *
     * @returns {Promise<USBDevice>} The authorized USB device.
     * @throws {Error} If WebUSB is not supported or user cancels.
     */
    window.ensureUsbDevice = async function () {
        // WebUSB only works on secure contexts (HTTPS or localhost).
        if (!window.isSecureContext) {
            throw new Error('WebUSB yalnizca HTTPS veya localhost uzerinde calisir. Uygulamayi HTTPS ile acin.');
        }
        if (!navigator.usb) {
            throw new Error('Tarayiciniz USB yazdirmayi desteklemiyor. Chrome veya Edge (Windows/Linux/macOS) kullanin.');
        }

        // 1) Return cached device if available
        if (window.__tpUsbDevice) {
            return window.__tpUsbDevice;
        }

        // 2) Try previously authorized devices (no user gesture required)
        try {
            var authorized = await navigator.usb.getDevices();
            if (authorized && authorized.length > 0) {
                window.__tpUsbDevice = authorized[0];
                return window.__tpUsbDevice;
            }
        } catch (_) {
            // getDevices failed — continue to requestDevice
        }

        // 3) Prompt user to select a device (REQUIRES active user gesture)
        try {
            // Xprinter VIDs: 0x0483 (STM32), 0x1fc9, 0x0416, 0x0519, 0x04b8
            // filters:[] shows all USB devices
            window.__tpUsbDevice = await navigator.usb.requestDevice({ filters: [] });
            return window.__tpUsbDevice;
        } catch (err) {
            window.__tpUsbDevice = null;
            if (err.name === 'NotFoundError') {
                throw new Error('Yazici secilmedi. Lutfen tekrar deneyip listeden XPrinter\'i secin.');
            }
            if (err.name === 'SecurityError') {
                throw new Error(
                    'USB erisim izni reddedildi. Sayfayi yenileyip tekrar deneyin. ' +
                    'Windows\'ta XPrinter suruculeri WebUSB\'yi engelliyor olabilir; ' +
                    'Zadig ile yaziciyi WinUSB suruculeri altinda kaydedin.'
                );
            }
            throw err;
        }
    };

    /**
     * Sends raw TSPL commands to the cached USB device.
     * Call ensureUsbDevice() first to guarantee a device is available.
     *
     * @param {string} rawCommands - Raw TSPL command string to send.
     * @returns {Promise<boolean>} true on success.
     * @throws {Error} On USB communication failure.
     */
    window.printToUsbDevice = async function (rawCommands) {
        var encoder = new TextEncoder();
        var data = encoder.encode(rawCommands);

        try {
            // Ensure device is available (fallback — may fail without gesture)
            if (!window.__tpUsbDevice) {
                await window.ensureUsbDevice();
            }

            var device = window.__tpUsbDevice;

            // Open device if not already open
            if (!device.opened) {
                await device.open();
            }

            // Select configuration if needed
            if (device.configuration === null) {
                await device.selectConfiguration(1);
            }

            // Find first interface and claim it
            var iface = device.configuration.interfaces[0];
            var interfaceNum = iface.interfaceNumber;
            try {
                await device.claimInterface(interfaceNum);
            } catch (e) {
                // Interface may already be claimed — that's OK
            }

            // Find the first OUT endpoint
            var endpointNum = 1; // default fallback
            var alt = iface.alternates[0];
            for (var i = 0; i < alt.endpoints.length; i++) {
                if (alt.endpoints[i].direction === 'out') {
                    endpointNum = alt.endpoints[i].endpointNumber;
                    break;
                }
            }

            // Send data to printer
            await device.transferOut(endpointNum, data);

            // Close device after printing
            try {
                await device.close();
            } catch (e) {
                // Ignore close errors
            }

            return true;
        } catch (err) {
            // Reset cached device on failure so next attempt starts fresh
            window.__tpUsbDevice = null;

            if (err.name === 'NotFoundError') {
                throw new Error('Yazici secilmedi. Lutfen tekrar deneyip listeden XPrinter\'i secin.');
            }
            if (err.name === 'SecurityError') {
                throw new Error(
                    'USB erisim izni reddedildi. Windows\'ta XPrinter suruculeri WebUSB\'yi engelliyor olabilir; ' +
                    'Zadig ile yaziciyi WinUSB suruculeri altinda kaydedin, ardindan tarayiciyi yeniden baslatip tekrar deneyin.'
                );
            }
            if (err.name === 'NetworkError' || /access denied|claim/i.test(err.message || '')) {
                throw new Error(
                    'Yaziciya erisilemiyor. Windows yazdirma kuyrugunu veya yaziciyi kullanan baska uygulamalari kapatin, ardindan tekrar deneyin.'
                );
            }
            throw err;
        }
    };
})();
