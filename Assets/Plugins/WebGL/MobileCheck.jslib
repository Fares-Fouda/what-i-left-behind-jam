mergeInto(LibraryManager.library, {
    IsMobileWebGLBrowser: function () {
        try {
            var ua = (navigator && navigator.userAgent) ? navigator.userAgent : "";
            var mobileUa = /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini|Mobile/i.test(ua);
            var coarseTouch = typeof window !== "undefined"
                && window.matchMedia
                && window.matchMedia("(pointer: coarse)").matches
                && navigator
                && navigator.maxTouchPoints > 1;
            return (mobileUa || coarseTouch) ? 1 : 0;
        } catch (e) {
            return 0;
        }
    }
});
