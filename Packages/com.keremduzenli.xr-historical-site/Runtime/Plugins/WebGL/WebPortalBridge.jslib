mergeInto(LibraryManager.library, {
  NavigateToPortal: function () {
    var currentParams = new URLSearchParams(window.location.search);
    var device = currentParams.get("device");
    var suffix = device ? "?device=" + encodeURIComponent(device) : "";
    window.location.assign("../" + suffix);
  }
});
