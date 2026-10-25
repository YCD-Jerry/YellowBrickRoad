// Loading page for the Storybook WebGL template. The page shows before Unity (and its
// localization tables) exist, so its few strings live here rather than in the .tsv tables.
(function () {
  "use strict";

  var strings = {
    zh: {
      loading: "正在打开故事书…",
      fullscreen: "全屏",
      noWebGpu: "你的浏览器还不支持 WebGPU，故事会用兼容模式打开，画面可能不那么流畅。推荐使用最新版 Chrome 或 Edge。",
      gotIt: "知道了",
      errorTitle: "故事书没能打开",
      noWebGl: "你的浏览器不支持 WebGPU 和 WebGL 2，无法运行这个游戏。请用电脑上最新版的 Chrome 或 Edge 打开。",
      loadFailed: "加载时出了点问题。请刷新页面再试一次；如果还不行，换用最新版 Chrome 或 Edge。",
    },
    en: {
      loading: "Opening the storybook…",
      fullscreen: "Fullscreen",
      noWebGpu: "Your browser doesn't support WebGPU yet, so the story will open in compatibility mode and may run less smoothly. The latest Chrome or Edge is recommended.",
      gotIt: "Got it",
      errorTitle: "The storybook couldn't open",
      noWebGl: "Your browser supports neither WebGPU nor WebGL 2, so the game can't run. Please open it in the latest Chrome or Edge on a computer.",
      loadFailed: "Something went wrong while loading. Please refresh the page; if that doesn't help, try the latest Chrome or Edge.",
    },
  };

  var preferred = (navigator.languages && navigator.languages[0]) || navigator.language || "en";
  var lang = /^zh/i.test(preferred) ? "zh" : "en";
  var t = strings[lang];
  document.documentElement.lang = lang === "zh" ? "zh-Hans" : "en";

  function $(id) { return document.getElementById(id); }

  var canvas = $("unity-canvas");
  var loader = $("sb-loader");
  var fill = $("sb-progress-fill");
  var fullscreenButton = $("sb-fullscreen");

  $("sb-loader-text").textContent = t.loading;
  $("sb-notice-close").textContent = t.gotIt;
  fullscreenButton.title = t.fullscreen;
  fullscreenButton.setAttribute("aria-label", t.fullscreen);

  function showError(message, detail) {
    $("sb-error-title").textContent = t.errorTitle;
    $("sb-error-text").textContent = message;
    $("sb-error-detail").textContent = detail || "";
    $("sb-error").hidden = false;
    loader.classList.add("sb-done");
  }

  function showNotice(message) {
    $("sb-notice-text").textContent = message;
    $("sb-notice").hidden = false;
    $("sb-notice-close").onclick = function () {
      $("sb-notice").hidden = true;
      canvas.focus();
    };
  }

  function hasWebGl2() {
    try {
      return !!document.createElement("canvas").getContext("webgl2");
    } catch (e) {
      return false;
    }
  }

  function checkWebGpu() {
    if (!navigator.gpu) return Promise.resolve(false);
    return navigator.gpu.requestAdapter()
      .then(function (adapter) { return !!adapter; })
      .catch(function () { return false; });
  }

  // Unity calls this for warnings and errors; the default red banner would break the mood.
  function onBanner(message, type) {
    if (type === "error") console.error(message);
    else console.warn(message);
  }

  function start(webGpu) {
    if (!webGpu && !hasWebGl2()) {
      showError(t.noWebGl);
      return;
    }
    if (!webGpu) showNotice(t.noWebGpu);

    var build = window.storybookBuild;
    build.config.showBanner = onBanner;

    var script = document.createElement("script");
    script.src = build.loaderUrl;
    script.onerror = function () { showError(t.loadFailed, build.loaderUrl); };
    script.onload = function () {
      createUnityInstance(canvas, build.config, function (progress) {
        fill.style.width = Math.round(progress * 100) + "%";
      }).then(function (unityInstance) {
        fill.style.width = "100%";
        loader.classList.add("sb-done");
        fullscreenButton.hidden = false;
        fullscreenButton.onclick = function () {
          unityInstance.SetFullscreen(1);
          canvas.focus();
        };
        canvas.focus();
      }).catch(function (message) {
        showError(t.loadFailed, String(message));
      });
    };
    document.body.appendChild(script);
  }

  // Keep keyboard input (F to interact) going to the game after any click on the page.
  canvas.addEventListener("pointerdown", function () { canvas.focus(); });

  checkWebGpu().then(start);
})();
