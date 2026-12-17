mergeInto(LibraryManager.library, {
    IsMobileWebGLBrowser: function () {
        try {
            var ua = (typeof navigator !== "undefined" && navigator.userAgent) ? navigator.userAgent : "";
            var mobileUa = /iPhone|iPad|iPod|Android/i.test(ua);
            var hasTouchPoints = (typeof navigator !== "undefined" && typeof navigator.maxTouchPoints === "number" && navigator.maxTouchPoints > 0);
            var hasOnTouchStart = (typeof window !== "undefined" && ("ontouchstart" in window));
            return (mobileUa || hasTouchPoints || hasOnTouchStart) ? 1 : 0;
        } catch (e) {
            return 0;
        }
    }
});
