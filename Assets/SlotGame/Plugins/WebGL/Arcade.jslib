mergeInto(LibraryManager.library, {
  ArcadeReducedMotion: function () {
    return window.matchMedia("(prefers-reduced-motion: reduce)").matches ? 1 : 0;
  },
  ArcadeAnnounce: function (message) {
    var region = document.getElementById("game-status");
    if (region) region.textContent = UTF8ToString(message);
  },
  ArcadeReady: function () {
    window.dispatchEvent(new Event("arcade-ready"));
  }
});
