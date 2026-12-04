import assert from "node:assert/strict";
import { access, readFile } from "node:fs/promises";
import test from "node:test";

async function render() {
  const workerUrl = new URL("../dist/server/index.js", import.meta.url);
  workerUrl.searchParams.set("test", `${process.pid}-${Date.now()}`);
  const { default: worker } = await import(workerUrl.href);

  return worker.fetch(
    new Request("http://localhost/", { headers: { accept: "text/html" } }),
    { ASSETS: { fetch: async () => new Response("Not found", { status: 404 }) } },
    { waitUntil() {}, passThroughOnException() {} },
  );
}

test("server-renders the finished Traditional Chinese company site", async () => {
  const response = await render();
  assert.equal(response.status, 200);
  assert.match(response.headers.get("content-type") ?? "", /^text\/html\b/i);

  const html = await response.text();
  assert.match(html, /<html[^>]*lang="zh-Hant"/i);
  assert.match(html, /<title>大魔術熊貓工程公司<\/title>/i);
  assert.match(html, /把複雜工程，變成看得見的成果。/);
  assert.match(html, /AI 應用/);
  assert.match(html, /流程自動化/);
  assert.match(html, /網站與產品/);
  assert.match(html, /工程驗收/);
  assert.match(html, /panda-engineer-hero\.png/);
  assert.match(
    html,
    /https:\/\/magic-panda-engineering\.kokokirk\.chatgpt\.site\/og\.png/,
  );
  assert.match(html, /預約工程諮詢/);
  assert.doesNotMatch(html, /Your site is taking shape|Building your site|codex-preview/i);
});

test("removes the disposable starter and its dependency", async () => {
  const [page, layout, packageJson] = await Promise.all([
    readFile(new URL("../app/page.tsx", import.meta.url), "utf8"),
    readFile(new URL("../app/layout.tsx", import.meta.url), "utf8"),
    readFile(new URL("../package.json", import.meta.url), "utf8"),
  ]);

  assert.match(page, /<HomePage \/>/);
  assert.match(layout, /lang="zh-Hant"/);
  assert.match(packageJson, /"name": "magic-panda-engineering-site"/);
  assert.doesNotMatch(packageJson, /react-loading-skeleton/);
  await assert.rejects(access(new URL("../app\/_sites-preview", import.meta.url)));
});
