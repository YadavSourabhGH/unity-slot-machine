mergeInto(LibraryManager.library, {
  LuckyReelsRandom32: function () {
    // Web Crypto supplies unpredictable 32-bit samples on HTTPS/localhost.
    var buffer = new Uint32Array(1);
    crypto.getRandomValues(buffer);
    return buffer[0] | 0;
  }
});
