mergeInto(LibraryManager.library, {
  RanchVibrate: function (durationMs) {
    if (typeof navigator !== "undefined" && navigator.vibrate) {
      navigator.vibrate(durationMs);
    }
  }
});
