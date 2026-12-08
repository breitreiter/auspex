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

// Any two configurations compared: tick two on the exam's page and the button names the pair, "X vs Y", and goes there.
// X is the one ticked first, unless the second was made from it: what a configuration was made from is what it is compared with.
const compare = document.getElementById("compare");
if (compare) {
  const hint = document.getElementById("compare-hint");
  let picked = [];
  document.addEventListener("change", event => {
    const box = event.target.closest?.("wa-checkbox[data-pick]");
    if (!box) return;
    picked = picked.filter(other => other !== box);
    if (box.checked) picked.push(box);
    if (picked.length === 2) {
      const [x, y] = picked[1].dataset.from === picked[0].dataset.pick ? [picked[1], picked[0]] : picked;
      compare.textContent = `Compare ${x.dataset.pick} vs ${y.dataset.pick}`;
      // Served, the pair is an address the server answers; in an exported folder every pair is a file, listed on the button.
      compare.href = compare.dataset.pairs
        ? JSON.parse(compare.dataset.pairs)[`${x.dataset.pick}\n${y.dataset.pick}`]
        : `${compare.dataset.to}?configuration=${encodeURIComponent(x.dataset.pick)}&against=${encodeURIComponent(y.dataset.pick)}`;
      compare.disabled = false;
      hint.textContent = "";
    } else {
      compare.textContent = "Compare";
      compare.removeAttribute("href");
      compare.disabled = true;
      hint.textContent = picked.length > 2 ? "Two at a time: untick one." : picked.length === 1 ? "Tick one more." : "Tick two configurations to compare them.";
    }
  });
}

// Labels find configurations: a chip pressed keeps the rows that carry its label. Values of one key are alternatives,
// keys narrow each other, as `--label` does. What is pressed is kept in the address (#labels=…), so a link holds the
// filter and the scenario tabs carry it along.
const labels = document.getElementById("labels");
if (labels) {
  const chips = [...labels.querySelectorAll(".chip")];
  const rows = [...document.querySelectorAll(".row[data-labels]")].map(row => [row, new Set(JSON.parse(row.dataset.labels))]);
  const count = document.getElementById("labels-count");
  const tabs = [...document.querySelectorAll("#configurations .tab")].map(tab => [tab, tab.getAttribute("href").split("#")[0]]);
  const apply = () => {
    const pressed = chips.filter(chip => chip.getAttribute("aria-pressed") === "true").map(chip => chip.dataset.label);
    const byKey = Map.groupBy(pressed, label => label.split("=")[0]);
    let shown = 0;
    for (const [row, has] of rows) {
      row.hidden = ![...byKey.values()].every(values => values.some(label => has.has(label)));
      if (!row.hidden) shown++;
      // A row filtered out is no side of a comparison.
      const box = row.querySelector("wa-checkbox[data-pick]");
      if (row.hidden && box?.checked) { box.checked = false; box.dispatchEvent(new Event("change", { bubbles: true })); }
    }
    count.textContent = pressed.length ? `${shown} of ${rows.length} configurations` : "";
    const hash = pressed.length ? "#labels=" + pressed.map(encodeURIComponent).join(",") : "#configurations";
    for (const [tab, to] of tabs) tab.setAttribute("href", to + hash);
    return hash;
  };
  labels.addEventListener("click", event => {
    const chip = event.target.closest(".chip");
    if (!chip) return;
    chip.setAttribute("aria-pressed", chip.getAttribute("aria-pressed") === "true" ? "false" : "true");
    history.replaceState(null, "", location.pathname + location.search + apply());
  });
  if (location.hash.startsWith("#labels=")) {
    const asked = new Set(location.hash.slice(8).split(",").map(decodeURIComponent));
    for (const chip of chips) if (asked.has(chip.dataset.label)) chip.setAttribute("aria-pressed", "true");
    apply();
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
