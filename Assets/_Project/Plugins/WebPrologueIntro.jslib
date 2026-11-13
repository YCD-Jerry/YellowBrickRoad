mergeInto(LibraryManager.library, {
  YBR_ShowPrologueIntro: function (language) {
    return window.ybrPrologueIntro && window.ybrPrologueIntro.show(UTF8ToString(language)) ? 1 : 0;
  },
  YBR_PrologueIntroFinished: function () {
    return !window.ybrPrologueIntro || window.ybrPrologueIntro.finished() ? 1 : 0;
  },
  YBR_SetPrologueProgress: function (progress) {
    if (window.ybrPrologueIntro) window.ybrPrologueIntro.progress(progress);
  },
  YBR_HidePrologueIntro: function () {
    if (window.ybrPrologueIntro) window.ybrPrologueIntro.hide();
  }
});

