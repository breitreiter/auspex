// A markdown guide rendered on the page, from the same file an agent fetches raw: one source, no built copy.
// The element #doc names its document (data-doc), or takes one of its own directory from ?d= (data-default otherwise).
import { marked } from "./marked/marked.esm.js";

const host = document.getElementById("doc");
const here = new URL(".", location.href);                                  // this page's directory on the site
const docs = "https://github.com/breitreiter/auspex/blob/master/docs/";    // the same directory in the repository
const dir = here.pathname.replace(/^\/+/, "");                             // "" or "remix/"
const plain = /^(?:[A-Za-z0-9][A-Za-z0-9._-]*\/)*[A-Za-z0-9][A-Za-z0-9._-]*\.md$/;   // a file under this directory, nothing else
const asked = new URLSearchParams(location.search).get("d");
const name = host.dataset.doc ?? (asked && plain.test(asked) ? asked : host.dataset.default);
const reader = host.dataset.reader ?? location.pathname.split("/").pop();  // the page that renders a sibling guide

const slug = text => text.toLowerCase().trim().replace(/[^\p{L}\p{N}\s-]/gu, "").replace(/\s+/g, "-");

try {
  const response = await fetch(new URL(name, here));
  if (!response.ok) throw new Error(`${name}: ${response.status}`);
  host.innerHTML = marked.parse(await response.text());

  for (const heading of host.querySelectorAll("h1,h2,h3,h4")) heading.id ||= slug(heading.textContent);
  if (host.querySelector("h1")) document.title = `${host.querySelector("h1").textContent} · auspex`;

  // A link to a guide beside this one opens it here; any other relative link is the repository's file.
  for (const link of host.querySelectorAll("a[href]")) {
    const href = link.getAttribute("href");
    if (/^([a-z][a-z0-9+.-]*:|#|\/\/)/i.test(href)) continue;
    const inRepo = new URL(href, docs + dir + name);
    const beside = inRepo.href.startsWith(docs + dir) ? inRepo.pathname.slice(new URL(docs + dir).pathname.length) : null;
    link.href = beside && plain.test(beside) ? `${reader}?d=${beside}${inRepo.hash}` : inRepo.href;
  }
  for (const raw of document.querySelectorAll("[data-raw]")) { raw.href = new URL(name, here).href; raw.textContent = new URL(name, here).href; }

  if (location.hash.length > 1) document.getElementById(decodeURIComponent(location.hash.slice(1)))?.scrollIntoView();
} catch (problem) {
  host.textContent = `This guide could not be loaded (${problem.message}). It is in the repository: ${docs}${dir}${name}`;
}
