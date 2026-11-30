#!/usr/bin/env bash
# Build the hosted viewer's image, check it on this machine, and with --push put it live.
#
#   View/hosting/deploy.sh <tag> [--sign-in] [--push] -- <make-root.py exams: [--public <exam>]... <exam>...>
#
# From the repository's root. It publishes the viewer, makes the root (make-root.py, with this machine's scrubs),
# refuses when the root still names this machine or holds anything shaped like a key, builds the image, runs it on a
# free port and checks every exam's page and the gate, and only then, with --push, pushes it as <tag> and points the
# Container App at it. --sign-in runs the image as `auspex-view --sign-in` (project/plans/viewer-sign-in.md); without
# it, `--public`, and every exam in the root is public.
#
# What is this machine's lives outside the repository, in ~/.config/auspex/deploy.env:
#   REGISTRY=<registry host>          RESOURCE_GROUP=<group>          APP=<container app>
#   SCRUB=<old>=<new>                 one line each: replaced in every manifest.json and entry.json, and then
#                                     searched for, so a root that still holds <old> is refused
#   LEAK=<text>                       one line each: more of this machine (a home directory, a name) to refuse
set -euo pipefail

tag="${1:?usage: deploy.sh <tag> [--sign-in] [--push] -- <exams>}"; shift
mode=--public; push=0
while [[ $# -gt 0 && "$1" != "--" ]]; do
  case "$1" in
    --sign-in) mode=--sign-in ;;
    --push) push=1 ;;
    *) echo "deploy.sh: unknown flag $1" >&2; exit 2 ;;
  esac
  shift
done
[[ "${1:-}" == "--" ]] && shift
[[ $# -gt 0 ]] || { echo "deploy.sh: name the exams after --" >&2; exit 2; }

config="${AUSPEX_DEPLOY_ENV:-$HOME/.config/auspex/deploy.env}"
[[ -f "$config" ]] || { echo "deploy.sh: $config is missing (REGISTRY, RESOURCE_GROUP, APP, SCRUB lines)" >&2; exit 2; }
REGISTRY=; RESOURCE_GROUP=; APP=; scrubs=(); leaks=()
while IFS= read -r line; do
  case "$line" in
    REGISTRY=*) REGISTRY="${line#REGISTRY=}" ;;
    RESOURCE_GROUP=*) RESOURCE_GROUP="${line#RESOURCE_GROUP=}" ;;
    APP=*) APP="${line#APP=}" ;;
    SCRUB=*) v="${line#SCRUB=}"; scrubs+=("$v"); leaks+=("${v%%=*}") ;;
    LEAK=*) leaks+=("${line#LEAK=}") ;;
  esac
done < "$config"

ctx="$(mktemp -d "${TMPDIR:-/tmp}/auspex-deploy-XXXXXX")"
echo "context: $ctx"

# make-root.py asks the Debug build's auspex for the current tries, so it must be today's.
dotnet build -v q -nologo >/dev/null
dotnet publish View/Auspex.View.csproj -c Release -o "$ctx/app" -v q -nologo >/dev/null
replace=(); for s in "${scrubs[@]}"; do replace+=(--replace "$s"); done
python3 -I View/hosting/make-root.py . "$ctx/root" "${replace[@]}" "$@"

# Nothing of this machine and nothing shaped like a key goes out. A key-shaped string in a file the repository already
# publishes unchanged (a shakedown's planted fake) is let through; this machine's names never are.
fixed=(); for l in "${leaks[@]}"; do fixed+=(-e "$l"); done
machine="$( [[ ${#fixed[@]} -gt 0 ]] && grep -rIlF "${fixed[@]}" "$ctx/root" || true)"
keys="$(grep -rIlE -e 'sk-ant-[A-Za-z0-9_-]{8,}' -e 'sk-[A-Za-z0-9_-]{32,}' -e 'AIza[0-9A-Za-z_-]{30,}' "$ctx/root" || true)"
unpublished=""
for f in $keys; do
  rel="${f#"$ctx/root/"}"
  git show "HEAD:$rel" 2>/dev/null | cmp -s - "$f" || unpublished+="$f"$'\n'
done
hits="$(printf '%s\n%s' "$machine" "$unpublished" | sed '/^$/d' | sort -u)"
if [[ -n "$hits" ]]; then
  echo "deploy.sh: the root still holds this machine's names or a key, in:" >&2; echo "$hits" | head -20 >&2; exit 1
fi

cp View/hosting/Containerfile "$ctx/Dockerfile"
podman build -q -t "localhost/auspex-view:$tag" "$ctx" >/dev/null
echo "built localhost/auspex-view:$tag"

# Run it here as it will run there, and read every exam's page. Under --sign-in the client is a stand-in: nothing
# reaches Google, and a private exam must send an anonymous visitor to sign in.
port="$(python3 -I -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1])')"
env=(); [[ "$mode" == --sign-in ]] && env=(-e AUSPEX_VIEW_GOOGLE_CLIENT_ID=local-check -e AUSPEX_VIEW_GOOGLE_CLIENT_SECRET=local-check -e AUSPEX_VIEW_DOMAIN=example.org)
name="auspex-deploy-check-$tag"
podman rm -f "$name" >/dev/null 2>&1 || true
podman run -d --name "$name" -p "127.0.0.1:$port:8080" "${env[@]}" "localhost/auspex-view:$tag" "$mode" >/dev/null
trap 'podman rm -f "$name" >/dev/null 2>&1 || true' EXIT
for _ in $(seq 60); do curl -sf "http://127.0.0.1:$port/healthz" >/dev/null && break; sleep 1; done
code() { curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$port$1"; }
public="$(python3 -I -c 'import json,sys; print(" ".join(json.load(open(sys.argv[1]))["exams"]))' "$ctx/root/public.json")"
failed=0
[[ "$(code /)" == 200 ]] || { echo "  / answered $(code /)" >&2; failed=1; }
[[ "$mode" != --sign-in || "$(code /sign-in)" == 200 ]] || { echo "  /sign-in answered $(code /sign-in)" >&2; failed=1; }
for exam in $(ls "$ctx/root/bank"); do
  want=200
  [[ "$mode" == --sign-in && " $public " != *" $exam "* ]] && want=302
  got="$(code "/$exam")"
  echo "  /$exam $got"
  [[ "$got" == "$want" ]] || { echo "  /$exam answered $got, wanted $want" >&2; failed=1; }
  # What its Share button copies: the exam's results as JSON, for an agent (project/plans/share-link.md).
  if [[ "$want" == 200 ]]; then
    json="$(code "/$exam?format=json")"
    [[ "$json" == 200 ]] || { echo "  /$exam?format=json answered $json, wanted 200" >&2; failed=1; }
  fi
done
if podman logs "$name" 2>&1 | grep -q -i -E 'unhandled|exception'; then echo "deploy.sh: the container logged an exception" >&2; podman logs "$name" 2>&1 | tail -20 >&2; failed=1; fi
[[ $failed == 0 ]] || exit 1
echo "checked on 127.0.0.1:$port"

[[ $push == 1 ]] || { echo "not pushed (give --push to put $tag live)"; exit 0; }
[[ -n "$REGISTRY" && -n "$RESOURCE_GROUP" && -n "$APP" ]] || { echo "deploy.sh: $config needs REGISTRY, RESOURCE_GROUP and APP to push" >&2; exit 2; }
if [[ "$mode" == --sign-in ]]; then
  set_vars="$(az containerapp show -g "$RESOURCE_GROUP" -n "$APP" --query 'properties.template.containers[0].env[].name' -o tsv 2>/dev/null)"
  for v in AUSPEX_VIEW_GOOGLE_CLIENT_ID AUSPEX_VIEW_GOOGLE_CLIENT_SECRET AUSPEX_VIEW_DOMAIN; do
    grep -qx "$v" <<<"$set_vars" || { echo "deploy.sh: $APP has no $v; set it first (docs/team-viewer.md)" >&2; exit 2; }
  done
fi
az acr login -n "${REGISTRY%%.*}" --expose-token --query accessToken -o tsv 2>/dev/null \
  | podman login "$REGISTRY" -u 00000000-0000-0000-0000-000000000000 --password-stdin >/dev/null
podman tag "localhost/auspex-view:$tag" "$REGISTRY/auspex-view:$tag"
podman push -q "$REGISTRY/auspex-view:$tag"
# Sign-in keeps its cookie keys in memory, so one copy: a second would not read the first one's cookies.
scale=(); [[ "$mode" == --sign-in ]] && scale=(--max-replicas 1)
# --public is the image's own default; --sign-in is given as the container's arguments, in az's = form, since a bare
# --sign-in after --args would be read as one of az's own flags.
args=(); [[ "$mode" == --sign-in ]] && args=("--args=--sign-in")
az containerapp update -g "$RESOURCE_GROUP" -n "$APP" --image "$REGISTRY/auspex-view:$tag" "${args[@]}" "${scale[@]}" \
  --query properties.latestRevisionName -o tsv 2>/dev/null
echo "pushed $REGISTRY/auspex-view:$tag as $mode"
