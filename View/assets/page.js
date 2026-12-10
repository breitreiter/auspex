// What the pages add to Web Awesome's components. A page reads the same without it.
// A link to a step (a pill, a friction tag) opens that step: a wa-details is closed until told otherwise.
function openTarget() {
  const target = location.hash.length > 1 ? document.getElementById(decodeURIComponent(location.hash.slice(1))) : null;
  if (target?.localName === "wa-details") { target.open = true; target.scrollIntoView({ block: "center" }); }
}
addEventListener("hashchange", openTarget);
customElements.whenDefined("wa-details").then(openTarget);

// Search on a stage: the steps whose text holds every word typed stay, the rest are hidden, and the count is said.
const search = document.getElementById("search");
if (search) {
  const steps = [...document.querySelectorAll("wa-details.step")];
  const count = document.getElementById("search-count");
  search.addEventListener("input", () => {
    const words = search.value.toLowerCase().split(/\s+/).filter(Boolean);
    let shown = 0;
    for (const step of steps) {
      const text = step.textContent.toLowerCase();
      step.hidden = !words.every(word => text.includes(word));
      if (!step.hidden) shown++;
    }
    count.textContent = words.length ? `${shown} of ${steps.length} steps` : "";
  });
}

// The bar over an exam's configurations: find by name, pick the scenario, narrow by label, compare the two ticked.
const bar = document.getElementById("bar");
if (bar) {
  const compare = document.getElementById("compare");
  const hint = document.getElementById("compare-hint");
  const find = document.getElementById("find");
  const rows = [...document.querySelectorAll(".row.cfg[data-name]")].map(row => [row, new Set(JSON.parse(row.dataset.labels))]);
  const filters = [...bar.querySelectorAll("wa-dropdown.by-label")];
  const scenarios = [...bar.querySelectorAll("#scenario wa-dropdown-item")].map(item => [item, item.getAttribute("href").split("#")[0]]);
  let picked = [];

  // Any two configurations compared, "X vs Y" as the comparison's page is titled: X is what Y is measured against, so the
  // exam's baseline when it is one of the two (data-from names it on every other row), and otherwise the one ticked first.
  const pair = () => picked[0].dataset.from === picked[1].dataset.pick ? [picked[1], picked[0]] : picked;
  const say = () => {
    const shown = rows.filter(([row]) => !row.hidden).length;
    const of = shown === rows.length ? `${rows.length} ${rows.length === 1 ? "configuration" : "configurations"}` : `${shown} of ${rows.length} configurations`;
    hint.textContent = `${of}, ${picked.length === 0 ? "none" : picked.length} selected`;
    compare.textContent = picked.length === 2 ? `Compare ${pair()[0].dataset.pick} vs ${pair()[1].dataset.pick}` : "Compare";
  };
  document.addEventListener("change", event => {
    const box = event.target.closest?.("wa-checkbox[data-pick]");
    if (!box) return;
    picked = picked.filter(other => other !== box);
    if (box.checked) picked.push(box);
    say();
  });
  // Never disabled: pressed with anything but two ticked, it says what it needs.
  compare.addEventListener("click", () => {
    if (picked.length !== 2) { hint.textContent = picked.length > 2 ? "Two at a time: untick one." : "Select two configurations to compare."; return; }
    const [against, configuration] = pair().map(box => box.dataset.pick);
    // Served, the pair is an address the server answers; in an exported folder every pair is a file, listed on the button.
    location.href = compare.dataset.pairs
      ? JSON.parse(compare.dataset.pairs)[`${configuration}\n${against}`]
      : `${compare.dataset.to}?configuration=${encodeURIComponent(configuration)}&against=${encodeURIComponent(against)}`;
  });

  // Labels find configurations. Values of one key are alternatives, keys narrow each other, as `--label` does; the name
  // typed narrows further. What is chosen is kept in the address (#labels=…), so a link holds it and the scenarios carry it along.
  const chosen = () => filters.flatMap(filter => [...filter.querySelectorAll("wa-dropdown-item")].filter(item => item.checked).map(item => item.value));
  const apply = () => {
    const pressed = chosen();
    const byKey = Map.groupBy(pressed, label => label.split("=")[0]);
    const words = (find.value || "").toLowerCase().split(/\s+/).filter(Boolean);
    for (const [row, has] of rows) {
      row.hidden = ![...byKey.values()].every(values => values.some(label => has.has(label))) || !words.every(word => row.dataset.name.toLowerCase().includes(word));
      // A row filtered out is no side of a comparison.
      const box = row.querySelector("wa-checkbox[data-pick]");
      if (row.hidden && box?.checked) { box.checked = false; picked = picked.filter(other => other !== box); }
    }
    for (const filter of filters) {
      const values = (byKey.get(filter.dataset.key) || []).map(label => label.slice(label.indexOf("=") + 1));
      filter.querySelector("[data-says]").textContent = values.length ? values.join(", ") : "any";
    }
    const hash = pressed.length ? "#labels=" + pressed.map(encodeURIComponent).join(",") : "#configurations";
    for (const [item, to] of scenarios) item.setAttribute("href", to + hash);
    say();
    return hash;
  };
  bar.addEventListener("wa-select", event => {
    const item = event.detail.item;
    if (item.closest("#scenario")) { location.href = item.getAttribute("href"); return; }
    // A label's values are ticked one after another, so the list stays open; the dropdown has ticked the item already.
    event.preventDefault();
    history.replaceState(null, "", location.pathname + location.search + apply());
  });
  find.addEventListener("input", apply);
  if (location.hash.startsWith("#labels=")) {
    const asked = new Set(location.hash.slice(8).split(",").map(decodeURIComponent));
    customElements.whenDefined("wa-dropdown-item").then(() => {
      for (const filter of filters) for (const item of filter.querySelectorAll("wa-dropdown-item")) if (asked.has(item.getAttribute("value"))) item.checked = true;
      apply();
    });
  }
}

// The flagged steps of a stage, opened or folded together: they start folded, since half a transcript can be flagged.
const flagged = document.getElementById("open-flagged");
if (flagged) {
  flagged.addEventListener("click", () => {
    const steps = [...document.querySelectorAll("wa-details.step-fr")];
    const open = steps.some(step => !step.open);
    for (const step of steps) step.open = open;
    flagged.textContent = open ? "Fold flagged steps" : "Open flagged steps";
  });
}

// Share: a link to this exam's results as JSON (or this page's own, for a comparison or coverage) on the clipboard, for an
// agent to read (project/plans/share-link.md). Run locally, the link carries the start's token and works on this machine only.
const share = document.getElementById("share");
if (share) {
  share.addEventListener("click", async () => {
    // In an exported folder the JSON is a file beside the page (data-file); served, it is the page's address with format=json.
    const filed = share.dataset.file !== undefined;
    const url = filed ? new URL(share.dataset.url, location.href) : new URL(share.dataset.url || location.pathname + location.search, location.origin);
    if (!filed) url.searchParams.set("format", "json");
    if (share.dataset.t) url.searchParams.set("t", share.dataset.t);
    const toast = document.getElementById("toast");
    try {
      await navigator.clipboard.writeText(url.href);
      toast.create(`Copied a link to ${share.dataset.what} as JSON, for your agent to read.${share.dataset.t ? " It works on this machine only." : ""}`, { variant: "success", duration: 6000 });
    } catch {
      toast.create(`The browser did not allow the clipboard. The link is ${url.href}`, { variant: "warning", duration: 0 });
    }
  });
}
