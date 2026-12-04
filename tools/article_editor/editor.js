"use strict";

const byId = (id) => document.getElementById(id);
const paper = byId("paper");
const state = { lang: "zh", editing: true, busy: true, dirty: false, pending: false, runs: [] };
const segmenter = new Intl.Segmenter("zh-Hans", { granularity: "grapheme" });
const wordCounter = new Intl.Segmenter("en", { granularity: "word" });

function status(message, tone = "") {
  byId("status").textContent = message;
  byId("status").dataset.tone = tone;
}

function measure(values) {
  const text = values.join("\n");
  if (state.lang === "en") {
    return Array.from(wordCounter.segment(text)).filter((word) => word.isWordLike).length;
  }
  return Array.from(segmenter.segment(text)).filter(({ segment }) => /[\p{L}\p{N}]/u.test(segment)).length;
}

function textOf(run) {
  return run.textContent.replace(/[\r\n]+/g, " ");
}

function setBusy(busy) {
  state.busy = busy;
  byId("save").disabled = busy || !state.runs.length || (!state.dirty && !state.pending);
  byId("zh").disabled = busy;
  byId("en").disabled = busy;
  for (const run of state.runs) {
    run.setAttribute("contenteditable", state.editing && !busy ? "plaintext-only" : "false");
  }
}

function updateCounts(values) {
  const count = measure(values);
  const delta = count - state.publishedCount;
  byId("count").textContent = count.toLocaleString("zh-CN");
  byId("delta").textContent = delta > 0 ? "+" + delta : String(delta);
  state.dirty = values.some((value, index) => value !== state.values[index]);
  byId("save").disabled = state.busy || (!state.dirty && !state.pending);
}

function refreshOutline(values) {
  for (const section of state.sections) {
    const label = section.runs.map((index) => values[index]).join("").trim();
    section.button.textContent = label;
    const link = paper.contentDocument.querySelector(`.toc a[href="#${CSS.escape(section.id)}"]`);
    if (link) link.textContent = label;
  }
}

function handleInput(event) {
  if (!event.target.matches("[data-edit]")) return;
  const values = state.runs.map(textOf);
  updateCounts(values);
  refreshOutline(values);
  status(state.dirty ? "有改动待发布" : state.pending ? "本地已保存 · 等待发布" : "点击正文中的文字即可修改");
}

function onShortcut(event) {
  if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "s") {
    event.preventDefault();
    void save();
  }
}

function preparePaper(data) {
  return new Promise((resolve) => {
    paper.addEventListener("load", () => {
      const doc = paper.contentDocument;
      state.runs = Array.from(doc.querySelectorAll("[data-edit]"));
      doc.addEventListener("input", handleInput);
      doc.addEventListener("keydown", onShortcut);
      doc.addEventListener("beforeinput", (event) => {
        if (event.inputType === "insertParagraph" || event.inputType === "insertLineBreak") event.preventDefault();
      });
      doc.addEventListener("paste", (event) => {
        if (!event.target.matches("[data-edit]")) return;
        event.preventDefault();
        const text = event.clipboardData.getData("text/plain").replace(/\s*\r?\n\s*/g, " ");
        // insertText retains the browser's undo history.
        doc.execCommand("insertText", false, text);
      });
      doc.addEventListener("click", (event) => {
        const link = event.target.closest("a");
        if (!link) return;
        event.preventDefault();
        const href = link.getAttribute("href") || "";
        if (href.startsWith("#")) doc.getElementById(href.slice(1))?.scrollIntoView();
      });
      resolve();
    }, { once: true });
    paper.srcdoc = data.preview;
  });
}

async function load(lang) {
  if (state.dirty && !window.confirm("当前改动还没保存。确定切换语言？")) return;
  setBusy(true);
  status("正在读取文章…");
  try {
    const response = await fetch("/api/article/" + lang);
    const data = await response.json();
    if (!response.ok) throw new Error(data.error);
    await preparePaper(data);
    state.lang = lang;
    state.values = data.values;
    state.revision = data.revision;
    state.pending = data.pending;
    state.publishedCount = data.pending ? measure(data.previousValues) : measure(data.values);
    byId("zh").setAttribute("aria-pressed", lang === "zh");
    byId("en").setAttribute("aria-pressed", lang === "en");
    byId("online").href = "https://wizofoz.cc/article/" + lang + ".html";
    byId("count-label").textContent = lang === "zh" ? "字数" : "单词数";
    const list = byId("sections");
    list.replaceChildren();
    state.sections = data.sections.map((section) => {
      const item = document.createElement("li");
      const button = document.createElement("button");
      button.type = "button";
      button.addEventListener("click", () => paper.contentDocument.getElementById(section.id).scrollIntoView());
      item.append(button);
      list.append(item);
      return { ...section, button };
    });
    refreshOutline(data.values);
    updateCounts(data.values);
    status(state.pending ? "本地已保存 · 等待发布" : "点击正文中的文字即可修改");
  } catch (error) {
    status(error.message || "读取失败，请重试。", "error");
  } finally {
    setBusy(false);
  }
}

async function save() {
  if (byId("save").disabled) return;
  const values = state.runs.map(textOf);
  setBusy(true);
  status("正在保存并发布…");
  try {
    const response = await fetch("/api/article/" + state.lang, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ revision: state.revision, values }),
    });
    const result = await response.json();
    if (result.article) {
      const scroll = paper.contentWindow.scrollY;
      await preparePaper(result.article);
      paper.contentWindow.scrollTo(0, scroll);
      state.revision = result.article.revision;
      state.values = result.article.values;
      state.pending = !response.ok;
      if (response.ok) state.publishedCount = measure(state.values);
      for (const [index, section] of result.article.sections.entries()) {
        state.sections[index].runs = section.runs;
      }
      refreshOutline(state.values);
      updateCounts(state.values);
    }
    if (!response.ok) throw new Error((result.local ? "本地已保存 · " : "") + result.error);
    status(result.verified ? "已发布 · 线上正文已核对" : "已上传 · 公开页面暂未核对", "success");
  } catch (error) {
    status(error.message || "发布失败，请重试。", "error");
  } finally {
    setBusy(false);
  }
}

function mode(editing) {
  state.editing = editing;
  byId("edit").setAttribute("aria-pressed", editing);
  byId("preview").setAttribute("aria-pressed", !editing);
  setBusy(state.busy);
}

byId("zh").addEventListener("click", () => { if (state.lang !== "zh" || !state.runs.length) void load("zh"); });
byId("en").addEventListener("click", () => { if (state.lang !== "en" || !state.runs.length) void load("en"); });
byId("edit").addEventListener("click", () => mode(true));
byId("preview").addEventListener("click", () => mode(false));
byId("save").addEventListener("click", save);
window.addEventListener("keydown", onShortcut);
window.addEventListener("beforeunload", (event) => {
  if (state.dirty) event.preventDefault();
});
void load("zh");
