// Planet Defender: phone vibration in mobile browsers that support the Vibration API (called from HapticsService.cs).
mergeInto(LibraryManager.library, {
  PDHapticsVibrate: function (ms) {
    try { if (typeof navigator !== "undefined" && navigator.vibrate) navigator.vibrate(ms); } catch (e) {}
  }
});
